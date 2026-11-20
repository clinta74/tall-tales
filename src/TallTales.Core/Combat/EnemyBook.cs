using System.Text.Json;

namespace TallTales.Core.Combat;

/// <summary>
/// Something an enemy throws from a distance: a branch (the agropelter), a net (Grady's men).
/// </summary>
/// <param name="Kind">What it looks like in flight: "branch" or "net".</param>
/// <param name="Range">How far off it'll throw from.</param>
/// <param name="Speed">How fast it flies, pixels a second.</param>
/// <param name="Power">Damage when it hits.</param>
/// <param name="Holds">Seconds it holds whoever it hits still (a net); 0 for none.</param>
/// <param name="Cooldown">Seconds before it throws again.</param>
public sealed record ThrowDef(string Kind, float Range, float Speed, int Power, float Holds, float Cooldown)
{
    public static readonly IReadOnlyList<string> Kinds = ["branch", "net"];
}

/// <summary>A kind of enemy: its stats and how it behaves.</summary>
/// <param name="Look">Character sheet, same format as the party's.</param>
/// <param name="Power">Base damage of its attack.</param>
/// <param name="Speed">Wandering speed, pixels per second.</param>
/// <param name="ChaseSpeed">Speed when after someone.</param>
/// <param name="Sight">How close someone has to come before it notices them.</param>
/// <param name="AttackRange">How close it gets before winding up its attack.</param>
/// <param name="AttackSpeed">Speed of its attack lunge.</param>
/// <param name="WindUp">Seconds of warning before the attack.</param>
/// <param name="AttackTime">Seconds the attack lunge lasts and can hit.</param>
/// <param name="Recover">Seconds it stands open after attacking.</param>
/// <param name="SweepRange">Anyone this close gets a sweep all round instead of a lunge; 0 for no sweep.</param>
/// <param name="SweepPower">Power of the sweep.</param>
/// <param name="Scale">Drawn (and sized) this many times bigger.</param>
/// <param name="Boss">Shows a health bar on screen while it's fighting.</param>
/// <param name="Xp">XP for each party member standing when it's beaten.</param>
/// <param name="Money">Money it drops.</param>
/// <param name="Drop">An item it sometimes drops.</param>
/// <param name="DropChance">How often, from 0 to 1.</param>
public sealed record EnemyDef(
    string Id, string Name, string Look, int MaxHp, int Attack, int Defense, int Power,
    float Speed, float ChaseSpeed, float Sight, float AttackRange, float AttackSpeed,
    float WindUp = 0.5f, float AttackTime = 0.3f, float Recover = 0.8f,
    float SweepRange = 0, int SweepPower = 0, float Scale = 1, bool Boss = false,
    int Xp = 0, int Money = 0, string? Drop = null, float DropChance = 0)
{
    /// <summary>Someone who gets this far away is let go.</summary>
    public float LoseSight => Sight * 1.75f;

    /// <summary>It gives up a chase this far from where it started.</summary>
    public float Leash => Sight * 2.5f;

    /// <summary>Stalks whoever's being steered from behind, hidden while it's at their back (the Hidebehind; see <see cref="Lurker"/>).</summary>
    public bool Lurks { get; init; }

    /// <summary>Big and heavy (a bear, a hugag): hits hardly knock it back, and a lasso won't haul it.</summary>
    public bool Heavy { get; init; }

    /// <summary>What it throws, if it throws anything (see <see cref="ThrowDef"/>).</summary>
    public ThrowDef? Throw { get; init; }

    /// <summary>How much of a hit's knockback it takes.</summary>
    public float KnockbackTaken => Heavy ? 0.3f : 1;

    readonly int? poise;
    readonly int? level;

    /// <summary>
    /// How much hitting it takes to stagger it (each hit counts its power): until then it shrugs
    /// hits off and gets on with what it was doing, wind-ups included. Unless set, a share of its HP:
    /// a third for most, less for the heavy ones and bosses.
    /// </summary>
    public int Poise
    {
        get => poise ?? Math.Max(8, (int)MathF.Round(MaxHp * (Boss ? 0.12f : Heavy ? 0.22f : 0.3f)));
        init => poise = value;
    }

    /// <summary>Roughly what level party it's a match for; unless set, worked out from its attack.</summary>
    public int Level
    {
        get => level ?? Math.Max(1, (int)MathF.Round((Attack - 10) / 2f) + 1);
        init => level = value;
    }

    /// <summary>Blocks hits from in front while it isn't attacking or reeling: get round it, or catch it after it swings.</summary>
    public bool Guards { get; init; }

    /// <summary>Hunts in a pack: circles round its prey for a moment before it goes in, so a few of them come from all sides.</summary>
    public bool Pack { get; init; }

    /// <summary>Hits straight back when it gets its feet again after being staggered, with a short wind-up.</summary>
    public bool Counters { get; init; }

    /// <summary>Lies in wait: a battle it starts is an ambush (the party's gauges start empty).</summary>
    public bool Ambush { get; init; }
}

/// <summary>Every kind of enemy, loaded from <c>game/data/enemies.json</c>: an object of id → enemy.</summary>
public sealed class EnemyBook
{
    readonly Dictionary<string, EnemyDef> enemies = new();

    public EnemyDef this[string id] =>
        enemies.TryGetValue(id, out var e) ? e : throw new KeyNotFoundException($"No enemy called '{id}'.");

    public bool Contains(string id) => enemies.ContainsKey(id);

    public IEnumerable<EnemyDef> All => enemies.Values;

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
                throw new FormatException($"{source}: enemies file must be an object of id → enemy.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                if (enemies.ContainsKey(id)) throw new FormatException($"{source}: enemy '{id}' is already defined.");
                var e = entry.Value;
                if (e.ValueKind != JsonValueKind.Object) throw new FormatException($"{source}: enemy '{id}' must be an object.");
                var read = new Reader(e, id, source);
                enemies[id] = new EnemyDef(id, read.Text("name"), read.Text("look"),
                    (int)read.Number("hp"), (int)read.Number("attack"), (int)read.Number("defense"), (int)read.Number("power"),
                    read.Number("speed"), read.Number("chaseSpeed"), read.Number("sight"), read.Number("attackRange"), read.Number("attackSpeed"),
                    read.Number("windUp", 0.5f), read.Number("attackTime", 0.3f), read.Number("recover", 0.8f),
                    read.Number("sweepRange", 0), (int)read.Number("sweepPower", 0), read.Number("scale", 1),
                    e.TryGetProperty("boss", out var boss) && boss.ValueKind == JsonValueKind.True,
                    (int)read.Number("xp", 0), (int)read.Number("money", 0),
                    e.TryGetProperty("drop", out var drop) && drop.ValueKind == JsonValueKind.String ? drop.GetString() : null,
                    Math.Min(1, read.Number("dropChance", 0)))
                {
                    Lurks = e.TryGetProperty("lurks", out var lurks) && lurks.ValueKind == JsonValueKind.True,
                    Heavy = e.TryGetProperty("heavy", out var heavy) && heavy.ValueKind == JsonValueKind.True,
                    Throw = e.TryGetProperty("throws", out var throws) ? ReadThrow(throws, id, source) : null,
                    Guards = Flag(e, "guards"),
                    Pack = Flag(e, "pack"),
                    Counters = Flag(e, "counters"),
                    Ambush = Flag(e, "ambush"),
                };
                if (e.TryGetProperty("poise", out _)) enemies[id] = enemies[id] with { Poise = (int)read.Number("poise") };
                if (e.TryGetProperty("level", out _)) enemies[id] = enemies[id] with { Level = (int)read.Number("level") };
            }
        }
    }

    static bool Flag(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;

    static ThrowDef ReadThrow(JsonElement t, string id, string source)
    {
        var read = new Reader(t, id, source);
        var kind = read.Text("kind");
        if (!ThrowDef.Kinds.Contains(kind)) throw new FormatException($"{source}: enemy '{id}' throws '{kind}'; it can throw {string.Join(", ", ThrowDef.Kinds)}.");
        return new ThrowDef(kind, read.Number("range"), read.Number("speed"), (int)read.Number("power"), read.Number("holds", 0), read.Number("cooldown", 2.5f));
    }

    readonly record struct Reader(JsonElement E, string Id, string Source)
    {
        public string Text(string name) =>
            E.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
                ? s
                : throw new FormatException($"{Source}: enemy '{Id}' needs a \"{name}\".");

        public float Number(string name, float? fallback = null)
        {
            if (!E.TryGetProperty(name, out var v))
                return fallback ?? throw new FormatException($"{Source}: enemy '{Id}' needs a \"{name}\".");
            return v.ValueKind == JsonValueKind.Number && v.GetSingle() is var n && n > 0
                ? n
                : throw new FormatException($"{Source}: enemy '{Id}' needs a \"{name}\" above 0.");
        }
    }
}
