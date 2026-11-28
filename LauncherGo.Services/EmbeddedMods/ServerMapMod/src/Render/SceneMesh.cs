using System.IO.Compression;
using System.Text;
using System.Text.Json;
using ServerMap.Util;

namespace ServerMap.Render;

/// <summary>Private derived cache. Coordinates are local to a 32-block chunk, never world floats.</summary>
public sealed record SceneMesh(int X, int Y, int Z, string Material, SceneLayer[] Layers, string[]? MissingObjects = null)
{
    public int Triangles => Layers.Sum(layer => layer.Indices.Length / 3);
    public void Save(string path) => AtomicFile.Replace(path, temporary =>
    {
        using var file = File.Create(temporary);
        using var zip = new BrotliStream(file, CompressionLevel.Fastest);
        JsonSerializer.Serialize(zip, this);
    });

    public static SceneMesh Load(string path)
    {
        using var file = File.OpenRead(path);
        using var zip = new BrotliStream(file, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<SceneMesh>(zip) ?? throw new InvalidDataException("Empty scene cache");
    }

    // Filtering happens before serialization. Do not ship invisible vertices in unused accessors.
    // A model may extend outside its owning cell: require its entire triangle footprint to be visible.
    public byte[] ToGlb(Func<int, int, bool> visible, string atlasUri, float ambient = .28f)
    {
        var views = new List<object>(); var accessors = new List<object>(); var primitives = new List<object>();
        var materials = new List<object>(); var images = new List<object>(); var textures = new List<object>();
        var textureIndices = new Dictionary<string, int>();
        using var binary = new MemoryStream(); using var writer = new BinaryWriter(binary);
        int Attribute(float[] values, int components, bool bounds = false)
        {
            while (binary.Position % 4 != 0) writer.Write((byte)0);
            var start = (int)binary.Position;
            foreach (var value in values) writer.Write(value);
            var view = views.Count; views.Add(new { buffer = 0, byteOffset = start, byteLength = values.Length * 4 });
            var accessor = new Dictionary<string, object>
            {
                ["bufferView"] = view,
                ["componentType"] = 5126,
                ["count"] = values.Length / components,
                ["type"] = components == 1 ? "SCALAR" : "VEC" + components
            };
            if (bounds)
            {
                accessor["min"] = Enumerable.Range(0, components).Select(c => values.Where((_, i) => i % components == c).Min()).ToArray();
                accessor["max"] = Enumerable.Range(0, components).Select(c => values.Where((_, i) => i % components == c).Max()).ToArray();
            }
            accessors.Add(accessor); return accessors.Count - 1;
        }
        for (var layerIndex = 0; layerIndex < Layers.Length; layerIndex++)
        {
            var layer = Layers[layerIndex];
            // Runtime atlases can contain text or inventory appearances from other faces.
            // Authorize the complete object footprint before releasing any of its texture pages.
            if (layer.VisibilityBounds is { Length: 4 } bounds)
            {
                var allowed = true;
                for (var x = bounds[0]; x <= bounds[2] && allowed; x++)
                    for (var z = bounds[1]; z <= bounds[3]; z++)
                        if (!visible(X * 32 + x, Z * 32 + z)) { allowed = false; break; }
                if (!allowed) continue;
            }
            var positions = new List<float>(); var uvs = new List<float>(); var lights = new List<float>(); var colors = new List<float>();
            var normals = new List<float>();
            for (var triangle = 0; triangle < layer.Indices.Length / 3; triangle++)
            {
                var owner = layer.Columns[triangle];
                if (!visible(X * 32 + owner % 32, Z * 32 + owner / 32)) continue;
                var indices = layer.Indices.AsSpan(triangle * 3, 3);
                var a = Point(indices[0]); var b = Point(indices[1]); var c = Point(indices[2]);
                var minX = (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)) + .0001f);
                var maxX = (int)MathF.Floor(MathF.Max(a.X, MathF.Max(b.X, c.X)) - .0001f);
                var minZ = (int)MathF.Floor(MathF.Min(a.Z, MathF.Min(b.Z, c.Z)) + .0001f);
                var maxZ = (int)MathF.Floor(MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) - .0001f);
                bool allowed = true;
                for (var x = minX; x <= Math.Max(minX, maxX) && allowed; x++)
                    for (var z = minZ; z <= Math.Max(minZ, maxZ); z++)
                        if (!visible(X * 32 + x, Z * 32 + z)) { allowed = false; break; }
                if (!allowed) continue;
                var cross = System.Numerics.Vector3.Cross(b - a, c - a);
                if (cross.LengthSquared() < 1e-14f) continue;
                var normal = System.Numerics.Vector3.Normalize(cross);
                foreach (var index in indices)
                {
                    var p = Point(index); positions.AddRange([p.X, p.Y, p.Z]); normals.AddRange([normal.X, normal.Y, normal.Z]);
                    // Existing atlas UVs have an OpenGL bottom origin. glTF textures use a top origin.
                    uvs.AddRange([layer.Uvs[index * 2], 1 - layer.Uvs[index * 2 + 1]]);
                    var sky = layer.Lights[index * 4 + 3] / 255f;
                    for (var component = 0; component < 3; component++)
                    {
                        var light = layer.Lights[index * 4 + component] / 255f;
                        lights.Add(light); colors.Add(Math.Clamp(Math.Max(ambient, sky) + light, 0, 1));
                    }
                    lights.Add(sky);
                }
                System.Numerics.Vector3 Point(int index) => new(layer.Positions[index * 3], layer.Positions[index * 3 + 1], layer.Positions[index * 3 + 2]);
            }
            if (positions.Count == 0) continue;
            var pass = layerIndex < 4 ? layerIndex : layer.Pass;
            var textureKey = layer.TextureKey ?? Material;
            if (!textureIndices.TryGetValue(textureKey, out var textureIndex))
            {
                textureIndex = images.Count; textureIndices[textureKey] = textureIndex;
                images.Add(new { uri = layer.TexturePng == null ? atlasUri : "data:image/png;base64," + Convert.ToBase64String(layer.TexturePng) });
                textures.Add(new { name = textureKey, source = textureIndex, sampler = 0 });
            }
            materials.Add(new
            {
                name = new[] { "opaque", "cutout", "translucent", "liquid" }[pass],
                doubleSided = pass != 0,
                alphaMode = pass == 0 ? "OPAQUE" : pass == 1 ? "MASK" : "BLEND",
                alphaCutoff = .5,
                extensions = new Dictionary<string, object> { ["KHR_materials_unlit"] = new { } },
                pbrMetallicRoughness = new
                {
                    baseColorTexture = new { index = textureIndex },
                    metallicFactor = 0,
                    roughnessFactor = 1,
                    baseColorFactor = new[] { 1f, 1f, 1f, pass == 3 ? .75f : 1f }
                }
            });
            primitives.Add(new
            {
                attributes = new Dictionary<string, int>
                {
                    ["POSITION"] = Attribute(positions.ToArray(), 3, true),
                    ["NORMAL"] = Attribute(normals.ToArray(), 3),
                    ["TEXCOORD_0"] = Attribute(uvs.ToArray(), 2),
                    ["COLOR_0"] = Attribute(colors.ToArray(), 3),
                    ["_LIGHT"] = Attribute(lights.ToArray(), 4)
                },
                material = materials.Count - 1
            });
        }
        var document = new
        {
            asset = new { version = "2.0", generator = "ServerMap" },
            extensionsUsed = new[] { "KHR_materials_unlit" },
            scene = 0,
            scenes = new[] { new { nodes = primitives.Count == 0 ? Array.Empty<int>() : new[] { 0 } } },
            nodes = primitives.Count == 0 ? Array.Empty<object>() : new object[] { new { mesh = 0 } },
            meshes = primitives.Count == 0 ? Array.Empty<object>() : new object[] { new { primitives } },
            buffers = binary.Length == 0 ? Array.Empty<object>() : new object[] { new { byteLength = (int)binary.Length } },
            bufferViews = views,
            accessors,
            materials,
            images,
            samplers = new[] { new { magFilter = 9728, minFilter = 9728, wrapS = 33071, wrapT = 33071 } },
            textures
        };
        // glTF optional arrays have minItems=1. A fully masked/empty scene omits them altogether.
        var json = primitives.Count == 0
            ? JsonSerializer.SerializeToUtf8Bytes(new { asset = new { version = "2.0" }, scene = 0, scenes = new[] { new { } } })
            : JsonSerializer.SerializeToUtf8Bytes(document);
        var padded = (json.Length + 3) & ~3;
        using var result = new MemoryStream(); using var glb = new BinaryWriter(result, Encoding.UTF8, true);
        glb.Write(0x46546c67); glb.Write(2); glb.Write(12 + 8 + padded + (binary.Length > 0 ? 8 + (int)binary.Length : 0));
        glb.Write(padded); glb.Write(0x4e4f534a); glb.Write(json);
        while (result.Position % 4 != 0) glb.Write((byte)32);
        if (binary.Length > 0) { glb.Write((int)binary.Length); glb.Write(0x004e4942); glb.Write(binary.ToArray()); }
        return result.ToArray();
    }
}

public sealed record SceneLayer(float[] Positions, float[] Uvs, byte[] Lights, int[] Indices, ushort[] Columns,
    string? TextureKey = null, byte[]? TexturePng = null, int Pass = 0, int[]? VisibilityBounds = null);
