using System.Diagnostics;
using System.Text.Json;
using ServerMap.Configuration;
using ServerMap.Util;
using ServerMap.World;
using Vintagestory.API.Server;

namespace ServerMap.Render;

/// <summary>One worker owns its reader and material catalog. HTTP threads only enqueue work/read immutable files.</summary>
public sealed class SceneStore : IDisposable
{
    public const int Protocol = 1;
    public sealed record Entry(string State = "pending", long Revision = 1, string Version = "", string Material = "",
        int Triangles = 0, long Milliseconds = 0, string? Error = null, long RetryAt = 0, string Registry = "");
    private readonly ICoreServerAPI api;
    private readonly ServerMapConfig config;
    private readonly string directory;
    private readonly string registryStamp;
    private readonly Action changed;
    private readonly object gate = new();
    private readonly Dictionary<ChunkKey, Entry> entries = new();
    private readonly PriorityQueue<ChunkKey, (int, long)> pending = new();
    private readonly HashSet<ChunkKey> queued = new();
    private readonly Dictionary<ChunkKey, int> priorities = new();
    private readonly SemaphoreSlim signal = new(0);
    private readonly CancellationTokenSource stop = new();
    private readonly Task worker;
    private long sequence, assetsRevision, completed, reused;
    private MaterialCatalog? catalog;
    private string? error;
    private int active;
    private (byte[] Bytes, bool TerrainOnly)? incomingAssets;
    public string AssetTransferState { get; set; } = "waiting-client";
    public void InstallAssets(byte[] bytes, bool terrainOnly = false)
    {
        // A recapture's early terrain snapshot must not replace a complete cache.
        if (terrainOnly && ValidAssetCache("client-materials")) return;
        lock (gate) incomingAssets = (bytes, terrainOnly);
        AssetTransferState = "validating";
        signal.Release();
    }
    public string AssetsDirectory => Path.Combine(directory, "assets");
    public int Height => api.World.BlockAccessor.MapSizeY;
    public bool Enabled => config.Enable3D;
    public SceneObjectCache Objects { get; }
    public SceneStore(ICoreServerAPI api, ServerMapConfig config, string root, Action changed)
    {
        this.api = api; this.config = config; this.changed = changed;
        var signature = string.Join("\n", api.ModLoader.Mods.Select(m => m.Info.ModID + ":" + m.Info.Version).Order())
            + string.Join("\n", api.World.Blocks.Where(b => b != null).Select(b => b.Id + ":" + b.Code)) + "scene-2:" + config.SceneGeometryMode;
        registryStamp = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(signature)));
        directory = Path.Combine(root, "scene-v1"); Directory.CreateDirectory(directory);
        Objects = new SceneObjectCache(Path.Combine(directory, "objects"), key => { Request(key, -1, true); changed(); });
        worker = Task.Run(Work);
    }
    private static string Id(ChunkKey key) => $"{key.X}_{key.Y}_{key.Z}";
    private string MetadataPath(ChunkKey key) => Path.Combine(directory, Id(key) + ".json");
    private string MeshPath(ChunkKey key, string version) => Path.Combine(directory, Id(key) + "." + version + ".br");
    private bool ValidAssetCache(string name) => File.Exists(Path.Combine(directory, name + ".br"))
        && File.Exists(Path.Combine(directory, name + ".registry"))
        && File.ReadAllText(Path.Combine(directory, name + ".registry")) == registryStamp;
    private MaterialCatalog CompleteTerrain(MaterialCatalog partial) => partial.WithFallback(
        catalog is { HasUncapturedBlocks: false, NeedsBasicTerrainTextures: false } existing ? existing : MaterialCatalog.Capture(api, config.ClientAssetsPath));
    private Entry Read(ChunkKey key)
    {
        if (entries.TryGetValue(key, out var value)) return value;
        if (entries.Count >= 4096)
        {
            var victim = entries.FirstOrDefault(p => !queued.Contains(p.Key) && p.Value.State != "generating");
            if (victim.Value != null) entries.Remove(victim.Key);
        }
        try { value = JsonSerializer.Deserialize<Entry>(File.ReadAllText(MetadataPath(key))); } catch { }
        value ??= new Entry();
        if (value.Registry != registryStamp) value = value with { State = "pending", RetryAt = 0 };
        if (value.State is "generating" or "waiting-save" or "waiting-assets" or "failed" or "missing") value = value with { State = "pending", RetryAt = 0 };
        if (value.Version.Length > 0 && !File.Exists(MeshPath(key, value.Version))) value = value with { State = "pending", Version = "" };
        return entries[key] = value;
    }
    private void Write(ChunkKey key, Entry value)
    {
        value = value with { Registry = registryStamp };
        entries[key] = value;
        AtomicFile.Replace(MetadataPath(key), path => File.WriteAllText(path, JsonSerializer.Serialize(value)));
    }
    public Entry Request(ChunkKey key, int priority = 0, bool rebuild = false)
    {
        lock (gate)
        {
            var value = Read(key);
            if (rebuild) Write(key, value = value with { State = "pending", Revision = value.Revision + 1, RetryAt = 0 });
            if (value.State is "ready" or "empty") { reused++; return value; }
            if (queued.Contains(key) && priority < priorities.GetValueOrDefault(key))
            { priorities[key] = priority; pending.Enqueue(key, (priority, sequence++)); signal.Release(); }
            if (config.Enable3D && !stop.IsCancellationRequested && queued.Count < 512 && value.RetryAt <= Environment.TickCount64 && queued.Add(key))
            { Write(key, value); priorities[key] = priority; pending.Enqueue(key, (priority, sequence++)); signal.Release(); }
            return value;
        }
    }
    public void Saved(IEnumerable<string> keys)
    {
        lock (gate)
        {
            foreach (var id in keys)
            {
                var parts = id.Split('_');
                if (parts.Length != 3 || !int.TryParse(parts[0], out var x) || !int.TryParse(parts[1], out var y) || !int.TryParse(parts[2], out var z)) continue;
                foreach (var key in new[] { new ChunkKey(x, y, z), new(x - 1, y, z), new(x + 1, y, z), new(x, y - 1, z), new(x, y + 1, z), new(x, y, z - 1), new(x, y, z + 1) })
                {
                    if (!entries.ContainsKey(key) && !File.Exists(MetadataPath(key))) continue;
                    Request(key, -1, rebuild: true);
                }
            }
        }
        changed();
    }
    public void AssetsChanged()
    {
        Interlocked.Increment(ref assetsRevision);
        lock (gate)
        {
            // Enumerate only derived cache metadata; never scan the game database.
            foreach (var path in Directory.EnumerateFiles(directory, "*.json"))
            {
                var p = Path.GetFileNameWithoutExtension(path).Split('_');
                if (p.Length == 3 && int.TryParse(p[0], out var x) && int.TryParse(p[1], out var y) && int.TryParse(p[2], out var z))
                { var key = new ChunkKey(x, y, z); var value = Read(key); Write(key, value with { State = "pending", Revision = value.Revision + 1, RetryAt = 0 }); }
            }
        }
        changed();
    }
    public object Status()
    {
        lock (gate) return new
        {
            enabled = config.Enable3D,
            active,
            queued = queued.Count,
            completed,
            cacheHits = reused,
            error,
            objects = Objects.Status,
            assetTransfer = AssetTransferState,
            materials = catalog == null ? null : new
            {
                version = catalog.Fingerprint,
                missingTextures = catalog.FallbackTextures,
                missingShapes = catalog.MissingShapes,
                textures = catalog.ResolvedTextures
            },
            assetsRevision
        };
    }
    public SceneMesh? Get(ChunkKey key, out Entry entry)
    {
        lock (gate)
        {
            entry = Read(key);
            if (entry.Version.Length == 0) return null;
            try { return SceneMesh.Load(MeshPath(key, entry.Version)); }
            catch { Write(key, entry = entry with { State = "pending", Version = "", RetryAt = 0 }); Request(key); return null; }
        }
    }
    public byte[]? Atlas(string fingerprint)
    {
        if (fingerprint.Length is < 8 or > 128 || fingerprint.Any(c => !char.IsAsciiHexDigit(c))) return null;
        var path = Path.Combine(directory, "materials", fingerprint, "atlas.png");
        return File.Exists(path) ? File.ReadAllBytes(path) : null;
    }
    private async Task Work()
    {
        WorldDatabaseReader? reader = null; long capturedAssets = -1;
        using var recovery = Directory.EnumerateFiles(directory, "*.json").GetEnumerator();
        var recovering = true;
        try
        {
            while (!stop.IsCancellationRequested)
            {
                // Replay only the derived job journal, in bounded batches. Ready chunks do not
                // open the world database. Foreground requests can preempt resumed pre-generation.
                var scanning = false;
                lock (gate)
                {
                    if (recovering && queued.Count < 128)
                    {
                        for (var count = 0; count < 128; count++)
                        {
                            if (!recovery.MoveNext()) { recovering = false; break; }
                            var p = Path.GetFileNameWithoutExtension(recovery.Current).Split('_');
                            if (p.Length == 3 && int.TryParse(p[0], out var x) && int.TryParse(p[1], out var y) && int.TryParse(p[2], out var z))
                            {
                                var recovered = new ChunkKey(x, y, z);
                                if (Read(recovered).State is not ("ready" or "empty")) Request(recovered, 100000);
                            }
                        }
                        scanning = recovering && queued.Count == 0;
                    }
                }
                if (scanning) { await Task.Yield(); continue; }
                await signal.WaitAsync(stop.Token);
                (byte[] Bytes, bool TerrainOnly)? received;
                lock (gate) { received = incomingAssets; incomingAssets = null; }
                if (received is { } transfer)
                {
                    try
                    {
                        var imported = MaterialCatalog.Import(transfer.Bytes, api);
                        if (transfer.TerrainOnly && imported.HasUncapturedBlocks) imported = CompleteTerrain(imported);
                        imported.Write(directory);
                        var cacheName = transfer.TerrainOnly ? "client-terrain" : "client-materials";
                        var persisted = transfer.TerrainOnly ? imported.Export() : transfer.Bytes;
                        AtomicFile.Replace(Path.Combine(directory, cacheName + ".br"), p => File.WriteAllBytes(p, persisted));
                        AtomicFile.Replace(Path.Combine(directory, cacheName + ".registry"), p => File.WriteAllText(p, registryStamp));
                        if (catalog?.Fingerprint != imported.Fingerprint) AssetsChanged();
                        catalog = imported; capturedAssets = Volatile.Read(ref assetsRevision);
                        AssetTransferState = transfer.TerrainOnly ? "terrain-ready; capturing-models" : "ready";
                        api.Logger.Notification("ServerMap 3D {0} materials installed: {1} textures.", transfer.TerrainOnly ? "terrain" : "complete", imported.ResolvedTextures);
                    }
                    catch (Exception ex) { AssetTransferState = "invalid: " + ex.Message; api.Logger.Warning("ServerMap 3D asset import: {0}", ex.Message); }
                    changed();
                }
                ChunkKey key; Entry current;
                lock (gate)
                {
                    if (!pending.TryDequeue(out key, out _)) continue;
                    if (!queued.Remove(key)) continue;
                    priorities.Remove(key); current = Read(key);
                    if (!config.Enable3D || current.State is "ready" or "empty") continue;
                    if (SaveCompletionAdapter.SaveInProgress) { Write(key, current with { State = "waiting-save", RetryAt = Environment.TickCount64 + 1000 }); continue; }
                    Write(key, current with { State = "generating" }); active = 1;
                }
                var watch = Stopwatch.StartNew(); var resourceRevision = Volatile.Read(ref assetsRevision);
                try
                {
                    reader ??= new WorldDatabaseReader(api, 64);
                    if (catalog == null || capturedAssets != resourceRevision)
                    {
                        MaterialCatalog? captured = null;
                        var cacheName = ValidAssetCache("client-materials") ? "client-materials" : "client-terrain";
                        if (ValidAssetCache(cacheName))
                            try { captured = MaterialCatalog.Import(File.ReadAllBytes(Path.Combine(directory, cacheName + ".br")), api); AssetTransferState = cacheName == "client-materials" ? "cached" : "terrain-cached; waiting-client"; }
                            catch (Exception ex)
                            {
                                AssetTransferState = "waiting-client: " + ex.Message;
                                api.Logger.Warning("ServerMap 3D cached materials could not be restored: {0}", ex.Message);
                            }
                        if (cacheName == "client-terrain" && captured != null && (captured.HasUncapturedBlocks || captured.NeedsBasicTerrainTextures))
                        {
                            captured = CompleteTerrain(captured);
                            var repaired = captured.Export();
                            AtomicFile.Replace(Path.Combine(directory, cacheName + ".br"), p => File.WriteAllBytes(p, repaired));
                            AssetsChanged();
                            resourceRevision = Volatile.Read(ref assetsRevision);
                            api.Logger.Notification("ServerMap 3D repaired partial terrain catalog; retained uncaptured block shapes and rebuilt scene caches.");
                        }
                        captured ??= MaterialCatalog.Capture(api, config.ClientAssetsPath);
                        captured.Write(directory); catalog = captured; capturedAssets = resourceRevision;
                    }
                    reader.Clear();
                    var fence = SaveCompletionAdapter.CaptureReadFence();
                    SceneMesh? mesh;
                    using (reader.BeginSnapshot()) mesh = new MeshTile(reader, directory, Height, catalog, config.ScanAboveTerrain, new DoorStateCache(), config.SceneGeometryMode).Extract(key, Objects);
                    SaveCompletionAdapter.ValidateReadFence(fence);
                    lock (gate)
                    {
                        if (Read(key).Revision != current.Revision || capturedAssets != Volatile.Read(ref assetsRevision)) continue;
                        if (SaveCompletionAdapter.SaveInProgress)
                        { Write(key, current with { State = "waiting-save", RetryAt = Environment.TickCount64 + 1000 }); continue; }
                        if (mesh == null)
                        { Write(key, current with { State = "missing", RetryAt = Environment.TickCount64 + 30000 }); continue; }
                        var version = Guid.NewGuid().ToString("N"); mesh.Save(MeshPath(key, version));
                        var missing = mesh.MissingObjects is { Length: > 0 };
                        Write(key, new Entry(missing ? "waiting-assets" : mesh.Triangles == 0 ? "empty" : "ready", current.Revision, version, mesh.Material,
                            mesh.Triangles, watch.ElapsedMilliseconds, missing ? string.Join("; ", mesh.MissingObjects!.Take(12)) : null,
                            missing ? Environment.TickCount64 + 60000 : 0));
                        if (current.Version.Length > 0) File.Delete(MeshPath(key, current.Version));
                        completed++; error = null;
                    }
                }
                catch (Exception ex)
                {
                    lock (gate)
                    {
                        error = ex.Message;
                        if (Read(key).Revision == current.Revision) Write(key, current with { State = "failed", Error = ex.Message, RetryAt = Environment.TickCount64 + 10000 });
                    }
                    api.Logger.Warning("ServerMap 3D {0}: {1}", Id(key), ex.Message);
                }
                finally { lock (gate) active = 0; changed(); }
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally { reader?.Dispose(); }
    }
    public void Dispose()
    {
        stop.Cancel(); worker.GetAwaiter().GetResult(); signal.Dispose(); stop.Dispose();
    }
}
