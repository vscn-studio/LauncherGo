namespace LauncherGo.Ui.Configuration;

internal sealed class EasyTierPeer
{
    // Older launchers already ignore comment lines when resolving peers.
    private const string DisabledPrefix = "# launchergo-disabled: ";
    public bool Enabled { get; set; } = true;
    public bool IsComment { get; private init; }
    public string Address { get; set; } = "";

    public static List<EasyTierPeer> Read(string text) => text.Split(['\r', '\n', ';'],
        StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(line =>
        line.StartsWith(DisabledPrefix, StringComparison.Ordinal)
            ? new EasyTierPeer { Enabled = false, Address = line[DisabledPrefix.Length..] }
            : new EasyTierPeer { Address = line, IsComment = line.StartsWith('#') }).ToList();

    public static string Write(IEnumerable<EasyTierPeer> peers)
    {
        var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var lines = new List<string>();
        foreach (var peer in peers)
        {
            string value = peer.Address.Trim();
            if (!peer.IsComment && (value.Length == 0 || value.StartsWith('#') || value.IndexOfAny(['\n', '\r', ';']) >= 0 || !addresses.Add(value)))
                throw new InvalidDataException("每行填写一个不同的节点地址或订阅地址。 / Enter one distinct peer or subscription per row.");
            lines.Add(peer.IsComment || peer.Enabled ? value : DisabledPrefix + value);
        }
        return string.Join(Environment.NewLine, lines);
    }
}
