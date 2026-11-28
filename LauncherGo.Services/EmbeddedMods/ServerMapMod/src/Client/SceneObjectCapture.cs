using System.Reflection;
using ServerMap.Render;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace ServerMap.Client;

// Detached block-entity previews follow BuildWright's create/restore/tessellate approach.
// No block is placed in the live world, and preview listeners are released immediately.
public static class SceneObjectCapture
{
    private sealed class Pool : ITerrainMeshPool
    {
        public List<MeshData> Meshes { get; } = [];
        public void AddMeshData(MeshData data, int lodLevel = 1) => Meshes.Add(data.Clone());
        public void AddMeshData(MeshData data, float[] tfMatrix, int lodLevel = 1) { var mesh = data.Clone(); mesh.MatrixTransform(tfMatrix); Meshes.Add(mesh); }
        public void AddMeshData(MeshData data, ColorMapData colorMapData, int lodLevel = 1) => AddMeshData(data, lodLevel);
    }
    public static byte[] Capture(ICoreClientAPI api, SceneObjectRequest request)
    {
        var block = api.World.GetBlock(new AssetLocation(request.Code));
        if (block?.EntityClass == null) throw new InvalidDataException("Block entity type is unavailable");
        var tree = new TreeAttribute(); tree.FromBytes(request.Tree);
        var entity = api.World.ClassRegistry.CreateBlockEntity(block.EntityClass);
        var pool = new Pool();
        try
        {
            entity.Pos = new BlockPos(request.X, request.Y, request.Z); entity.Block = block; entity.CreateBehaviors(block, api.World);
            if (block.Code.Domain.Equals("vsroofing", StringComparison.OrdinalIgnoreCase)) { tree.SetInt("BuildNumber", -1); tree.SetBool("RidgeShapeResolved", true); }
            entity.FromTreeAttributes(tree, api.World); entity.Initialize(api);
            var replaces = entity.OnTesselation(pool, api.Tesselator);
            if (!replaces && pool.Meshes.Count > 0 && api.TesselatorManager.GetDefaultBlockMesh(block) is { } baseMesh) pool.AddMeshData(baseMesh);
            if (pool.Meshes.Count == 0)
            {
                // Some mods render a cached mesh outside the terrain callback.
                foreach (var name in new[] { "GenMesh", "loadOrCreateMesh" })
                {
                    var method = entity.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
                    if (method?.Invoke(entity, null) is MeshData mesh) { pool.AddMeshData(mesh); break; }
                }
                if (pool.Meshes.Count == 0)
                    for (var type = entity.GetType(); type != null && pool.Meshes.Count == 0; type = type.BaseType)
                        foreach (var name in new[] { "Mesh", "mesh", "ownMesh" })
                            if (type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(entity) is MeshData mesh)
                            { pool.AddMeshData(mesh); break; }
            }
            if (pool.Meshes.Count == 0) throw new InvalidDataException("No static mesh; this block needs a model adapter");
            var sources = new List<AvatarScene.Texture>(); var vertices = new List<AvatarScene.Vertex>();
            foreach (var mesh in pool.Meshes)
            {
                var model = ClientHeadCapture.CaptureMesh(mesh, api.BlockTextureAtlas.AtlasTextures.Concat(api.ItemTextureAtlas.AtlasTextures).ToArray());
                var offset = sources.Count; sources.AddRange(model.Textures); vertices.AddRange(model.Vertices.Select(v => v with { Texture = v.Texture + offset }));
            }
            return AvatarTexturePacking.Pack(sources, vertices).Pack();
        }
        finally { entity.OnBlockUnloaded(); foreach (var mesh in pool.Meshes) mesh.Dispose(); }
    }
}
