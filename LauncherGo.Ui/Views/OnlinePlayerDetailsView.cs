using System.Globalization;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using LauncherGo.Abstractions.Services.I18n;
using LauncherGo.Domains.Models;

namespace LauncherGo.Ui.Views;

internal sealed class OnlinePlayerDetailsView : UserControl
{
    private readonly ServerOnlinePlayerInfo _player;
    private readonly ILocalizationService _language;
    private readonly HyperlinkButton _back = new() { HorizontalAlignment = HorizontalAlignment.Left };
    private readonly StackPanel _body = new() { Spacing = 10 };
    private ServerBridgeQueryResult? _result;

    internal OnlinePlayerDetailsView(ServerOnlinePlayerInfo player, ILocalizationService language,
        Func<ServerOnlinePlayerInfo, CancellationToken, Task<ServerBridgeQueryResult>> query, Action back)
    {
        _player = player;
        _language = language;
        _back.Click += (_, _) => back();
        var layout = new DockPanel();
        DockPanel.SetDock(_back, Dock.Top);
        layout.Children.Add(_back);
        layout.Children.Add(new ScrollViewer { Content = _body });
        Content = layout;
        ApplyLanguage();

        CancellationTokenSource? pending = null;
        Loaded += async (_, _) =>
        {
            _back.Focus();
            using var request = new CancellationTokenSource();
            pending = request;
            try
            {
                var result = await query(player, request.Token);
                if (!request.IsCancellationRequested) _result = result;
            }
            catch (Exception ex)
            {
                if (!request.IsCancellationRequested) _result = new ServerBridgeQueryResult { Error = ex.Message };
            }
            finally
            {
                if (pending == request) pending = null;
            }
            if (!request.IsCancellationRequested) ApplyLanguage();
        };
        Unloaded += (_, _) => pending?.Cancel();
    }

    internal void ApplyLanguage()
    {
        string T(string key) => _language[key];
        var data = _result is { Success: true } ? _result.Data : null;
        string? Read(string key) => data?[key]?.ToString();
        var culture = _language.CurrentCulture;
        string? Date(string key, DateTimeOffset? fallback) =>
            (DateTimeOffset.TryParse(Read(key), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var date)
                ? date : fallback)?.ToLocalTime().ToString("g", culture);

        _back.Content = "‹ " + T("InstanceOverviewPlayers");
        _body.Children.Clear();
        _body.Children.Add(new TextBlock { Text = Read("name") ?? _player.PlayerName, FontSize = 20,
            FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap });
        var fields = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), ColumnSpacing = 14, RowSpacing = 6 };
        _body.Children.Add(fields);
        void Field(string label, string? value)
        {
            var heading = new TextBlock { Text = label, Opacity = 0.75 };
            var content = new SelectableTextBlock { Text = string.IsNullOrWhiteSpace(value) ? "—" : value, TextWrapping = TextWrapping.Wrap };
            int row = fields.RowDefinitions.Count;
            fields.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            Grid.SetRow(heading, row);
            Grid.SetRow(content, row);
            Grid.SetColumn(content, 1);
            fields.Children.Add(heading);
            fields.Children.Add(content);
        }
        Field(T("InstanceMenuTitle"), _player.ProfileName);
        Field("UID", Read("uid") ?? _player.PlayerUid);
        Field(T("ModHeaderStatus"), _result?.ErrorCode == "player-not-online" ? T("GatewayOffline") : Read("connectionState") ?? _player.ConnectionState);
        Field(T("QqbotLatency") + " (ms)", Read("pingMs") ?? _player.PingMilliseconds?.ToString(culture));
        Field(T("QqbotJoined"), Date("joinedAtUtc", _player.JoinedAtUtc));
        Field(T("QqbotLastActive"), Date("lastActivityUtc", _player.LastActivityUtc));

        if (data != null || (_player.HasExtendedInfo && _result?.ErrorCode is not ("unsupported-capability" or "bridge-disabled")))
        {
            string? Extended(string key, string? snapshot) => data == null ? snapshot : Read(key);
            Field(T("QqbotGameMode"), Extended("gameMode", _player.GameMode));
            if (Extended("role", _player.Role) is { Length: > 0 } role) Field(T("ServerBridgePlayerPermissionRoles"), role);
            Field(T("QqbotDimension"), Extended("dimension", _player.Dimension?.ToString(culture)));
            var x = Extended("x", _player.X?.ToString(culture));
            var y = Extended("y", _player.Y?.ToString(culture));
            var z = Extended("z", _player.Z?.ToString(culture));
            Field(T("QqbotPosition2"), x != null && y != null && z != null ? $"X={x}, Y={y}, Z={z}" + T("QqbotRelativeToSpawn") : null);
        }
        if (data != null)
        {
            string? Range(string current, string maximum) => Read(current) is { } value && Read(maximum) is { } max
                ? $"{value} / {max}" : Read(current);
            Field(T("QqbotHealth"), Range("health", "maxHealth"));
            Field(T("QqbotSatiety"), Range("hunger", "maxHunger"));
            Field(T("QqbotInventory"), data["inventory"] is not JsonArray inventory ? null : inventory.Count == 0 ? T("QqbotEmpty2")
                : string.Join(Environment.NewLine, inventory.OfType<JsonObject>().Select(item => $"{item["name"]} × {item["quantity"]}")));
            return;
        }
        var message = _result switch
        {
            null => T("AdministrationLoading"),
            { ErrorCode: "unsupported-capability" } => T("QqbotExtendedPlayerInformationIsOffOrUnavailable"),
            { ErrorCode: "player-not-online" } => _language.Resolve("玩家已离线，无法读取实时资料。", "The player is offline. Live details are unavailable."),
            { ErrorCode: "bridge-disabled" or "instance-unavailable" } => T("QqbotServerBridgeIsUnavailablePlayerDetailsCould"),
            { Error.Length: > 0 } => _language.Format("QqbotCouldNotReadPlayerDetails", _result.Error),
            _ => T("QqbotServerBridgeIsUnavailablePlayerDetailsCould")
        };
        _body.Children.Add(new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap });
    }
}
