using System.Text.Json;

namespace TallTales.Core.Legends;

/// <summary>A legend the party can call on once their quest is done.</summary>
/// <param name="Feat">The name of their Great Feat.</param>
/// <param name="FeatText">A line for the menu saying what it does.</param>
/// <param name="Quest">The quest that earns their favour.</param>
/// <param name="Attack">Their attack stat for the feat's damage.</param>
/// <param name="Power">Power of the feat's first blow, against every enemy on screen.</param>
/// <param name="FollowUp">Power of a second blow (Babe's charge, say); 0 for none.</param>
/// <param name="Look">The character sheet drawn for them in the feat.</param>
/// <param name="FollowUpLook">The sheet drawn for the second blow (Babe), if it has its own.</param>
/// <param name="Style">How the feat plays out on screen: "timber" (trees fall), "quake" (the ground
/// heaves), "orchard" (an orchard springs up round the party) or "flood" (a wave and a keelboat sweep the field).</param>
/// <param name="Heal">HP every party member on the field gets back; 0 for none.</param>
/// <param name="Shield">Seconds the party can't be hurt afterwards; 0 for none.</param>
/// <param name="Blind">Seconds every enemy it hits can't see the party (Febold's fog); 0 for none.</param>
public sealed record LegendDef(string Id, string Name, string Feat, string FeatText, string Quest, int Attack, int Power, int FollowUp, string Look,
    string? FollowUpLook = null, string Style = "timber", int Heal = 0, float Shield = 0, float Blind = 0)
{
    /// <summary>
    /// "weather" brings lightning then fog over the field; "cyclone" drags a twister across it; "pour"
    /// tips molten steel over it; "wave" brings a tidal wave in off the sea; "tale" is Wren's Tall Tale,
    /// made from how the party's deeds were told (see <see cref="Story.TallTale"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> Styles = ["timber", "quake", "orchard", "flood", "weather", "cyclone", "pour", "wave", "tale"];
}

/// <summary>Every legend, loaded from <c>game/data/legends.json</c>.</summary>
public sealed class LegendBook
{
    readonly Dictionary<string, LegendDef> legends = new();

    public LegendDef this[string id] =>
        legends.TryGetValue(id, out var l) ? l : throw new KeyNotFoundException($"No legend called '{id}'.");

    public bool Contains(string id) => legends.ContainsKey(id);

    public IEnumerable<LegendDef> All => legends.Values;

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
                throw new FormatException($"{source}: legends file must be an object of id → legend.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                if (legends.ContainsKey(id)) throw new FormatException($"{source}: legend '{id}' is already defined.");
                var e = entry.Value;
                T Fail<T>(string what) => throw new FormatException($"{source}: legend '{id}' {what}.");
                string Text(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : Fail<string>($"needs a \"{name}\"");
                int Number(string name, int? fallback = null)
                {
                    if (!e.TryGetProperty(name, out var v)) return fallback ?? Fail<int>($"needs a \"{name}\"");
                    return v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && n >= 0 ? n : Fail<int>($"needs a whole \"{name}\" of 0 or more");
                }
                if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");
                legends[id] = new LegendDef(id, Text("name"), Text("feat"), Text("featText"), Text("quest"),
                    Number("attack"), Number("power"), Number("followUp", 0), Text("look"),
                    e.TryGetProperty("followUpLook", out var f) && f.ValueKind == JsonValueKind.String ? f.GetString() : null,
                    e.TryGetProperty("style", out var st) && st.GetString() is { } style
                        ? LegendDef.Styles.Contains(style) ? style : Fail<string>($"has an unknown style '{style}'")
                        : "timber",
                    Number("heal", 0),
                    e.TryGetProperty("shield", out var sh) && sh.TryGetSingle(out var shield) && shield >= 0 ? shield : 0,
                    e.TryGetProperty("blind", out var bl) && bl.TryGetSingle(out var blind) && blind >= 0 ? blind : 0);
            }
        }
    }
}

/// <summary>
/// The legend gauge: one gauge for the whole party, filled by fighting. Full, it pays for one
/// Great Feat from any legend whose favour the party has earned.
/// </summary>
public sealed class LegendGauge
{
    public const int Max = 100;

    /// <summary>Gained each time a party member's hit lands.</summary>
    public const int PerHitDealt = 3;

    /// <summary>Gained each time a party member is hit.</summary>
    public const int PerHitTaken = 2;

    int value;

    public int Value
    {
        get => value;
        set => this.value = Math.Clamp(value, 0, Max);
    }

    public bool IsFull => value >= Max;

    public float Fraction => (float)value / Max;

    /// <summary>Empties the gauge for a feat.</summary>
    /// <returns>Whether it was full.</returns>
    public bool Spend()
    {
        if (!IsFull) return false;
        value = 0;
        return true;
    }
}
