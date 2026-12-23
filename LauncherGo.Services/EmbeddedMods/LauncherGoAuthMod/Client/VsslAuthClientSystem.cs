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
    private ServerAuthDialog? _activeDialog;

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
        CloseActiveDialog();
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
            OpenDialog(packet);
            return;
        }
        if (packet.Mode != "select")
        {
            var url = NormalizeAuthUrl(packet.AuthUrl);
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
                return;
        }
        OpenDialog(packet);
    }

    private void OpenDialog(AuthChallengePacket packet)
    {
        if (_clientApi is null)
            return;

        CloseActiveDialog();
        var dialog = new ServerAuthDialog(_clientApi, packet, SendMethod);
        _activeDialog = dialog;
        dialog.OnClosed += () =>
        {
            if (ReferenceEquals(_activeDialog, dialog))
                _activeDialog = null;
        };
        dialog.TryOpen();
    }

    private void CloseActiveDialog()
    {
        var dialog = _activeDialog;
        _activeDialog = null;
        if (dialog?.IsOpened() == true)
            dialog.TryClose();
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
            CloseActiveDialog();
            if (packet.OpenCharacterSelection)
                OpenCharacterSelection();
            if (!string.IsNullOrWhiteSpace(packet.Message))
                OpenDialog(new AuthChallengePacket { ChallengeId = Guid.NewGuid().ToString("N"), Mode = "notice", Message = packet.Message });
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
        int methodCount = (_packet.AllowsOfficial ? 1 : 0) + (_packet.AllowsDiscourse ? 1 : 0) + (_packet.AllowsOAuth2 ? 1 : 0);
        double dialogHeight = selecting ? Math.Max(250, 166 + methodCount * 50) : notice ? 220 : 260;
        var bounds = ElementBounds.Fixed(0, 0, 540, dialogHeight).WithAlignment(EnumDialogArea.CenterMiddle);
        var composer = capi.Gui.CreateCompo("serverauth-dialog-" + _packet.ChallengeId, bounds)
            .AddShadedDialogBG(ElementBounds.Fill, true)
            .AddDialogTitleBar(Text("服务器认证", "Server authentication"), OnTitleBarClose)
            .BeginChildElements(ElementBounds.Fixed(30, 48, 480, dialogHeight - 72));

        if (notice)
        {
            composer.AddStaticText(_packet.Message, CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 480, 92));
            composer.AddButton(Text("关闭", "Close"), () => { TryClose(); return true; }, ElementBounds.Fixed(0, 108, 480, 38));
        }
        else if (selecting)
        {
            composer.AddStaticText(
                Text("请选择一种可用的认证方式。认证完成前窗口会保持打开。", "Choose one of the available authentication methods. This window stays open until authentication is complete."),
                CairoFont.WhiteDetailText(),
                ElementBounds.Fixed(0, 0, 480, 48));

            double y = 58;
            if (_packet.AllowsOfficial)
            {
                composer.AddButton(Text("Vintage Story 正版账号", "Vintage Story account"), () => Select("official"), ElementBounds.Fixed(0, y, 480, 40));
                y += 50;
            }
            if (_packet.AllowsDiscourse)
            {
                composer.AddButton(Text("Discourse 社区账号", "Discourse community account"), () => Select("discourse"), ElementBounds.Fixed(0, y, 480, 40));
                y += 50;
            }
            if (_packet.AllowsOAuth2)
                composer.AddButton("OAuth2 / OIDC", () => Select("oauth2"), ElementBounds.Fixed(0, y, 480, 40));

            if (methodCount == 0)
                composer.AddStaticText(Text("服务器当前没有可用的认证方式，请联系管理员。", "No authentication method is currently available. Contact the server administrator."), CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, y, 480, 52));
        }
        else
        {
            var url = (_packet.AuthUrl?.Trim() ?? string.Empty).Replace("^&", "&", StringComparison.Ordinal);
            composer.AddStaticText(Text("认证链接已生成。点击“打开浏览器”完成认证，也可以复制链接。认证成功后此窗口会自动关闭。", "Your sign-in link is ready. Open it in your browser or copy the link. This window closes automatically after authentication succeeds."), CairoFont.WhiteDetailText(), ElementBounds.Fixed(0, 0, 480, 64));
            composer.AddTextInput(ElementBounds.Fixed(0, 72, 480, 38), _ => { }, CairoFont.TextInput(), "authurl");
            composer.GetTextInput("authurl").SetValue(url);
            composer.AddButton(Text("复制链接", "Copy link"), () =>
            {
                try { capi.Forms.SetClipboardText(url); }
                catch (Exception ex) { capi.Logger.Warning("Could not copy ServerAuth link: {0}", ex.Message); }
                return true;
            }, ElementBounds.Fixed(0, 126, 230, 40));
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
            }, ElementBounds.Fixed(250, 126, 230, 40));
        }

        SingleComposer = composer.EndChildElements().Compose();
        base.OnGuiOpened();
    }

    private bool Select(string method)
    {
        _sendMethod(method);
        return true;
    }

    public override bool OnEscapePressed()
    {
        if (_packet.Mode == "notice")
            return base.OnEscapePressed();

        return true;
    }

    private void OnTitleBarClose()
    {
        if (_packet.Mode == "notice")
            TryClose();
    }
}
