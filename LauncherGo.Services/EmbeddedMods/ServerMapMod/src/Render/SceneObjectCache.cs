using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using ProtoBuf;
using ServerMap.Util;
using ServerMap.World;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;

namespace ServerMap.Render;

[ProtoContract]
public sealed class SceneObjectRequest
{
    [ProtoMember(1)] public string Key { get; set; } = "";
    [ProtoMember(2)] public string Code { get; set; } = "";
    [ProtoMember(3)] public byte[] Tree { get; set; } = [];
    [ProtoMember(4)] public int X { get; set; }
    [ProtoMember(5)] public int Y { get; set; }
    [ProtoMember(6)] public int Z { get; set; }
}
[ProtoContract]
public sealed class SceneObjectPart
{
    [ProtoMember(1)] public string Key { get; set; } = "";
    [ProtoMember(2)] public int Index { get; set; }
    [ProtoMember(3)] public int Count { get; set; }
    [ProtoMember(4)] public byte[] Bytes { get; set; } = [];
    [ProtoMember(5)] public string Error { get; set; } = "";
}

public sealed class SceneObjectCache(string root, Action<ChunkKey> invalidate)
{
    private readonly ConcurrentDictionary<string, SceneObjectRequest> waiting = new();
    private readonly ConcurrentDictionary<string, string> failed = new();
    private readonly ConcurrentDictionary<string, long> retryAt = new();
    public object Status => new { waiting = waiting.Count, failed = failed.Select(p => new { key = p.Key, error = p.Value }).Take(30).ToArray() };
    public SceneObjectRequest? Next() => waiting.Values.FirstOrDefault(p => retryAt.GetValueOrDefault(p.Key) < Environment.TickCount64);
    public void Retry(string key, string reason) { failed[key] = reason; retryAt[key] = Environment.TickCount64 + 60000; }
    public void Reset() { failed.Clear(); retryAt.Clear(); }
    public AvatarScene? Get(BlockEntity entity, string code, string resourceVersion)
    {
        var tree = new TreeAttribute(); entity.ToTreeAttributes(tree);
        var bytes = tree.ToBytes();
        if (bytes.Length > 1024 * 1024) return null;
        var key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code + resourceVersion).Concat(bytes).ToArray())).ToLowerInvariant();
        var path = Path.Combine(root, key + ".bin");
        if (File.Exists(path))
        {
            try { return AvatarScene.Unpack(File.ReadAllBytes(path)); }
            catch { File.Delete(path); }
        }
        if (waiting.Count < 512) waiting.TryAdd(key, new SceneObjectRequest { Key = key, Code = code, Tree = bytes, X = entity.Pos.X, Y = entity.Pos.Y, Z = entity.Pos.Z });
        return null;
    }
    public void Accept(string key, byte[] bytes)
    {
        if (!waiting.TryGetValue(key, out var request)) return;
        AvatarScene.Unpack(bytes).Validate();
        AtomicFile.Replace(Path.Combine(root, key + ".bin"), path => File.WriteAllBytes(path, bytes));
        waiting.TryRemove(key, out _); failed.TryRemove(key, out _); retryAt.TryRemove(key, out _);
        invalidate(new((int)Math.Floor(request.X / 32d), request.Y / 32, (int)Math.Floor(request.Z / 32d)));
    }
    public static IEnumerable<SceneLayer> Layers(AvatarScene model, int x, int y, int z, byte r, byte g, byte b, byte sky)
    {
        var minX = (int)MathF.Floor(x + model.Vertices.Min(v => v.X) + .0001f);
        var minZ = (int)MathF.Floor(z + model.Vertices.Min(v => v.Z) + .0001f);
        int[] footprint = [minX,minZ,Math.Max(minX,(int)MathF.Floor(x + model.Vertices.Max(v=>v.X) - .0001f)),
            Math.Max(minZ,(int)MathF.Floor(z + model.Vertices.Max(v=>v.Z) - .0001f))];
        for (var textureIndex = 0; textureIndex < model.Textures.Length; textureIndex++)
        {
            var texture = model.Textures[textureIndex];
            var vertices = model.Vertices.Where(v => v.Texture == textureIndex).ToArray();
            if (vertices.Length == 0) continue;
            var png = PngEncoder.Encode(texture.Width, texture.Height, texture.Rgba);
            var key = Convert.ToHexString(SHA256.HashData(png)).ToLowerInvariant();
            var positions = vertices.SelectMany(v => new[] { v.X + x, v.Y + y, v.Z + z }).ToArray();
            var uv = vertices.SelectMany(v => new[] { v.U, v.V }).ToArray();
            var light = vertices.SelectMany(_ => new[] { r, g, b, sky }).ToArray();
            var transparent = Enumerable.Range(0, texture.Width * texture.Height).Any(i => texture.Rgba[i * 4 + 3] is > 0 and < 255);
            yield return new SceneLayer(positions, uv, light, Enumerable.Range(0, vertices.Length).ToArray(),
                Enumerable.Repeat((ushort)(x + z * 32), vertices.Length / 3).ToArray(), key, png, transparent ? 2 : 1, footprint);
        }
    }
}
