using System.Text.Json;

namespace TallTales.Core.Party;

/// <summary>A playable character: who they are and what they start with.</summary>
/// <param name="Look">The character sheet they use, the same sheets NPCs use.</param>
/// <param name="Attack">How hard they hit; see <see cref="Combat.Damage"/>.</param>
/// <param name="Defense">How well they take a hit.</param>
/// <param name="Techs">The techs they know, in menu order (combo techs aren't listed here).</param>
/// <param name="Growth">What each level after the first adds.</param>
/// <param name="Starts">Gear they join wearing, by item id.</param>
public sealed record CharacterDef(string Id, string Name, string Look, int MaxHp, int MaxEnergy, int Attack = 10, int Defense = 5,
    IReadOnlyList<string>? Techs = null, StatGrowth? Growth = null, IReadOnlyList<string>? Starts = null)
{
    public bool IsLead => Id == CharacterBook.LeadId;

    /// <summary>Leads the party in a flashback, standing in for the lead (young Ada).</summary>
    public bool StandIn { get; init; }

    /// <summary>Whether they can head a party: the lead, or someone standing in for them.</summary>
    public bool CanLead => IsLead || StandIn;

    public IReadOnlyList<string> Techs { get; init; } = Techs ?? [];

    public StatGrowth Growth { get; init; } = Growth ?? StatGrowth.None;

    public IReadOnlyList<string> Starts { get; init; } = Starts ?? [];
}

/// <summary>Stats gained per level.</summary>
public sealed record StatGrowth(int Hp, int Energy, int Attack, int Defense)
{
    public static readonly StatGrowth None = new(0, 0, 0, 0);
}

/// <summary>
/// Every playable character, loaded from <c>game/data/characters.json</c>: an object of
/// id → <c>{"name", "look", "hp", "energy", "attack", "defense", "techs", "growth", "starts"}</c>
/// (the last three optional; growth is per level). The protagonist is always <see cref="LeadId"/>.
/// </summary>
public sealed class CharacterBook
{
    public const string LeadId = "lead";

    readonly Dictionary<string, CharacterDef> characters = new();

    public CharacterDef this[string id] =>
        characters.TryGetValue(id, out var c) ? c : throw new KeyNotFoundException($"No character called '{id}'.");

    public bool Contains(string id) => characters.ContainsKey(id);

    public IEnumerable<CharacterDef> All => characters.Values;

    public CharacterDef Lead => this[LeadId];

    /// <summary>Gives a character a new name everywhere it's looked up (the player naming the lead).</summary>
    public void Rename(string id, string name) => characters[id] = this[id] with { Name = name };

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new FormatException($"{source}: isn't valid JSON: {e.Message}");
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new FormatException($"{source}: characters file must be an object of id → character.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                if (characters.ContainsKey(id)) throw new FormatException($"{source}: character '{id}' is already defined.");
                var c = entry.Value;
                if (c.ValueKind != JsonValueKind.Object) throw new FormatException($"{source}: character '{id}' must be an object.");
                characters[id] = new CharacterDef(id, Text(c, "name", id, source), Text(c, "look", id, source),
                    Positive(c, "hp", id, source), Positive(c, "energy", id, source),
                    Positive(c, "attack", id, source), Positive(c, "defense", id, source), Ids(c, "techs", id, source),
                    Growth(c, id, source), Ids(c, "starts", id, source))
                {
                    StandIn = c.TryGetProperty("standIn", out var si) && si.ValueKind == JsonValueKind.True,
                };
            }
        }
        if (!characters.ContainsKey(LeadId)) throw new FormatException($"{source}: there's no '{LeadId}' character.");
    }

    static List<string> Ids(JsonElement c, string name, string id, string source)
    {
        if (!c.TryGetProperty(name, out var v)) return [];
        if (v.ValueKind != JsonValueKind.Array || v.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String))
            throw new FormatException($"{source}: character '{id}' \"{name}\" must be a list of ids.");
        return v.EnumerateArray().Select(t => t.GetString()!).ToList();
    }

    static StatGrowth Growth(JsonElement c, string id, string source)
    {
        if (!c.TryGetProperty("growth", out var g)) return StatGrowth.None;
        int Part(string name) => !g.TryGetProperty(name, out var v) ? 0
            : v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && n >= 0 ? n
            : throw new FormatException($"{source}: character '{id}' growth \"{name}\" must be a whole number of 0 or more.");
        return g.ValueKind == JsonValueKind.Object
            ? new StatGrowth(Part("hp"), Part("energy"), Part("attack"), Part("defense"))
            : throw new FormatException($"{source}: character '{id}' \"growth\" must be an object.");
    }

    static string Text(JsonElement c, string name, string id, string source) =>
        c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
            ? s
            : throw new FormatException($"{source}: character '{id}' needs a \"{name}\".");

    static int Positive(JsonElement c, string name, string id, string source) =>
        c.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && n > 0
            ? n
            : throw new FormatException($"{source}: character '{id}' needs a whole \"{name}\" above 0.");
}
