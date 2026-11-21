using System.Text.Json;

namespace TallTales.Core.Story;

/// <summary>A place to arrive at: a map and one of its spawn points.</summary>
public readonly record struct MapSpot(string Map, string Spawn);

/// <summary>
/// A set piece the story starts with a flag: a flashback played as other people, or a race.
/// </summary>
/// <param name="On">The flag that starts it.</param>
public abstract record SetPieceDef(string Id, string On);

/// <summary>
/// The party is put away and the story is played as <paramref name="Party"/> (the first leads), on
/// the map at <paramref name="To"/>. Once <paramref name="Ends"/> is set, the real party is back,
/// at <paramref name="Back"/>.
/// </summary>
public sealed record FlashbackDef(string Id, string On, IReadOnlyList<string> Party, MapSpot To, string Ends, MapSpot Back)
    : SetPieceDef(Id, On);

/// <summary>
/// A keelboat race against <paramref name="Rival"/> (the look drawn for their boat) down a river
/// <paramref name="Length"/> long. Winning sets <paramref name="Won"/> and carries the party on to
/// <paramref name="To"/>; losing sets <paramref name="Lost"/>. Either way the start flag is
/// cleared, so it can be raced again.
/// </summary>
public sealed record RaceDef(string Id, string On, string Rival, string RivalName, float Length, string Won, string Lost, MapSpot To, int Seed)
    : SetPieceDef(Id, On)
{
    /// <summary>What the party rides: a keelboat, or (down the Rio Grande) a catfish.</summary>
    public string Mine { get; init; } = "keelboat_blue";
}

/// <summary>
/// The flying canoe (<see cref="CanoeFlight"/>): <paramref name="Length"/> to fly before
/// <paramref name="Dawn"/> seconds are up. Arriving sets <paramref name="Won"/> and lands the party
/// at <paramref name="To"/>; a broken bargain or the sun coming up sets <paramref name="Lost"/>.
/// Either way the start flag is cleared, so it can be flown again.
/// </summary>
public sealed record FlightDef(string Id, string On, float Length, float Dawn, string Won, string Lost, MapSpot To, int Seed)
    : SetPieceDef(Id, On);

/// <summary>The story carries the party somewhere else: a fade, and they're at <paramref name="To"/>.</summary>
public sealed record TravelDef(string Id, string On, MapSpot To) : SetPieceDef(Id, On);

/// <summary>
/// Greasing Paul's griddle (<see cref="GriddleRun"/>): breakfast saved sets <paramref name="Won"/>,
/// too much stuck sets <paramref name="Lost"/>. Either way the start flag is cleared, so it can be
/// tried again.
/// </summary>
public sealed record GriddleDef(string Id, string On, string Won, string Lost) : SetPieceDef(Id, On);

/// <summary>
/// Shaking for John Henry (<see cref="SteelDrive"/>): practice, or the race against the steam drill
/// when <paramref name="Race"/>. Done sets <paramref name="Won"/>; a lost race sets
/// <paramref name="Lost"/> (practice can't be lost). Either way the start flag is cleared.
/// </summary>
public sealed record SteelDef(string Id, string On, bool Race, string Won, string? Lost) : SetPieceDef(Id, On)
{
    /// <summary>
    /// How it's dressed: "steel" (John Henry's hammer), "bags" (passing sandbags along Annie's line
    /// against the river), "lift" (the strength contest) or "tug" (hauling Stormalong's anchor
    /// against the kraken). The game underneath is the same.
    /// </summary>
    public string Skin { get; init; } = "steel";

    public static readonly IReadOnlyList<string> Skins = ["steel", "bags", "lift", "tug"];
}

/// <summary>
/// Sets <paramref name="Sets"/> once every one of <paramref name="Of"/> is set (three seeds planted,
/// three buckets of soap on the hull), so a quest or a scene can wait for all of them.
/// </summary>
public sealed record AllOfDef(string Id, IReadOnlyList<string> Of, string Sets) : SetPieceDef(Id, $"all:{Id}");

/// <summary>What a step of a scene does.</summary>
public enum ShowStepKind
{
    /// <summary>Someone on the map walks to <see cref="ShowStep.At"/>.</summary>
    Walk,
    /// <summary>Someone turns to face <see cref="ShowStep.At"/>.</summary>
    Face,
    /// <summary>Someone swings (an axe, a hammer).</summary>
    Act,
    /// <summary>A conversation (<see cref="ShowStep.Name"/>), waited out.</summary>
    Say,
    /// <summary>A world flag (<see cref="ShowStep.Name"/>) is set: a map patch can change the ground then.</summary>
    Set,
    Wait,
    /// <summary>The screen shakes for <see cref="ShowStep.Seconds"/>.</summary>
    Shake,
    /// <summary>A sound effect (<see cref="ShowStep.Name"/>).</summary>
    Sound,
    /// <summary>A great sweep across the ground round <see cref="ShowStep.At"/>, <see cref="ShowStep.Radius"/> pixels across.</summary>
    Sweep,
    /// <summary>The camera goes to <see cref="ShowStep.At"/>, or back to the party if that's null.</summary>
    Look,
}

/// <param name="Actor">For walking, facing and acting: an entity's id on the map, or "lead" for whoever leads the party.</param>
public sealed record ShowStep(ShowStepKind Kind, string? Actor = null, Maps.GridPoint? At = null, float Seconds = 0, string? Name = null, float Radius = 0);

/// <summary>
/// A scene played out on the map, the party held still to watch: a legend doing what made them a
/// legend, step by step (<see cref="ShowStep"/>). <paramref name="Done"/> is set at the end, if given.
/// </summary>
public sealed record ShowDef(string Id, string On, IReadOnlyList<ShowStep> Steps, string? Done) : SetPieceDef(Id, On);

/// <summary>The set pieces, loaded from <c>game/data/setpieces.json</c>: an object of id → set piece.</summary>
public sealed class SetPieceBook
{
    readonly Dictionary<string, SetPieceDef> pieces = new();

    public IEnumerable<SetPieceDef> All => pieces.Values;

    public SetPieceDef this[string id] => pieces[id];

    /// <summary>The set piece a flag starts, if it starts one.</summary>
    public SetPieceDef? StartedBy(string flag) => pieces.Values.FirstOrDefault(p => p.On == flag);

    /// <summary>The flashback a flag ends, if it ends one.</summary>
    public FlashbackDef? EndedBy(string flag) => pieces.Values.OfType<FlashbackDef>().FirstOrDefault(p => p.Ends == flag);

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
            if (doc.RootElement.ValueKind != JsonValueKind.Object) throw new FormatException($"{source}: needs an object of id → set piece.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                var id = entry.Name;
                var e = entry.Value;
                T Fail<T>(string what) => throw new FormatException($"{source}: set piece '{id}' {what}.");
                string Text(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : Fail<string>($"needs a \"{name}\"");
                MapSpot Spot(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2
                    && v[0].GetString() is { Length: > 0 } map && v[1].GetString() is { Length: > 0 } spawn
                        ? new MapSpot(map, spawn) : Fail<MapSpot>($"needs \"{name}\" as [map, spawn]");
                if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");
                if (pieces.ContainsKey(id)) Fail<bool>("is already defined");
                if (e.ValueKind == JsonValueKind.Object && e.TryGetProperty("kind", out var k) && k.GetString() == "all")
                {
                    pieces[id] = new AllOfDef(id,
                        e.TryGetProperty("of", out var of) && of.ValueKind == JsonValueKind.Array && of.GetArrayLength() > 1
                            ? of.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : Fail<List<string>>("needs \"of\": two or more flags"),
                        Text("sets"));
                    continue;
                }
                var on = Text("on");
                if (pieces.Values.Any(p => p.On == on)) Fail<bool>($"starts on '{on}', which already starts another");
                pieces[id] = Text("kind") switch
                {
                    "flashback" => new FlashbackDef(id, on,
                        e.TryGetProperty("party", out var p) && p.ValueKind == JsonValueKind.Array && p.GetArrayLength() is > 0 and <= 3
                            ? p.EnumerateArray().Select(x => x.GetString() ?? "").ToList() : Fail<List<string>>("needs a \"party\" of one to three characters"),
                        Spot("to"), Text("ends"), Spot("back")),
                    "race" => new RaceDef(id, on, Text("rival"), Text("rivalName"),
                        e.TryGetProperty("length", out var l) && l.TryGetSingle(out var length) && length > 0 ? length : Fail<float>("needs a \"length\" above 0"),
                        Text("won"), Text("lost"), Spot("to"),
                        e.TryGetProperty("seed", out var sd) && sd.TryGetInt32(out var seed) ? seed : 1)
                    {
                        Mine = e.TryGetProperty("mine", out var mn) && mn.GetString() is { Length: > 0 } mine ? mine : "keelboat_blue",
                    },
                    "flight" => new FlightDef(id, on,
                        e.TryGetProperty("length", out var fl) && fl.TryGetSingle(out var flen) && flen > 0 ? flen : Fail<float>("needs a \"length\" above 0"),
                        e.TryGetProperty("dawn", out var dw) && dw.TryGetSingle(out var dawn) && dawn > 0 ? dawn : Fail<float>("needs a \"dawn\" above 0"),
                        Text("won"), Text("lost"), Spot("to"),
                        e.TryGetProperty("seed", out var fs) && fs.TryGetInt32(out var fseed) ? fseed : 1),
                    "travel" => new TravelDef(id, on, Spot("to")),
                    "griddle" => new GriddleDef(id, on, Text("won"), Text("lost")),
                    "steel" => (e.TryGetProperty("race", out var r) && r.ValueKind == JsonValueKind.True
                        ? new SteelDef(id, on, true, Text("won"), Text("lost"))
                        : new SteelDef(id, on, false, Text("won"), null)) with
                        {
                            Skin = e.TryGetProperty("skin", out var sk) && sk.GetString() is { } skin
                                ? SteelDef.Skins.Contains(skin) ? skin : Fail<string>($"has a skin '{skin}'; it can be {string.Join(", ", SteelDef.Skins)}")
                                : "steel",
                        },
                    "show" => new ShowDef(id, on,
                        e.TryGetProperty("steps", out var steps) && steps.ValueKind == JsonValueKind.Array && steps.GetArrayLength() > 0
                            ? steps.EnumerateArray().Select((s, i) => Step(s, i, Fail<ShowStep>)).ToList() : Fail<List<ShowStep>>("needs some \"steps\""),
                        e.TryGetProperty("done", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null),
                    var other => Fail<SetPieceDef>($"has an unknown kind '{other}'"),
                };
            }
        }
    }

    /// <summary>One step of a scene: an object with one of walk, face, act, say, set, wait, shake, sound, sweep or look.</summary>
    static ShowStep Step(JsonElement s, int i, Func<string, ShowStep> fail)
    {
        if (s.ValueKind != JsonValueKind.Object) return fail($"step {i} must be an object");
        string? Text(string name) => s.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        float? Number(string name) => s.TryGetProperty(name, out var v) && v.TryGetSingle(out var f) ? f : null;
        Maps.GridPoint? Point(string name) =>
            s.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2
            && v[0].TryGetInt32(out var x) && v[1].TryGetInt32(out var y) ? new Maps.GridPoint(x, y) : null;
        ShowStep Needs(string what) => fail($"step {i} needs {what}");

        if (Text("walk") is { } walker) return Point("to") is { } to ? new ShowStep(ShowStepKind.Walk, walker, to) : Needs("a \"to\" of [x, y]");
        if (Text("face") is { } facer) return Point("to") is { } at ? new ShowStep(ShowStepKind.Face, facer, at) : Needs("a \"to\" of [x, y]");
        if (Text("act") is { } actor) return new ShowStep(ShowStepKind.Act, actor);
        if (Text("say") is { } say) return new ShowStep(ShowStepKind.Say, Name: say);
        if (Text("set") is { } flag) return new ShowStep(ShowStepKind.Set, Name: flag);
        if (Text("sound") is { } sound) return new ShowStep(ShowStepKind.Sound, Name: sound);
        if (Number("wait") is { } wait) return new ShowStep(ShowStepKind.Wait, Seconds: wait);
        if (Number("shake") is { } shake) return new ShowStep(ShowStepKind.Shake, Seconds: shake);
        if (Point("sweep") is { } sweep) return new ShowStep(ShowStepKind.Sweep, At: sweep, Radius: Number("radius") ?? 64);
        if (Point("look") is { } look) return new ShowStep(ShowStepKind.Look, At: look);
        if (Text("look") == "party") return new ShowStep(ShowStepKind.Look);
        return Needs("one of walk, face, act, say, set, wait, shake, sound, sweep or look");
    }
}
