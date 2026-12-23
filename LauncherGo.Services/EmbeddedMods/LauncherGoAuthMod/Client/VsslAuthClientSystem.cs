using System.Diagnostics;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.GameContent;
using VsslAuth.Network;
using static VsslAuth.VsslAuthModSystem;

namespace VsslAuth.Client;

public sealed class VsslAuthClientSystem : ModSystem
{
    private readonly HashSet<string> _openedChallenges = new(StringComparer.Ordinal);
    private ICoreClientAPI? _clientApi;
    private string _activeChallengeId = string.Empty;

    public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;
    public override double ExecuteOrder() => 0.12;

    public override void StartClientSide(ICoreClientAPI api)
    {
        _clientApi = api;
        api.Network.GetChannel(VsslAuthModSystem.ChannelName)
            .SetMessageHandler<AuthChallengePacket>(OnAuthChallenge)
            .SetMessageHandler<AuthStatePacket>(OnAuthState);
        api.Event.LeaveWorld += OnLeaveWorld;
    }

    public override void Dispose()
    {
        if (_clientApi is not null)
            _clientApi.Event.LeaveWorld -= OnLeaveWorld;
        _clientApi = null;
        base.Dispose();
    }

    private void OnLeaveWorld()
    {
        _openedChallenges.Clear();
        _activeChallengeId = string.Empty;
    }

    private void OnAuthChallenge(AuthChallengePacket packet)
    {
        if (_clientApi is null || packet is null || string.IsNullOrWhiteSpace(packet.ChallengeId) || !_openedChallenges.Add(packet.ChallengeId))
            return;
        _clientApi.Event.EnqueueMainThreadTask(() => HandleAuthChallenge(packet), "serverauth-handle-auth-challenge");
    }

    private void HandleAuthChallenge(AuthChallengePacket packet)
    {
        if (_clientApi is null)
            return;
        _activeChallengeId = packet.ChallengeId;
        if (packet.Mode == "notice")
        {
            new ServerAuthDialog(_clientApi, packet, SendMethod).TryOpen();
            return;
        }
        if (packet.Mode != "select")
        {
            var url = NormalizeAuthUrl(packet.AuthUrl);
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return;
        }
        new ServerAuthDialog(_clientApi, packet, SendMethod).TryOpen();
    }

    private void SendMethod(string method)
    {
        if (_clientApi is null || string.IsNullOrWhiteSpace(_activeChallengeId))
            return;
        _clientApi.Network.GetChannel(VsslAuthModSystem.ChannelName).SendPacket(new AuthMethodPacket
        {
            ChallengeId = _activeChallengeId,
            Method = method
        });
    }

    private void OnAuthState(AuthStatePacket packet)
    {
        if (_clientApi is null || packet is null)
            return;
        _clientApi.Event.EnqueueMainThreadTask(() =>
        {
            if (packet.OpenCharacterSelection)
                OpenCharacterSelection();
            if (!string.IsNullOrWhiteSpace(packet.Message))
                new ServerAuthDialog(_clientApi, new AuthChallengePacket { ChallengeId = Guid.NewGuid().ToString("N"), Mode = "notice", Message = packet.Message }, SendMethod).TryOpen();
        }, "serverauth-open-character-selection");
    }

    private void OpenCharacterSelection()
    {
        if (_clientApi is null)
            return;
        var modSystem = _clientApi.ModLoader.GetModSystem<CharacterSystem>(true);
        if (modSystem is null)
        {
            _clientApi.Logger.Warning("ServerAuth authenticated the player but could not open character selection because CharacterSystem is unavailable.");
            return;
        }
        if (_clientApi.Gui.LoadedGuis.Any(dialog => dialog is GuiDialogCreateCharacter && dialog.IsOpened()))
            return;
        var dialog = new GuiDialogCreateCharacter(_clientApi, modSystem);
        dialog.PrepAndOpen();
        dialog.OnClosed += () => _clientApi.PauseGame(false);
        _clientApi.Event.EnqueueMainThreadTask(() => _clientApi.PauseGame(true), "serverauth-pause-character-selection");
        _clientApi.Event.PushEvent("begincharacterselection", null);
    }

    private static string NormalizeAuthUrl(string rawUrl) => (rawUrl?.Trim() ?? string.Empty).Replace("^&", "&", StringComparison.Ordinal);
}

internal sealed class ServerAuthDialog : GuiDialogGeneric
{
    private readonly AuthChallengePacket _packet;
    private readonly Action<string> _sendMethod;

    public ServerAuthDialog(ICoreClientAPI api, AuthChallengePacket packet, Action<string> sendMethod)
        : base(Text("服务器认证", "Server authentication"), api)
    {
        _packet = packet;
        _sendMethod = sendMethod;
    }

    public override string ToggleKeyCombinationCode => null!;

    public override void OnGuiOpened()
    {
        bool selecting = _packet.Mode == "select";
        bool notice = _packet.Mode == "notice";
        var bounds = ElementBounds.Fixed(0, 0, 470, selecting ? 300 : notice ? 210 : 230).WithAlignment(EnumDialogArea.CenterMiddle);
        var composer = capi.Gui.CreateCompo("serverauth-dialog", bounds)
            .AddShadedDialogBG(ElementBounds.Fill, true)
            .AddDialogTitleBar(Text("服务器认证", "Server authentication"), OnTitleBarClose)
            .BeginChildElements(ElementBounds.Fixed(24, 42, 422, selecting ? 242 : notice ? 152 : 172));

        if (notice)
        {
            composer.AddStaticText(_packet.Message, CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 410, 82));
            composer.AddButton(Text("关闭", "Close"), () => { TryClose(); return true; }, ElementBounds.Fixed(0, 96, 410, 36));
        }
        else if (selecting)
        {
            composer.AddStaticText(Text("请选择认证方式", "Choose an authentication method"), CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 410, 28));
            composer.AddButton(Text("正版账号认证", "Game account"), () => Select("official"), ElementBounds.Fixed(0, 38, 410, 36));
            double y = 82;
            if (_packet.AllowsDiscourse)
            {
                composer.AddButton("Discourse", () => Select("discourse"), ElementBounds.Fixed(0, y, 410, 36));
                y += 44;
            }
            if (_packet.AllowsOAuth2)
                composer.AddButton("OAuth2 / OIDC", () => Select("oauth2"), ElementBounds.Fixed(0, y, 410, 36));
        }
        else
        {
            var url = (_packet.AuthUrl?.Trim() ?? string.Empty).Replace("^&", "&", StringComparison.Ordinal);
            composer.AddStaticText(Text("认证链接已生成。复制后在浏览器中打开。", "Your sign-in link is ready. Copy it and open it in a browser."), CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 410, 52));
            composer.AddTextInput(ElementBounds.Fixed(0, 56, 410, 38), _ => { }, CairoFont.TextInput(), "authurl");
            composer.GetTextInput("authurl").SetValue(url);
            composer.AddButton(Text("复制链接", "Copy link"), () =>
            {
                try { capi.Forms.SetClipboardText(url); }
                catch (Exception ex) { capi.Logger.Warning("Could not copy ServerAuth link: {0}", ex.Message); }
                return true;
            }, ElementBounds.Fixed(0, 108, 128, 36));
            composer.AddButton(Text("打开浏览器", "Open browser"), () =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
                }
                catch (Exception ex)
                {
                    capi.Logger.Warning("Could not open ServerAuth link in a browser: {0}", ex.Message);
                }
                return true;
            }, ElementBounds.Fixed(140, 108, 128, 36));
            composer.AddButton(Text("关闭", "Close"), () => { TryClose(); return true; }, ElementBounds.Fixed(280, 108, 130, 36));
        }

        SingleComposer = composer.EndChildElements().Compose();
        base.OnGuiOpened();
    }

    private bool Select(string method)
    {
        _sendMethod(method);
        TryClose();
        return true;
    }

    private void OnTitleBarClose() => TryClose();
}
