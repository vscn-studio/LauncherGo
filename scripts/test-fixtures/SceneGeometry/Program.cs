using System.Reflection;
using System.Runtime.CompilerServices;
using ServerMap.Render;
using ServerMap.Network;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

if (args.Length != 1) throw new ArgumentException("GameRoot required");
var gameRoot = Path.GetFullPath(args[0]);
AppDomain.CurrentDomain.AssemblyResolve += (_, request) =>
{
    var name = new AssemblyName(request.Name).Name + ".dll";
    foreach (var folder in new[] { gameRoot, Path.Combine(gameRoot,"Lib"), Path.Combine(gameRoot,"Mods") })
    { var path = Path.Combine(folder,name); if(File.Exists(path)) return Assembly.LoadFrom(path); }
    return null;
};
System.Runtime.InteropServices.NativeLibrary.SetDllImportResolver(Assembly.LoadFrom(Path.Combine(gameRoot,"Lib","SkiaSharp.dll")),
    (name, assembly, search) => name == "libSkiaSharp" ? System.Runtime.InteropServices.NativeLibrary.Load(Path.Combine(gameRoot,"Lib","libSkiaSharp.dll")) : IntPtr.Zero);
Checks.Run();
if (Environment.GetEnvironmentVariable("SERVERMAP_CATALOG_FIXTURE") is { Length: > 0 } sceneCatalog)
{
    var manifest=Environment.GetEnvironmentVariable("SERVERMAP_CATALOG_REGISTRY") ?? throw new ArgumentException("SERVERMAP_CATALOG_REGISTRY required");
    using var definitions=System.Text.Json.JsonDocument.Parse(File.ReadAllText(manifest));
    var registry=definitions.RootElement.GetProperty("blocks").EnumerateArray().Select(b=>new Block {
        BlockId=b.GetProperty("id").GetInt32(),Code=new AssetLocation(b.GetProperty("code").GetString()) }).ToList();
    var api=Stub.Make<ICoreAPI>(("get_World",Stub.Make<IWorldAccessor>(("get_Blocks",registry))));
    var catalog=MaterialCatalog.Import(File.ReadAllBytes(sceneCatalog),api);
    var soil=catalog.Get(registry.Single(b=>b.Code.ToString()=="game:soil-medium-normal").Id);
    var grass=catalog.Get(registry.Single(b=>b.Code.ToString()=="game:tallgrass-mediumshort-free").Id);
    if(catalog.HasUncapturedBlocks || soil.R==0) throw new Exception("Real cached terrain failed to restore");
    Console.WriteLine($"Real catalog restored: {catalog.BlockCount} blocks, soil RGB {soil.R}/{soil.G}/{soil.B}, grass {grass.Geometry}.");
    var transfer=catalog.Export();
    if(transfer.Length>64*1024*1024)throw new Exception("Real catalog exceeds the network transfer limit");
    Console.WriteLine($"Real catalog transfer: {transfer.Length/1048576d:F1} MiB (limit 64 MiB).");
}

public class Stub : DispatchProxy
{
    public Dictionary<string,object> Values = new();
    protected override object? Invoke(MethodInfo? method, object?[]? args) => Values.GetValueOrDefault(method!.Name) is System.Func<object?[]?,object?> callback
        ? callback(args) : Values.GetValueOrDefault(method!.Name);
    public static T Make<T>(params (string,object)[] values) where T:class
    {
        var proxy=Create<T,Stub>(); var stub=(Stub)(object)proxy;
        foreach(var (key,value) in values)stub.Values[key]=value;
        return proxy;
    }
}
static class Checks
{
    public static void Run()
    {
        var native = new Block { BlockId=0,Code=new AssetLocation("game:air") };
        var registry = new List<Block>{native};
        var api=Stub.Make<ICoreAPI>(("get_World",Stub.Make<IWorldAccessor>(("get_Blocks",registry))));
        var constructor=typeof(MaterialCatalog).GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance).Single();
        var cells=new List<byte[]>{new byte[64*64*4],Enumerable.Repeat((byte)255,64*64*4).ToArray()};
        MaterialCatalog Create(BlockMaterialInfo[] blocks) => (MaterialCatalog)constructor.Invoke([blocks,cells,1,1,0,0,0,0,null]);
        var empty=Create(new BlockMaterialInfo[1]);
        var info=(BlockMaterialInfo)RuntimeHelpers.GetUninitializedObject(typeof(BlockMaterialInfo));
        foreach(var property in typeof(BlockMaterialInfo).GetProperties().Where(p=>p.CanWrite))property.SetValue(info,property.GetValue(empty.MissingMaterial));
        typeof(BlockMaterialInfo).GetProperty("Id")!.SetValue(info,0);
        typeof(BlockMaterialInfo).GetProperty("Code")!.SetValue(info,"game:air");
        info.SourceBlock=native;
        var original=Create([info]);var bytes=original.Export();var restored=MaterialCatalog.Import(bytes,api);
        Require(restored.Fingerprint==original.Fingerprint,"Catalog transfer changed geometry/texture fingerprint");
        Require(ReferenceEquals(restored.Get(0).SourceBlock,native),"Runtime source block must be rebound on the server");
        registry[0]=new Block{BlockId=0,Code=new AssetLocation("game:changed")};
        try{MaterialCatalog.Import(bytes,api);throw new Exception("Mismatched registry accepted");}catch(InvalidDataException){}
        try{MaterialCatalog.Import([0,1,2,3],api);throw new Exception("Corrupt transfer accepted");}catch(Exception ex) when(ex is InvalidDataException or System.Text.Json.JsonException){}
        var model=new AvatarScene { Textures=[new(1,1,[255,255,255,255])],Vertices=[new(0,0,0,0,0,0),new(1,0,0,1,0,0),new(0,1,0,0,1,0)] };
        var layers=SceneObjectCache.Layers(AvatarScene.Unpack(model.Pack()),3,4,5,20,30,40,50).ToArray();
        Require(layers.Length==1&&layers[0].Columns[0]==163,"Object owner column lost");
        Require(layers[0].Positions[0]==3&&layers[0].Positions[1]==4&&layers[0].Positions[2]==5,"Object origin lost");
        Require(layers[0].TexturePng is {Length:>8},"Object atlas not encoded");
        CheckStagedTransfer(original);
        CheckTerrainSnapshot();
        var limitedType=typeof(MaterialCatalog).GetNestedType("CatalogReadStream",BindingFlags.NonPublic)!;
        using var limited=(Stream)Activator.CreateInstance(limitedType,new MemoryStream(new byte[5]),4L)!;
        Require(limited.Read(new byte[4])==4,"Bounded catalog stream rejected bytes within its limit");
        try { limited.ReadByte(); throw new Exception("Catalog decompression limit was not enforced"); } catch(InvalidDataException) { }
        Console.WriteLine("3D engine fixture passed: material round-trip, registry validation, corrupt payload, runtime source rebinding, object texture/coordinates, staged terrain/model transfer.");
    }
    private static void CheckTerrainSnapshot()
    {
        using var bitmap = new SkiaSharp.SKBitmap(2, 2);
        bitmap.Erase(new SkiaSharp.SKColor(120, 90, 65));
        using var image = SkiaSharp.SKImage.FromBitmap(bitmap);
        using var png = image.Encode(SkiaSharp.SKEncodedImageFormat.Png, 100);
        var texture = new AssetLocation("scene-fixture:textures/terrain.png");
        var asset = Stub.Make<IAsset>(("get_Location", texture), ("get_Data", png.ToArray()));
        var tintReads=0;
        var tintAsset=Stub.Make<IAsset>(("get_Location",new AssetLocation("scene-fixture:textures/tint.png")),
            ("get_Data",(System.Func<object?[]?,object?>)(_=>{tintReads++;return png.ToArray();})));
        var origin = Stub.Make<IAssetOrigin>(("GetAssets", new List<IAsset> { asset, tintAsset }));
        var faces=new[]{"north","east","south","west","up","down"}.ToDictionary(face=>face,face=>(object)new{texture="#all",uv=new[]{0,0,16,16}});
        var cubeJson=System.Text.Json.JsonSerializer.Serialize(new{textures=new{all="game:unknown"},elements=new[]{new{name="cube",from=new[]{0,0,0},to=new[]{16,16,16},faces}}});
        var cubeAsset=Stub.Make<IAsset>(("ToText",cubeJson));
        var assets = Stub.Make<IAssetManager>(("get_Origins", new List<IAssetOrigin> { origin }), ("GetMany", new List<IAsset>()), ("GetLocations", new List<AssetLocation>()),
            ("TryGet",(System.Func<object?[]?,object?>)(args=>(args![0] as AssetLocation)?.Path=="shapes/block/basic/cube.json"?cubeAsset:null)));
        var blocks = new List<Block> {
            new() { BlockId=0, Code=new AssetLocation("game:air"), DrawType=EnumDrawType.Empty },
            new() { BlockId=1, Code=new AssetLocation("scene-fixture:detail"), DrawType=EnumDrawType.JSON, Shape=new CompositeShape { Base=new AssetLocation("scene-fixture:detail") } },
            new() { BlockId=2, Code=new AssetLocation("scene-fixture:soil"), DrawType=EnumDrawType.Cube,
                ClimateColorMap="fixture-climate", ClimateColorMapResolved=new ColorMap { Texture=new CompositeTexture(new AssetLocation("scene-fixture:tint")) },
                Textures=new Dictionary<string,CompositeTexture> { ["all"]=new CompositeTexture(new AssetLocation("scene-fixture:terrain")) } },
            new() { BlockId=3, Code=new AssetLocation("scene-fixture:grass"), DrawType=EnumDrawType.Cross,
                Textures=new Dictionary<string,CompositeTexture> { ["all"]=new CompositeTexture(new AssetLocation("scene-fixture:terrain")) } },
            new() { BlockId=4, Code=new AssetLocation("scene-fixture:gravel"), DrawType=EnumDrawType.JSON, BlockMaterial=EnumBlockMaterial.Gravel,
                Shape=new CompositeShape { Base=new AssetLocation("game:block/basic/cube") },
                Attributes=Vintagestory.API.Datastructures.JsonObject.FromJson("{\"inContainerTexture\":{\"base\":\"scene-fixture:terrain\"}}") }
        };
        var api=Stub.Make<ICoreAPI>(("get_Assets",assets), ("get_Logger",Stub.Make<ILogger>()),
            ("get_World",Stub.Make<IWorldAccessor>(("get_Blocks",blocks))));
        using var capture=MaterialCatalog.CaptureSteps(api,publishTerrainFirst:true).GetEnumerator();
        MaterialCatalog? terrain=null,complete=null;
        while(capture.MoveNext()) if(capture.Current is { } snapshot) { if(terrain==null)terrain=snapshot;else complete=snapshot; }
        Require(terrain!=null && complete!=null,"Capture must publish terrain and complete snapshots");
        Require(tintReads is >0 and <=2,"Tint PNG was decoded repeatedly for the same climate/season");
        Require(terrain!.Get(2).R>0 && !terrain.HasMissingAsset(terrain.Get(2)),"Terrain snapshot still contains a black missing texture");
        Require(terrain.Get(1).Id==MaterialCatalog.MissingBlockId && complete!.Get(1).Id==1,"Detailed blocks must follow terrain without mutating the first snapshot");
        Require(MaterialCatalog.Import(terrain.Export(),api).Fingerprint==terrain.Fingerprint,"Partial terrain registry cannot round-trip");
        Require(terrain.Get(3).Geometry==BlockGeometryKind.Cross && !terrain.HasMissingAsset(terrain.Get(3)),"Grass must be included in the terrain snapshot");
        Require(terrain.Get(4).Geometry==BlockGeometryKind.Shape && !terrain.HasMissingAsset(terrain.Get(4)) && terrain.Get(4).R>0,
            "JSON gravel cube must have its authored terrain texture in the first snapshot, even on a headless server");
        var merged=terrain.WithFallback(complete!);
        Require(!merged.HasUncapturedBlocks && merged.Get(1).Geometry==complete!.Get(1).Geometry,"Fallback block geometry was replaced by a missing cube");
        Require(merged.Get(2).FaceTiles.SequenceEqual(terrain.Get(2).FaceTiles),"Terrain atlas tiles changed during merge");
        Require(terrain.HasUncapturedBlocks,"Merge mutated the partial input");
        Require(MaterialCatalog.Import(merged.Export(),api).Fingerprint==merged.Fingerprint,"Merged catalog cannot round-trip");
        // Reproduce the previously persisted partial catalog: grass has no entry.
        var oldBlocks=((BlockMaterialInfo[])typeof(MaterialCatalog).GetField("blocks",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(terrain)!).ToArray();
        oldBlocks[3]=null!;
        var oldCells=typeof(MaterialCatalog).GetField("cells",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(terrain)!;
        var oldPartial=(MaterialCatalog)typeof(MaterialCatalog).GetConstructors(BindingFlags.NonPublic|BindingFlags.Instance).Single()
            .Invoke([oldBlocks,oldCells,terrain.MissingMaterial.FaceTiles[0],terrain.ResolvedTextures,terrain.FallbackTextures,0,0,0,null]);
        var repaired=oldPartial.WithFallback(complete!);
        Require(repaired.Get(3).Geometry==BlockGeometryKind.Cross,"Old partial cache turned grass into a solid cube");
        var atlas=(byte[])typeof(MaterialCatalog).GetMethod("BuildAtlasPng",BindingFlags.NonPublic|BindingFlags.Instance)!.Invoke(repaired,null)!;
        using var decoded=SkiaSharp.SKBitmap.Decode(atlas);
        var uv=repaired.Uv(repaired.Get(3).FaceTiles[0],.5f,.5f);
        var pixel=decoded.GetPixel((int)(uv.U*decoded.Width),(int)((1-uv.V)*decoded.Height));
        Require(pixel.Red==120 && pixel.Green==90 && pixel.Blue==65,"Fallback shape sampled the wrong atlas tile after merging");
    }
    private static void CheckStagedTransfer(MaterialCatalog material)
    {
        var packets = new List<SceneAssetPart>();
        var channel = Stub.Make<IClientNetworkChannel>(("get_Connected", true),
            ("SendPacket", (System.Func<object?[]?,object?>)(args => { packets.Add((SceneAssetPart)args![0]!); return null; })));
        var api = Stub.Make<ICoreClientAPI>(("get_Logger", Stub.Make<ILogger>()));
        var system = new SceneAssetSystem();
        void Set(string field, object value) => typeof(SceneAssetSystem).GetField(field, BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(system, value);
        var tick = typeof(SceneAssetSystem).GetMethod("ClientTick", BindingFlags.NonPublic | BindingFlags.Instance)!;
        bool detailedCaptureStarted = false, disposed = false;
        IEnumerable<MaterialCatalog?> Capture()
        {
            try
            {
                yield return material;
                Require(packets.Any(p => p.Bytes.Length > 0 && p.HasMore), "Detailed models started before terrain was sent");
                detailedCaptureStarted = true;
                yield return material;
            }
            finally { disposed = true; }
        }
        Set("client", api); Set("clientChannel", channel); Set("captureId", new string('a', 32)); Set("capture", Capture().GetEnumerator());
        var timeout = System.Diagnostics.Stopwatch.StartNew();
        while (!disposed && timeout.ElapsedMilliseconds < 10000)
        { tick.Invoke(system, null); Thread.Sleep(5); }
        Require(disposed && detailedCaptureStarted, "Staged capture did not complete/dispose");
        Require(packets.Any(p => p.Bytes.Length > 0 && p.HasMore), "Terrain snapshot missing");
        Require(packets.Any(p => p.Bytes.Length > 0 && !p.HasMore), "Complete snapshot missing");
        Require(!packets.Any(p => p.Error.Length > 0), "Staged capture reported an error");
        system.Dispose();
    }
    private static void Require(bool value,string message){if(!value)throw new Exception(message);}
}
