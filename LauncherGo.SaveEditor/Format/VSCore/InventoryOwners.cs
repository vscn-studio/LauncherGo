namespace VSCore;

public sealed class EntityInfo
{
    public string? Species { get; set; }          // "equusdestrier:horse-adult-female-destrier" / "drifter-deep"
    public string? Domain { get; set; }           // "equusdestrier" / "game"; null for vanilla codes without a domain
    public string? Kind { get; set; }             // "horse", "wolf" — the first part of the code PATH, without the domain
    public string? SexAge { get; set; }           // "adult-male" (sex-age)

    /// <summary>Name given by the player (nametag): "Moonlight". Empty for most entities.
    /// This is the only human-readable name in the blob — searching for a horse by it has to work.</summary>
    public string? CustomName { get; set; }

    /// <summary>The code path without the domain: `equusdestrier:horse-adult-female-destrier` -> `horse-adult-female-destrier`.</summary>
    public string CodePath => PathOf(Species);

    /// <summary>The code path without the domain (the same operation as <see cref="CodePath" />, but for an arbitrary string).</summary>
    public static string PathOf(string? code)
    {
        if (code is null) return "";
        var i = code.IndexOf(':');
        return i < 0 ? code : code[(i + 1)..];
    }

    /// <summary>Code domain (`domain:path` -> `domain`), null if the string has no domain.</summary>
    public static string? DomainOf(string? code)
    {
        if (code is null) return null;
        var i = code.IndexOf(':');
        return i <= 0 ? null : code[..i];
    }

    public List<string> SpeciesCodes { get; set; } = new();
    public Dictionary<string, string> Attributes { get; } = new();
    public List<string> Tokens { get; set; } = new();
    public int ChunkX, ChunkY, ChunkZ;
    public int DataLength { get; set; }

    /// <summary>The record key in the `chunk` table and the ordinal of field 6 in its blob. The pair addresses
    /// the entity for an edit (EditSession) — without it the dump card does not know what exactly to change.</summary>
    public long Position { get; set; } = -1;
    public int Occurrence { get; set; } = -1;

    /// <summary>An "active"/meaningful node: it has a kind (`game:...`) or at least one recognised attribute.
    /// Empty nodes (neither a kind nor attributes) are treated as inactive junk and filtered out of the output.</summary>
    public bool HasInfo => Species is not null || Attributes.Count > 0;

    /// <summary>Attributes on one line for display on the card.</summary>
    public string AttributeSummary => string.Join(", ", Attributes.Keys);

    /// <summary>A user note on the entity (an editable field in the UI, never written to the save).</summary>
    public string? Note { get; set; }

    /// <summary>Inventories found in the ECX tree (`backpack`, `wearablesInv`, …).</summary>
    public List<InventoryInfo> Inventories { get; set; } = new();

    /// <summary>All fields from the ECX blob: "name = value" (best-effort, from the length-prefixed frame).</summary>
    public List<string> Fields { get; set; } = new();
    public string FieldsSummary => string.Join("\n", Fields);
}

/// <summary>Block entity from field 8 of the chunk blob (spawners included).</summary>
public sealed class BlockEntityInfo
{
    public string? Type { get; set; }            // "Spawner", "Chest", ...
    public int DataLength { get; set; }

    // Tokens were a list of up to 60 identifier words per block entity — 31M references / 281 MiB on the
    // 6.3-GB save. Only `Type` (the first token) and the `game:` codes are used by the list/search/cards;
    // the full record is parsed from the working copy when a card is opened, so the vocabulary is not pinned.
    private List<string>? _speciesCodes;
    private List<InventoryInfo>? _inventories;

    public IReadOnlyList<string> SpeciesCodes =>
        _speciesCodes ?? (IReadOnlyList<string>)Array.Empty<string>();

    internal void SetSpeciesCodes(List<string>? codes) => _speciesCodes = codes is { Count: > 0 } ? codes : null;

    public int ChunkX, ChunkY, ChunkZ;

    /// <summary>The record key in the `chunk` table and the ordinal of field 8 in its blob. The pair addresses
    /// the block entity for an edit (EditSession) — just like <see cref="EntityInfo.Position" /> for entities:
    /// without it the "Entities" list could not edit a chest/spawner it found.</summary>
    public long Position { get; set; } = -1;
    public int Occurrence { get; set; } = -1;

    public string CodeSummary => string.Join(", ", SpeciesCodes);

    /// <summary>A user note on the block entity (an editable field in the UI).</summary>
    public string? Note { get; set; }

    /// <summary>The container inventories (`inventory`) found in the ECX tree.</summary>
    public IReadOnlyList<InventoryInfo> Inventories =>
        _inventories ?? (IReadOnlyList<InventoryInfo>)Array.Empty<InventoryInfo>();

    internal void SetInventories(List<InventoryInfo>? inventories) =>
        _inventories = inventories is { Count: > 0 } ? inventories : null;
}
