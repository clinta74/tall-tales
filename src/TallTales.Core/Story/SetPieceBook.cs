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
    : SetPieceDef(Id, On);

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
                        e.TryGetProperty("seed", out var sd) && sd.TryGetInt32(out var seed) ? seed : 1),
                    "flight" => new FlightDef(id, on,
                        e.TryGetProperty("length", out var fl) && fl.TryGetSingle(out var flen) && flen > 0 ? flen : Fail<float>("needs a \"length\" above 0"),
                        e.TryGetProperty("dawn", out var dw) && dw.TryGetSingle(out var dawn) && dawn > 0 ? dawn : Fail<float>("needs a \"dawn\" above 0"),
                        Text("won"), Text("lost"), Spot("to"),
                        e.TryGetProperty("seed", out var fs) && fs.TryGetInt32(out var fseed) ? fseed : 1),
                    "travel" => new TravelDef(id, on, Spot("to")),
                    var other => Fail<SetPieceDef>($"has an unknown kind '{other}'"),
                };
            }
        }
    }
}
