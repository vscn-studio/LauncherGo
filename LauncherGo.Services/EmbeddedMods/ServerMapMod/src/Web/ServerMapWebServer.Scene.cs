using System.Globalization;
using System.Net;
using ServerMap.Render;
using ServerMap.World;
using Vintagestory.API.Common;

namespace ServerMap.Web;

public sealed partial class ServerMapWebServer
{
    public SceneStore? Scene { get; private set; }
    public Action? RequestSceneAssets { get; set; }
    private readonly SemaphoreSlim sceneResponses = new(2, 2);
    private long lastSceneSave;
    public void StartScene() => Scene ??= new SceneStore(api, config, root, () => events.Publish("scene", new { changed = true }));
    public void SceneConfigurationChanged() => events.Publish("scene-config", new { enabled = config.Enable3D });

    private bool SceneRequest(HttpListenerContext context, string path)
    {
        if (!path.StartsWith("api/v1/3d/", StringComparison.Ordinal)) return false;
        context.Response.Headers["Vary"] = "Cookie";
        context.Response.Headers["Cache-Control"] = "private, no-store";
        if (!config.Enable3D || Scene == null) { Error(context, 503, "3D disabled or starting"); return true; }
        var principal = Principal(context.Request);
        var preview = MapVisibility.ShouldMaskTiles(principal?.IsAdmin == true, context.Request.QueryString["hideRegions"]);
        var visibleCache = new Dictionary<(int, int), bool>();
        bool Visible(int x, int z)
        {
            if (visibleCache.TryGetValue((x, z), out var known)) return known;
            // Test whole cells, including intersections at hidden-region edges.
            var visible = FogVisible(principal, x + .5, z + .5) && (!preview ||
                !notebook.Regions.Any(r => MapVisibility.Intersects(r, x, z, x + .99999, z + .99999)));
            visibleCache[(x, z)] = visible; return visible;
        }
        bool ColumnVisible(int x, int z)
        {
            for (var dx = 0; dx < 32; dx++) for (var dz = 0; dz < 32; dz++) if (Visible(x * 32 + dx, z * 32 + dz)) return true;
            return false;
        }
        var action = path[10..];
        if (action.StartsWith("admin/", StringComparison.Ordinal))
        {
            if (principal?.IsAdmin != true) { Error(context, 403, "Admin login required"); return true; }
            if (context.Request.HttpMethod != "POST" || context.Request.Headers["X-ServerMap-Request"] != "1")
            { Error(context, 403, "POST and request header required"); return true; }
            if (action == "admin/assets") { RequestSceneAssets?.Invoke(); Json(context, new { requested = true }, true); return true; }
            if (action == "admin/save")
            {
                var now = Environment.TickCount64; var previous = Interlocked.Read(ref lastSceneSave);
                if (now - previous < 10000 || Interlocked.CompareExchange(ref lastSceneSave, now, previous) != previous)
                { Error(context, 429, "Save already requested; retry in ten seconds"); return true; }
                api.Event.EnqueueMainThreadTask(() => api.ChatCommands.ExecuteUnparsed("autosavenow",
                    new TextCommandCallingArgs { Caller = new Caller { Type = EnumCallerType.Console } }), "servermap-scene-save");
                Json(context, new { state = "waiting-save" }, true); return true;
            }
        }
        else if (context.Request.HttpMethod != "GET") { Error(context, 405, "GET required"); return true; }
        if (action == "status")
        {
            if (principal?.IsAdmin != true) { Error(context, 403, "Admin login required"); return true; }
            Json(context, Scene.Status(), true); return true;
        }
        if (action is "manifest" or "admin/rebuild" or "admin/pregenerate")
        {
            bool Number(string name, out int number) => int.TryParse(context.Request.QueryString[name], NumberStyles.Integer, CultureInfo.InvariantCulture, out number);
            if (!Number("x", out var x) || !Number("y", out var y) || !Number("z", out var z)
                || Math.Abs((long)x) > 16_000_000 || Math.Abs((long)z) > 16_000_000 || y < 0 || y >= Scene.Height)
            { Error(context, 400, "Invalid view coordinates"); return true; }
            var radius = Number("radius", out var requested) ? Math.Clamp(requested, 32, 128) : 128;
            var cx = (int)Math.Floor(x / 32d); var cy = y / 32; var cz = (int)Math.Floor(z / 32d); var range = radius / 32;
            var keys = new List<ChunkKey>();
            for (var dx = -range; dx <= range; dx++) for (var dz = -range; dz <= range; dz++)
            {
                if (!ColumnVisible(cx + dx, cz + dz)) continue;
                for (var dy = Math.Max(0, cy - 2); dy <= Math.Min((Scene.Height - 1) / 32, cy + 2); dy++) keys.Add(new(cx + dx, dy, cz + dz));
            }
            var items = keys.OrderBy(k => Math.Abs(k.X - cx) + Math.Abs(k.Z - cz) + Math.Abs(k.Y - cy)).Take(512).Select(k =>
            {
                var state = Scene.Request(k, action == "admin/pregenerate" ? 100000 : Math.Abs(k.X - cx) + Math.Abs(k.Z - cz) + Math.Abs(k.Y - cy), action == "admin/rebuild");
                return new
                {
                    x = k.X,
                    y = k.Y,
                    z = k.Z,
                    state = state.State,
                    version = state.Version,
                    material = state.Material,
                    triangles = state.Triangles,
                    milliseconds = state.Milliseconds,
                    error = principal?.IsAdmin == true ? state.Error : null
                };
            }).ToArray();
            Json(context, new { protocol = SceneStore.Protocol, chunkSize = 32, height = Scene.Height, environment = SceneEnvironment(), items }, true); return true;
        }
        if (action.StartsWith("materials/", StringComparison.Ordinal) && action.EndsWith("/atlas.png", StringComparison.Ordinal))
        {
            var fingerprint = action[10..^10]; var bytes = Scene.Atlas(fingerprint);
            if (bytes == null) NotFound(context); else ServeBytes(context, bytes, "image/png", "private, no-store");
            return true;
        }
        if (action.StartsWith("chunks/", StringComparison.Ordinal) && action.EndsWith(".glb", StringComparison.Ordinal))
        {
            var parts = action[7..^4].Split('_');
            if (parts.Length != 3 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y) || !int.TryParse(parts[2], out var z)
                || Math.Abs((long)x) > 500000 || Math.Abs((long)z) > 500000 || y < 0 || y >= (Scene.Height + 31) / 32 || !ColumnVisible(x, z))
            { NotFound(context); return true; }
            if (!sceneResponses.Wait(0)) { Error(context, 429, "3D response busy; retry"); return true; }
            try
            {
                var mesh = Scene.Get(new(x, y, z), out var entry);
                if (mesh == null) { context.Response.StatusCode = 202; Json(context, new { state = entry.State }, true); return true; }
                if (context.Request.QueryString["v"] is { Length: > 0 } version && version != entry.Version)
                { Error(context, 409, "Mesh changed; refresh manifest"); return true; }
                var prefix = context.Request.Url!.AbsolutePath.StartsWith("/servermap/") ? "/servermap" : "";
                var bytes = mesh.ToGlb(Visible, $"{prefix}/api/v1/3d/materials/{mesh.Material}/atlas.png", config.MapAmbientLight);
                ServeBytes(context, bytes, "model/gltf-binary", "private, no-store");
            }
            finally { sceneResponses.Release(); }
            return true;
        }
        NotFound(context); return true;
    }
}
