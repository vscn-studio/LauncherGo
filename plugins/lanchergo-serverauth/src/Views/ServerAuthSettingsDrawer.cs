using Avalonia.Controls;
using LauncherGo.Domains.Models;
using LauncherGo.ServerAuth.Services;
using LauncherGo.PluginSdk;
using static LauncherGo.PluginSdk.ExtensionLayout;

namespace LauncherGo.ServerAuth.Views;

internal static class ServerAuthSettingsDrawer
{
    public static async Task OpenAsync(InstanceProfile profile, ILauncherGoExtensionApi api,
        ILauncherGoExtensionUi ui, Func<Task> reload)
    {
        var service = api.Authentication;
        var saved = await service.LoadSettingsAsync(profile);
        var enabled = new CheckBox { Content = L("启用 ServerAuth", "Enable ServerAuth"), IsChecked = saved.Enabled };
        var loginTimeout = Number(saved.LoginTimeoutSeconds, 10, int.MaxValue);
        var remember = Number(saved.RememberSessionMinutes, 0, int.MaxValue);
        var discourseEnabled = new CheckBox { Content = L("启用 Discourse", "Enable Discourse"), IsChecked = saved.Discourse.Enabled };
        var discourseBase = new TextBox { Text = saved.Discourse.BaseUrl };
        var discourseSecret = Secret(saved.Discourse.SharedSecret);
        var discoursePublic = new TextBox { Text = saved.Discourse.PublicCallbackBaseUrl };
        var discourseListen = new TextBox { Text = saved.Discourse.ListenPrefix };
        var oauthEnabled = new CheckBox { Content = L("启用 OAuth2/OIDC", "Enable OAuth2/OIDC"), IsChecked = saved.OAuth2.Enabled };
        var discovery = new TextBox { Text = saved.OAuth2.DiscoveryUrl };
        var authorization = new TextBox { Text = saved.OAuth2.AuthorizationEndpoint };
        var token = new TextBox { Text = saved.OAuth2.TokenEndpoint };
        var userInfo = new TextBox { Text = saved.OAuth2.UserInfoEndpoint };
        var clientId = new TextBox { Text = saved.OAuth2.ClientId };
        var clientSecret = Secret(saved.OAuth2.ClientSecret);
        var scope = new TextBox { Text = saved.OAuth2.Scope };
        var oauthPublic = new TextBox { Text = saved.OAuth2.PublicCallbackBaseUrl };
        var oauthListen = new TextBox { Text = saved.OAuth2.ListenPrefix };
        var userIdClaim = new TextBox { Text = saved.OAuth2.UserIdClaim };
        var usernameClaim = new TextBox { Text = saved.OAuth2.UsernameClaim };
        var displayNameClaim = new TextBox { Text = saved.OAuth2.DisplayNameClaim };
        var emailClaim = new TextBox { Text = saved.OAuth2.EmailClaim };
        var general = Fields((L("登录超时（秒）", "Login timeout (seconds)"), loginTimeout), (L("记住会话（分钟）", "Remember session (minutes)"), remember));
        general.Children.Insert(0, enabled);
        var discourse = Fields((L("站点地址", "Site URL"), discourseBase), (L("共享密钥", "Shared secret"), discourseSecret), (L("公开回调地址", "Public callback URL"), discoursePublic), (L("监听地址", "Listen address"), discourseListen));
        discourse.Children.Insert(0, discourseEnabled);
        var oauth = Fields((L("Discovery 地址", "Discovery URL"), discovery), (L("授权端点", "Authorization endpoint"), authorization), (L("令牌端点", "Token endpoint"), token), (L("用户信息端点", "UserInfo endpoint"), userInfo),
            (L("客户端 ID", "Client ID"), clientId), (L("客户端密钥", "Client secret"), clientSecret), ("Scope", scope), (L("公开回调地址", "Public callback URL"), oauthPublic), (L("监听地址", "Listen address"), oauthListen),
            (L("用户 ID Claim", "User ID claim"), userIdClaim), (L("用户名 Claim", "Username claim"), usernameClaim), (L("显示名 Claim", "Display name claim"), displayNameClaim), (L("邮箱 Claim", "Email claim"), emailClaim));
        oauth.Children.Insert(0, oauthEnabled);
        ui.OpenForm("ServerAuth · " + profile.Name, IconTabs((L("基本", "General"), "Settings", general), ("Discourse", "MessagesSquare", discourse),
            ("OAuth2 / OIDC", "KeyRound", oauth)), async () =>
        {
            var settings = new ServerAuthSettings
            {
                Enabled = enabled.IsChecked == true,
                LoginTimeoutSeconds = (int)(loginTimeout.Value ?? 60),
                RememberSessionMinutes = (int)(remember.Value ?? 30),
                Discourse = new ServerAuthDiscourseSettings
                {
                    Enabled = discourseEnabled.IsChecked == true, BaseUrl = Text(discourseBase), SharedSecret = Text(discourseSecret),
                    PublicCallbackBaseUrl = Text(discoursePublic), ListenPrefix = Text(discourseListen)
                },
                OAuth2 = new ServerAuthOAuth2Settings
                {
                    Enabled = oauthEnabled.IsChecked == true, DiscoveryUrl = Text(discovery), AuthorizationEndpoint = Text(authorization),
                    TokenEndpoint = Text(token), UserInfoEndpoint = Text(userInfo), ClientId = Text(clientId), ClientSecret = Text(clientSecret),
                    Scope = Text(scope), PublicCallbackBaseUrl = Text(oauthPublic), ListenPrefix = Text(oauthListen), UserIdClaim = Text(userIdClaim),
                    UsernameClaim = Text(usernameClaim), DisplayNameClaim = Text(displayNameClaim), EmailClaim = Text(emailClaim)
                }
            };
            await service.SaveSettingsAsync(profile, settings);
            api.Log(string.Format(L("已保存实例 {0} 的 ServerAuth 配置。", "ServerAuth settings saved for {0}."), profile.Name), "Information");
            await ServerAuthReload.ReloadAsync(api.Servers, profile.Id);
            await reload();
        });
    }

    private static NumericUpDown Number(int value, double min, double max) =>
        new() { Minimum = (decimal)min, Maximum = (decimal)max, Value = value, FormatString = "0", Width = 140 };

    private static TextBox Secret(string value) => new() { Text = value, PasswordChar = '●' };

    private static string Text(TextBox box) => box.Text?.Trim() ?? string.Empty;
}
