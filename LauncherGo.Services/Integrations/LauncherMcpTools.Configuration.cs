using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using LauncherGo.Abstractions.Services;
using LauncherGo.Domains.Models;
using ModelContextProtocol;

namespace LauncherGo.Services;

internal sealed partial class LauncherMcpTools
{
    private static readonly JsonSerializerOptions SettingsJson = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
    private IInstanceServerConfigService Config => Service<IInstanceServerConfigService>();

    internal static JsonObject Fields<T>(T settings) => JsonSerializer.SerializeToNode(settings, SettingsJson)!.AsObject();

    private static T Merge<T>(T original, JsonObject? changes, params string[] excluded)
    {
        if (changes == null) return original;
        var data = Fields(original);
        foreach (var (name, value) in changes)
        {
            if (!data.ContainsKey(name) || excluded.Contains(name, StringComparer.OrdinalIgnoreCase))
                throw new McpException(ServiceMessages.Format("McpToolsUnsupportedSetting", name));
            data[name] = value?.DeepClone();
        }
        return data.Deserialize<T>(SettingsJson)!;
    }

    [LauncherTool("get_instance_config", "查看服务器与世界设置"), Description("Read editable server and world settings. The server password is only reported as passwordSet.")]
    public async Task<object> GetConfig(string instanceId, CancellationToken token)
    {
        var p = Instance(instanceId);
        var common = await Config.LoadServerSettingsAsync(p, token);
        var server = Fields(common);
        server.Remove("password");
        server["passwordSet"] = !string.IsNullOrEmpty(common.Password);
        var world = Fields(await Config.LoadWorldSettingsAsync(p, token));
        world.Remove("appliedPreset");
        return new { server, world };
    }

    [LauncherTool("list_world_rules", "查看原版和模组世界规则及游戏风格"), Description("List vanilla and installed mod world rule keys, types, choices and ranges, plus available play styles. Optionally filter by category.")]
    public async Task<object> WorldRules(string instanceId, CancellationToken token, string? category = null)
    {
        var options = await Config.LoadWorldOptionsAsync(Instance(instanceId), token);
        return new { rules = options.Rules.Where(r => category == null || category.Equals(r.Definition.Category, StringComparison.OrdinalIgnoreCase))
            .Select(r => new { r.Definition.Key, r.Definition.Category, r.Definition.LabelZh, r.Definition.LabelEn, type = r.Definition.Type.ToString(),
                r.Value, r.Definition.Choices, r.Definition.Minimum, r.Definition.Maximum, r.Definition.OnlyDuringWorldCreate, r.Definition.SourceModId }),
            playStyles = options.PlayStyles.Select(s => new { s.Code, s.LabelZh, s.LabelEn }), options.ReadErrors };
    }

    [LauncherTool("update_instance_config", "修改服务器设置、世界设置和规则", Management = true, Destructive = true),
     Description("Patch fields from get_instance_config using camelCase keys. To update world rules supply a key/value map from list_world_rules. To set a password supply server.password. To change saves use activate_save.")]
    public async Task UpdateConfig(string instanceId, CancellationToken token, JsonObject? server = null, JsonObject? world = null,
        Dictionary<string, string>? rules = null)
    {
        var p = Instance(instanceId);
        if (server == null && world == null && rules == null) throw new McpException(ServiceMessages.Get("McpToolsProvideAtLeastOneSettingsChange"));
        var common = Merge(await Config.LoadServerSettingsAsync(p, token), server);
        var originalWorld = await Config.LoadWorldSettingsAsync(p, token);
        bool generated = !string.IsNullOrWhiteSpace(originalWorld.SaveFileLocation) &&
            new FileInfo(Path.GetFullPath(originalWorld.SaveFileLocation, p.DirectoryPath)) is { Exists: true, Length: > 0 };
        var updated = Merge(originalWorld, world, "saveFileLocation", "appliedPreset");
        if (generated && (updated.PlayStyle != originalWorld.PlayStyle || updated.Seed != originalWorld.Seed ||
            updated.WorldType != originalWorld.WorldType || updated.WorldHeight != originalWorld.WorldHeight))
            throw new McpException(ServiceMessages.Get("McpToolsSeedPlayStyleWorldTypeAndHeight"));
        var options = await Config.LoadWorldOptionsAsync(p, token);
        if (updated.PlayStyle != originalWorld.PlayStyle)
        {
            updated.AppliedPreset = options.PlayStyles.FirstOrDefault(s => s.Code == updated.PlayStyle) ?? throw new McpException(ServiceMessages.Get("McpToolsUnknownPlayStyle"));
            if (world?.ContainsKey("worldType") != true) updated.WorldType = updated.AppliedPreset.WorldType;
        }
        var changed = new List<WorldRuleValue>();
        foreach (var (key, value) in rules ?? [])
        {
            var rule = options.Rules.FirstOrDefault(r => r.Definition.Key == key) ?? throw new McpException(ServiceMessages.Format("McpToolsUnknownWorldRule", key));
            var d = rule.Definition;
            if (d.Type == WorldRuleType.Choice && !d.Choices.Contains(value)) throw new McpException(ServiceMessages.Format("McpToolsInvalidChoiceFor", key));
            if (d.Type is WorldRuleType.Number or WorldRuleType.Decimal &&
                (!decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) || n < d.Minimum || n > d.Maximum))
                throw new McpException(ServiceMessages.Format("McpToolsInvalidNumericValueFor", key));
            if (d.OnlyDuringWorldCreate && generated) throw new McpException(ServiceMessages.Format("McpToolsIsOnlyEditableBeforeWorldCreation", key));
            changed.Add(new() { Definition = d, Value = value });
        }
        await Config.SaveSettingsAsync(p, common, updated, changed, token);
    }
}
