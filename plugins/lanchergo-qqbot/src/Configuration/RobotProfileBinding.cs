using System.Globalization;

namespace LauncherGo.QQBot.Configuration;

public sealed class RobotProfileBinding
{
    public string ProfileId { get; set; } = string.Empty;

    public string GroupId { get; set; } = string.Empty;

    public string GroupName { get; set; } = string.Empty;

    public string SuperUserId { get; set; } = string.Empty;

    internal static List<RobotProfileBinding> NormalizeMany(IEnumerable<RobotProfileBinding>? bindings)
    {
        static string Id(string? value) =>
            long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var id) && id > 0
                ? id.ToString(CultureInfo.InvariantCulture) : string.Empty;

        var result = new List<RobotProfileBinding>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var names = new Dictionary<string, string>();
        foreach (var binding in bindings ?? [])
        {
            var profile = binding.ProfileId?.Trim() ?? "";
            var group = Id(binding.GroupId);
            var admin = Id(binding.SuperUserId);
            if (profile.Length == 0 && group.Length == 0 && admin.Length == 0) continue;
            if (group.Length > 0 && !string.IsNullOrWhiteSpace(binding.GroupName))
                names.TryAdd(group, binding.GroupName.Trim());
            if (seen.Add($"{profile}|{group}|{admin}"))
                result.Add(new() { ProfileId = profile, GroupId = group, SuperUserId = admin });
        }
        foreach (var binding in result)
            binding.GroupName = names.GetValueOrDefault(binding.GroupId, "");
        return result;
    }
}

public sealed class RobotTeleportPoint
{
    public string Name { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }

    public double Z { get; set; }
}

public static class RobotTeleportPointRules
{
    public const int MaxNameLength = 64;
    public const double MaxCoordinateMagnitude = 1_000_000_000d;

    public static bool TryNormalize(RobotTeleportPoint? source, out RobotTeleportPoint normalized)
    {
        normalized = new RobotTeleportPoint();
        var name = source?.Name?.Trim() ?? string.Empty;
        if (source is null ||
            string.IsNullOrWhiteSpace(name) ||
            name.Length > MaxNameLength ||
            name.Any(char.IsControl) ||
            !double.IsFinite(source.X) ||
            !double.IsFinite(source.Y) ||
            !double.IsFinite(source.Z) ||
            Math.Abs(source.X) > MaxCoordinateMagnitude ||
            Math.Abs(source.Y) > MaxCoordinateMagnitude ||
            Math.Abs(source.Z) > MaxCoordinateMagnitude)
        {
            return false;
        }

        normalized = new RobotTeleportPoint
        {
            Name = name,
            X = source.X,
            Y = source.Y,
            Z = source.Z
        };
        return true;
    }

    public static List<RobotTeleportPoint> NormalizeMany(IEnumerable<RobotTeleportPoint>? points)
    {
        var result = new List<RobotTeleportPoint>();
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var point in points ?? [])
        {
            if (TryNormalize(point, out var normalized) && names.Add(normalized.Name))
                result.Add(normalized);
        }
        return result;
    }
}
