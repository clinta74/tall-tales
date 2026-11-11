using System.Text.Json;

namespace TallTales.Core.Party;

/// <summary>A playable character: who they are and what they start with.</summary>
/// <param name="Look">The character sheet they use, the same sheets NPCs use.</param>
/// <param name="Attack">How hard they hit; see <see cref="Combat.Damage"/>.</param>
/// <param name="Defense">How well they take a hit.</param>
/// <param name="Techs">The techs they know, in menu order (combo techs aren't listed here).</param>
public sealed record CharacterDef(string Id, string Name, string Look, int MaxHp, int MaxEnergy, int Attack = 10, int Defense = 5,
    IReadOnlyList<string>? Techs = null)
{
    public bool IsLead => Id == CharacterBook.LeadId;

    public IReadOnlyList<string> Techs { get; init; } = Techs ?? [];
}

/// <summary>
/// Every playable character, loaded from <c>game/data/characters.json</c>: an object of
/// id → <c>{"name", "look", "hp", "energy", "attack", "defense", "techs"}</c> (techs optional). The protagonist is always <see cref="LeadId"/>.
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
                    Positive(c, "attack", id, source), Positive(c, "defense", id, source), Techs(c, id, source));
            }
        }
        if (!characters.ContainsKey(LeadId)) throw new FormatException($"{source}: there's no '{LeadId}' character.");
    }

    static List<string> Techs(JsonElement c, string id, string source)
    {
        if (!c.TryGetProperty("techs", out var v)) return [];
        if (v.ValueKind != JsonValueKind.Array || v.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String))
            throw new FormatException($"{source}: character '{id}' \"techs\" must be a list of tech ids.");
        return v.EnumerateArray().Select(t => t.GetString()!).ToList();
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
