using System.Text.Json;

namespace TallTales.Core.Techs;

public enum TechEffect
{
    /// <summary>Hits enemies in the area.</summary>
    Damage,
    /// <summary>Restores HP to party members in the area, the user included.</summary>
    Heal,
}

public enum TechArea
{
    /// <summary>A circle of <see cref="TechDef.Reach"/> around the user.</summary>
    Around,
    /// <summary>A box <see cref="TechDef.Reach"/> long and <see cref="TechDef.Width"/> wide in front of the user.</summary>
    Front,
    /// <summary>A band <see cref="TechDef.Width"/> wide along the line between the two users of a combo tech.</summary>
    Between,
}

/// <summary>A special move that costs energy and has a cooldown. Two users makes it a combo tech.</summary>
/// <param name="Text">A line for the menu saying what it does.</param>
/// <param name="Users">Who can use it: one character, or the two who perform a combo together.</param>
/// <param name="Power">Damage power, or HP restored for a heal.</param>
/// <param name="Lunge">Speed the user is carried forward at while it's active (0 for none).</param>
/// <param name="PartnerRange">For a combo: how close the partner has to be.</param>
public sealed record TechDef(
    string Id, string Name, string Text, IReadOnlyList<string> Users, int Cost, float Cooldown,
    TechEffect Effect, TechArea Area, int Power, float Knockback, float Reach, float Width,
    float WindUp, float Active, float Recover, float Lunge = 0, float PartnerRange = 0)
{
    public bool IsCombo => Users.Count > 1;

    /// <summary>Seconds the armour of anything it hits stays cracked (see <see cref="Combat.Damage.Cracked"/>); 0 for none.</summary>
    public float Breaks { get; init; }

    /// <summary>Hauls whatever it hits in to the user instead of knocking it away (Sue's lasso).</summary>
    public bool Pulls { get; init; }

    /// <summary>Seconds whatever it hits is held off its feet, if longer than a hit usually stuns; 0 for the usual.</summary>
    public float Stuns { get; init; }

    /// <summary>Seconds whatever it hits can't see the party (fog in its eyes); 0 for none.</summary>
    public float Blinds { get; init; }

    /// <summary>
    /// Other techs this one is told as: each use is one of them, never the same one twice running
    /// (Gran's tales, which she never tells the same way twice). Empty for an ordinary tech, whose
    /// own effect is what happens.
    /// </summary>
    public IReadOnlyList<string> Versions { get; init; } = [];

    public float Duration => WindUp + Active + Recover;

    /// <summary>Whether it's one the character uses, alone or as part of a combo.</summary>
    public bool UsedBy(string characterId) => Users.Contains(characterId);
}

/// <summary>Every tech, loaded from <c>game/data/techs.json</c>: an object of id → tech.</summary>
public sealed class TechBook
{
    readonly Dictionary<string, TechDef> techs = new();

    public TechDef this[string id] =>
        techs.TryGetValue(id, out var t) ? t : throw new KeyNotFoundException($"No tech called '{id}'.");

    public bool Contains(string id) => techs.ContainsKey(id);

    public IEnumerable<TechDef> All => techs.Values;

    /// <summary>The combo techs a character takes part in.</summary>
    public IEnumerable<TechDef> CombosFor(string characterId) => techs.Values.Where(t => t.IsCombo && t.UsedBy(characterId));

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
                throw new FormatException($"{source}: techs file must be an object of id → tech.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                if (techs.ContainsKey(entry.Name)) throw new FormatException($"{source}: tech '{entry.Name}' is already defined.");
                techs[entry.Name] = Read(entry.Name, entry.Value, source);
            }
        }
    }

    static TechDef Read(string id, JsonElement e, string source)
    {
        T Fail<T>(string what) => throw new FormatException($"{source}: tech '{id}' {what}.");
        if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");

        string Text(string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : Fail<string>($"needs a \"{name}\"");

        float Number(string name, float? fallback = null)
        {
            if (!e.TryGetProperty(name, out var v)) return fallback ?? Fail<float>($"needs a \"{name}\"");
            return v.ValueKind == JsonValueKind.Number && v.GetSingle() is var n && n >= 0 ? n : Fail<float>($"needs a \"{name}\" of 0 or more");
        }

        var users = e.TryGetProperty("users", out var u) && u.ValueKind == JsonValueKind.Array
            ? u.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
            : [];
        if (users.Count is < 1 or > 2 || users.Any(string.IsNullOrEmpty) || users.Distinct().Count() != users.Count)
            Fail<bool>("needs \"users\": one character, or two different ones for a combo");

        var versions = e.TryGetProperty("versions", out var vs) && vs.ValueKind == JsonValueKind.Array
            ? vs.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
            : [];
        if (versions.Any(string.IsNullOrEmpty) || versions.Distinct().Count() != versions.Count) Fail<bool>("needs \"versions\" to be different tech ids");
        if (versions.Count == 1) Fail<bool>("needs two or more \"versions\", or none");
        // Its own numbers still count: they're how a companion judges when to use it.
        if (versions.Count > 0 && users.Count != 1) Fail<bool>("can't be a combo and have \"versions\"");

        var effect = Text("effect") switch
        {
            "damage" => TechEffect.Damage,
            "heal" => TechEffect.Heal,
            var other => Fail<TechEffect>($"has an unknown effect '{other}'"),
        };
        var area = Text("area") switch
        {
            "around" => TechArea.Around,
            "front" => TechArea.Front,
            "between" => TechArea.Between,
            var other => Fail<TechArea>($"has an unknown area '{other}'"),
        };

        var tech = new TechDef(id, Text("name"), Text("text"), users, (int)Number("cost"), Number("cooldown"),
            effect, area, (int)Number("power"), Number("knockback", 0), Number("reach", 0), Number("width", 0),
            Number("windUp"), Number("active"), Number("recover"), Number("lunge", 0), Number("partnerRange", 0))
        {
            Breaks = Number("breaks", 0),
            Pulls = e.TryGetProperty("pulls", out var pulls) && pulls.ValueKind == JsonValueKind.True,
            Stuns = Number("stuns", 0),
            Blinds = Number("blinds", 0),
            Versions = versions,
        };
        if (tech.Pulls && tech.Effect != TechEffect.Damage) Fail<bool>("can only pull if it does damage");

        if (tech.IsCombo != (area == TechArea.Between)) Fail<bool>("must use the \"between\" area if and only if it's a combo");
        if (tech.IsCombo && tech.PartnerRange <= 0) Fail<bool>("is a combo and needs a \"partnerRange\"");
        if (area != TechArea.Between && tech.Reach <= 0) Fail<bool>("needs a \"reach\"");
        if (area != TechArea.Around && tech.Width <= 0) Fail<bool>("needs a \"width\"");
        if (tech.Active <= 0) Fail<bool>("needs an \"active\" time above 0");
        return tech;
    }
}
