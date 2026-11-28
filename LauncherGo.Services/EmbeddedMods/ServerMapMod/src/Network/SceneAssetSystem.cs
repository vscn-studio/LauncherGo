using System.Diagnostics;
using System.Security.Cryptography;
using ProtoBuf;
using ServerMap.Render;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace ServerMap.Network;

[ProtoContract]
public sealed class SceneAssetRequest
{
    [ProtoMember(1)] public string Id { get; set; } = "";
}
[ProtoContract]
public sealed class SceneAssetPart
{
    [ProtoMember(1)] public string Id { get; set; } = "";
    [ProtoMember(2)] public int Index { get; set; }
    [ProtoMember(3)] public int Count { get; set; }
    [ProtoMember(4)] public byte[] Bytes { get; set; } = [];
    [ProtoMember(5)] public string Hash { get; set; } = "";
    [ProtoMember(6)] public string Error { get; set; } = "";
    [ProtoMember(7)] public bool HasMore { get; set; }
    [ProtoMember(8)] public string Progress { get; set; } = "";
}

/// <summary>Versioned, requested transfers only. Game-dependent capture advances on the client thread.</summary>
public sealed class SceneAssetSystem : ModSystem
{
    private const int PartSize = 60 * 1024, MaxBytes = 64 * 1024 * 1024;
    private ICoreClientAPI? client;
    private ICoreServerAPI? server;
    private IClientNetworkChannel? clientChannel;
    private IServerNetworkChannel? serverChannel;
    private long listener;
    private string captureId = "", receivingId = "", receivingPlayer = "";
    private long requestedAt;
    private readonly HashSet<string> requestedPlayers = new();
    private IEnumerator<MaterialCatalog?>? capture;
    private Task<byte[]>? export;
    private byte[]? payload;
    private string hash = "";
    private int sendIndex, receivedBytes;
    private byte[]?[]? parts;
    private bool connected, disposed;
    private string pendingCaptureId = "";
    private int captureStage;
    private long lastCaptureProgress;
    private SceneObjectRequest? objectCapture;
    private string objectKey = "", objectPlayer = "";
    private long objectRequestedAt;
    private byte[]?[]? objectParts;
    private SceneStore? Store => server?.ModLoader.GetModSystem<ServerMapModSystem>()?.WebServer?.Scene;

    public override void StartClientSide(ICoreClientAPI api)
    {
        client = api;
        clientChannel = api.Network.RegisterChannel("servermap-scene-assets").RegisterMessageType<SceneAssetRequest>()
            .RegisterMessageType<SceneAssetPart>().RegisterMessageType<SceneObjectRequest>().RegisterMessageType<SceneObjectPart>()
            .SetMessageHandler<SceneObjectRequest>(request => { if (api.World.Player?.HasPrivilege(Privilege.root) == true && request.Key.Length == 64 && request.Tree.Length <= 1024 * 1024) objectCapture = request; })
            .SetMessageHandler<SceneAssetRequest>(request =>
            {
                // Network requests can arrive before the local player/privileges.
                // Retain the request; capture starts only after readiness checks.
                if (request.Id.Length == 32) pendingCaptureId = request.Id;
            });
        listener = api.Event.RegisterGameTickListener(_ => ClientTick(), 50);
    }
    private void ResetCapture()
    { capture?.Dispose(); capture = null; export = null; payload = null; captureId = ""; pendingCaptureId = ""; sendIndex = 0; captureStage = 0; }
    private void ClientTick()
    {
        if (disposed || clientChannel == null || client == null) return;
        if (!clientChannel.Connected) { if (connected) ResetCapture(); connected = false; return; }
        connected = true;
        if (pendingCaptureId.Length > 0 && client.World.Player?.Entity != null && client.World.Player.HasPrivilege(Privilege.root))
        {
            var id = pendingCaptureId; ResetCapture(); captureId = id;
            capture = MaterialCatalog.CaptureSteps(client, publishTerrainFirst: true).GetEnumerator();
            lastCaptureProgress = 0;
            client.Logger.Notification("ServerMap 3D terrain material capture started; detailed models follow.");
        }
        if (objectCapture != null && capture == null && export == null)
        {
            var request = objectCapture; objectCapture = null;
            try
            {
                var bytes = Client.SceneObjectCapture.Capture(client, request); var count = (bytes.Length + PartSize - 1) / PartSize;
                for (var index = 0; index < count; index++) clientChannel.SendPacket(new SceneObjectPart
                {
                    Key = request.Key,
                    Index = index,
                    Count = count,
                    Bytes = bytes.AsSpan(index * PartSize, Math.Min(PartSize, bytes.Length - index * PartSize)).ToArray()
                });
            }
            catch (Exception ex) { clientChannel.SendPacket(new SceneObjectPart { Key = request.Key, Error = ex.Message[..Math.Min(256, ex.Message.Length)] }); }
        }
        if (captureId.Length == 0) return;
        try
        {
            if (Environment.TickCount64 - lastCaptureProgress >= 5000)
            {
                lastCaptureProgress = Environment.TickCount64;
                clientChannel.SendPacket(new SceneAssetPart { Id = captureId, Progress = captureStage == 0 ? "capturing-terrain" : "capturing-models" });
            }
            if (capture != null && export == null && payload == null)
            {
                var budget = Stopwatch.StartNew();
                do
                {
                    if (!capture.MoveNext()) { capture.Dispose(); capture = null; break; }
                    if (capture.Current is { } material)
                    { captureStage++; export = Task.Run(material.Export); break; }
                } while (budget.ElapsedMilliseconds < 5);
            }
            if (export?.IsCompleted == true)
            {
                payload = export.GetAwaiter().GetResult(); export = null;
                if (payload.Length > MaxBytes) throw new InvalidDataException("3D material transfer exceeds 64 MiB");
                hash = Convert.ToHexString(SHA256.HashData(payload)).ToLowerInvariant(); sendIndex = 0;
            }
            if (payload == null) return;
            var count = (payload.Length + PartSize - 1) / PartSize;
            for (var batch = 0; batch < 2 && sendIndex < count; batch++, sendIndex++)
                clientChannel.SendPacket(new SceneAssetPart
                {
                    Id = captureId,
                    Index = sendIndex,
                    Count = count,
                    Hash = hash,
                    HasMore = captureStage == 1,
                    Bytes = payload.AsSpan(sendIndex * PartSize, Math.Min(PartSize, payload.Length - sendIndex * PartSize)).ToArray()
                });
            if (sendIndex == count)
            {
                client.Logger.Notification("ServerMap 3D {0} materials sent ({1} bytes).", captureStage == 1 ? "terrain" : "complete", payload.Length);
                payload = null; sendIndex = 0;
                if (captureStage > 1) ResetCapture();
            }
        }
        catch (Exception ex)
        {
            client.Logger.Warning("ServerMap 3D material capture failed: {0}", ex);
            clientChannel.SendPacket(new SceneAssetPart { Id = captureId, Error = ex.Message[..Math.Min(256, ex.Message.Length)] }); ResetCapture();
        }
    }
    public override void StartServerSide(ICoreServerAPI api)
    {
        server = api;
        serverChannel = api.Network.RegisterChannel("servermap-scene-assets").RegisterMessageType<SceneAssetRequest>()
            .RegisterMessageType<SceneAssetPart>().RegisterMessageType<SceneObjectRequest>().RegisterMessageType<SceneObjectPart>()
            .SetMessageHandler<SceneAssetPart>(Receive).SetMessageHandler<SceneObjectPart>(ReceiveObject);
        listener = api.Event.RegisterGameTickListener(_ =>
        {
            if (api.ModLoader.GetModSystem<ServerMapModSystem>()?.WebServer is { } web)
                web.RequestSceneAssets = () => api.Event.EnqueueMainThreadTask(() => { requestedPlayers.Clear(); receivingId = ""; parts = null; Store?.Objects.Reset(); }, "servermap-recapture");
            if (Store?.Enabled != true) return;
            requestedPlayers.RemoveWhere(uid => !api.World.AllOnlinePlayers.Any(p => p.PlayerUID == uid));
            if (receivingId.Length > 0 && !api.World.AllOnlinePlayers.Any(p => p.PlayerUID == receivingPlayer))
            { receivingId = ""; parts = null; Store.AssetTransferState = "waiting-client"; }
            if (objectKey.Length > 0 && Environment.TickCount64 - objectRequestedAt > 120000)
            { Store.Objects.Retry(objectKey, "Client capture timeout"); objectKey = ""; objectParts = null; }
            if (objectKey.Length == 0 && receivingId.Length == 0 && Store.Objects.Next() is { } next)
            {
                var admin = api.World.AllOnlinePlayers.OfType<IServerPlayer>().FirstOrDefault(p => p.HasPrivilege(Privilege.root));
                if (admin != null) { objectKey = next.Key; objectPlayer = admin.PlayerUID; objectRequestedAt = Environment.TickCount64; serverChannel.SendPacket(next, admin); }
            }
            if (receivingId.Length > 0 && Environment.TickCount64 - requestedAt < 600000) return;
            if (receivingId.Length > 0)
            {
                Store.AssetTransferState = "capture-timeout";
                requestedPlayers.Remove(receivingPlayer);
                api.Logger.Warning("ServerMap 3D material capture timed out without progress; requesting a retry.");
            }
            parts = null; receivingId = "";
            foreach (var player in api.World.AllOnlinePlayers.OfType<IServerPlayer>())
            {
                if (!player.HasPrivilege(Privilege.root) || !requestedPlayers.Add(player.PlayerUID)) continue;
                receivingPlayer = player.PlayerUID; receivingId = Guid.NewGuid().ToString("N"); requestedAt = Environment.TickCount64;
                receivedBytes = 0; Store.AssetTransferState = "capturing";
                api.Logger.Notification("ServerMap 3D materials requested from {0}.", player.PlayerName);
                serverChannel.SendPacket(new SceneAssetRequest { Id = receivingId }, player); break;
            }
        }, 1000);
    }
    private void ReceiveObject(IServerPlayer player, SceneObjectPart packet)
    {
        if (Store == null || !player.HasPrivilege(Privilege.root) || player.PlayerUID != objectPlayer || packet.Key != objectKey || objectKey.Length == 0) return;
        if (packet.Error.Length > 0) { Store.Objects.Retry(objectKey, packet.Error[..Math.Min(256, packet.Error.Length)]); objectKey = ""; objectParts = null; return; }
        if (packet.Count is < 1 or > 52 || packet.Index < 0 || packet.Index >= packet.Count || packet.Bytes.Length is < 1 or > PartSize) return;
        objectParts ??= new byte[packet.Count][]; if (objectParts.Length != packet.Count) return;
        objectParts[packet.Index] = packet.Bytes; if (objectParts.Any(p => p == null)) return;
        try { using var output = new MemoryStream(); foreach (var part in objectParts) output.Write(part!); Store.Objects.Accept(objectKey, output.ToArray()); }
        catch (Exception ex) { Store.Objects.Retry(objectKey, ex.Message); }
        finally { objectParts = null; objectKey = ""; }
    }
    private void Receive(IServerPlayer player, SceneAssetPart packet)
    {
        if (disposed || Store == null || !player.HasPrivilege(Privilege.root) || player.PlayerUID != receivingPlayer || packet.Id != receivingId || receivingId.Length == 0) return;
        if (packet.Progress is "capturing-terrain" or "capturing-models")
        { requestedAt = Environment.TickCount64; Store.AssetTransferState = packet.Progress; return; }
        if (packet.Error.Length > 0)
        { Store.AssetTransferState = "capture-failed: " + packet.Error[..Math.Min(256, packet.Error.Length)]; receivingId = ""; parts = null; return; }
        if (packet.Count is < 1 or > 1100 || packet.Index < 0 || packet.Index >= packet.Count || packet.Bytes.Length is < 1 or > PartSize || packet.Hash.Length != 64) return;
        parts ??= new byte[packet.Count][];
        if (parts.Length != packet.Count) return;
        requestedAt = Environment.TickCount64;
        if (parts[packet.Index] == null) { parts[packet.Index] = packet.Bytes; receivedBytes += packet.Bytes.Length; }
        if (receivedBytes > MaxBytes) { receivingId = ""; parts = null; Store.AssetTransferState = "capture-too-large"; return; }
        Store.AssetTransferState = $"receiving:{parts.Count(p => p != null)}/{parts.Length}";
        if (parts.Any(p => p == null)) return;
        using var stream = new MemoryStream(receivedBytes);
        foreach (var part in parts) stream.Write(part!);
        var bytes = stream.ToArray(); parts = null; receivedBytes = 0;
        if (!packet.HasMore) receivingId = "";
        if (!string.Equals(Convert.ToHexString(SHA256.HashData(bytes)), packet.Hash, StringComparison.OrdinalIgnoreCase))
        { receivingId = ""; Store.AssetTransferState = "checksum-failed"; return; }
        Store.InstallAssets(bytes, packet.HasMore);
    }
    public override void Dispose()
    {
        disposed = true; ResetCapture(); parts = null;
        if (listener != 0) { client?.Event.UnregisterGameTickListener(listener); server?.Event.UnregisterGameTickListener(listener); }
    }
}
