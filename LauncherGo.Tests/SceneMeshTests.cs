using System.Text.Json;
using ServerMap.Configuration;
using ServerMap.Render;
using Xunit;

namespace LauncherGo.Tests;

public sealed class SceneMeshTests : IDisposable
{
    private readonly string root = Path.Combine(Path.GetTempPath(), "servermap-scene-" + Guid.NewGuid().ToString("N"));
    public SceneMeshTests() => Directory.CreateDirectory(root);
    public void Dispose() => Directory.Delete(root, true);
    private static SceneMesh Mesh() => new(-1, 2, -2, "abcd1234", [new SceneLayer(
        [0,0,0, 1,0,0, 0,1,0, 10,0,10, 11,0,10, 10,1,10],
        [0,0, 1,0, 0,1, 0,0, 1,0, 0,1], Enumerable.Repeat((byte)255,24).ToArray(),
        [0,1,2,3,4,5], [0,330]), new([],[],[],[],[]), new([],[],[],[],[]), new([],[],[],[],[])]);
    private static JsonDocument Json(byte[] glb)
    {
        Assert.Equal(0x46546c67, BitConverter.ToInt32(glb, 0)); Assert.Equal(2, BitConverter.ToInt32(glb,4));
        Assert.Equal(glb.Length,BitConverter.ToInt32(glb,8));
        return JsonDocument.Parse(glb.AsMemory(20,BitConverter.ToInt32(glb,12)));
    }
    [Fact]
    public void HiddenGeometryIsRemovedFromAllBuffers()
    {
        var mesh=Mesh(); var glb=mesh.ToGlb((x,z)=>x < -25 && z < -55,"/atlas.png");
        using var json=Json(glb);var document=json.RootElement;
        var position=document.GetProperty("meshes")[0].GetProperty("primitives")[0].GetProperty("attributes").GetProperty("POSITION").GetInt32();
        var accessor=document.GetProperty("accessors")[position]; Assert.Equal(3,accessor.GetProperty("count").GetInt32());
        Assert.Equal(1,accessor.GetProperty("max")[0].GetSingle());
        foreach(var a in document.GetProperty("accessors").EnumerateArray())Assert.Equal(3,a.GetProperty("count").GetInt32());
    }
    [Fact]
    public void ModelExtendingIntoHiddenColumnIsRemoved()
    {
        var mesh=Mesh(); var glb=mesh.ToGlb((x,z)=>x == -32 && z == -64,"/atlas.png");
        using var visible=Json(glb);Assert.Equal(1,visible.RootElement.GetProperty("meshes").GetArrayLength());
        mesh.Layers[0].Positions[3]=2;
        using var hidden=Json(mesh.ToGlb((x,z)=>x == -32 && z == -64,"/atlas.png"));
        Assert.False(hidden.RootElement.TryGetProperty("meshes",out _));
        Assert.False(hidden.RootElement.TryGetProperty("accessors",out _));
    }
    [Fact]
    public void EmptySceneReplacesDeletedBuildingAndRoundTrips()
    {
        var path=Path.Combine(root,"chunk.br");Mesh().Save(path);Assert.Equal(2,SceneMesh.Load(path).Triangles);
        var empty=Mesh() with { Layers=[new([],[],[],[],[]),new([],[],[],[],[]),new([],[],[],[],[]),new([],[],[],[],[])] };
        empty.Save(path);Assert.Equal(0,SceneMesh.Load(path).Triangles);
        using var json=Json(SceneMesh.Load(path).ToGlb((_,_)=>true,"/atlas.png"));Assert.False(json.RootElement.GetProperty("scenes")[0].TryGetProperty("nodes",out _));
    }
    [Fact]
    public void RuntimeAtlasIsNotReleasedWhenAnotherPartOfItsObjectIsHidden()
    {
        var mesh = Mesh();
        var layer = mesh.Layers[0] with { TextureKey = "private", TexturePng = [1,2,3,4], VisibilityBounds = [0,0,10,10] };
        mesh = mesh with { Layers = [new([],[],[],[],[]),new([],[],[],[],[]),new([],[],[],[],[]),new([],[],[],[],[]),layer] };
        using var json = Json(mesh.ToGlb((x,z)=>x < -25 && z < -55,"/atlas.png"));
        Assert.False(json.RootElement.TryGetProperty("images",out _));
        Assert.False(json.RootElement.TryGetProperty("meshes",out _));
    }
    [Fact]
    public void MigrationEnablesOldConfigExactlyOnceAndReloadRespectsDisable()
    {
        var path=Path.Combine(root,"servermap.json");File.WriteAllText(path,"{\"Enable3D\":false}");
        var config=ServerMapConfig.Load(path,_=>{});Assert.True(config.Enable3D);Assert.Equal(1,config.SceneConfigVersion);
        config.Enable3D=false;File.WriteAllText(path,JsonSerializer.Serialize(config));
        Assert.False(ServerMapConfig.Load(path,_=>{}).Enable3D);
        var current=new ServerMapConfig();Assert.True(ServerMapConfig.TryReload(path,current,out _));Assert.False(current.Enable3D);
        File.WriteAllText(path,"{\"Enable3D\":false}");
        Assert.True(ServerMapConfig.TryReload(path,current,out _));Assert.True(current.Enable3D);
        Assert.Equal(1,JsonSerializer.Deserialize<ServerMapConfig>(File.ReadAllText(path))!.SceneConfigVersion);
    }
    [Fact]
    public void NewConfigEnables3DAndExportsSeparateLighting()
    {
        Assert.True(ServerMapConfig.Load(Path.Combine(root,"new.json"),_=>{}).Enable3D);
        using var json=Json(Mesh().ToGlb((_,_)=>true,"/servermap/api/v1/3d/materials/test/atlas.png"));
        var document=json.RootElement;Assert.True(document.GetProperty("meshes")[0].GetProperty("primitives")[0].GetProperty("attributes").TryGetProperty("_LIGHT",out _));
        Assert.StartsWith("/servermap/",document.GetProperty("images")[0].GetProperty("uri").GetString());
        var glb=Mesh().ToGlb((_,_)=>true,"/api/v1/3d/materials/abcd1234/atlas.png");
        var fixture=Environment.GetEnvironmentVariable("SERVERMAP_SCENE_FIXTURE");
        if(!string.IsNullOrWhiteSpace(fixture))File.WriteAllBytes(fixture,glb);
    }
}
