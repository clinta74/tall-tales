using System.Text.Json;
using TallTales.Core.Quests;

namespace TallTales.Core.World;

/// <summary>A region of the mythical country, as a stop on the world map.</summary>
/// <param name="Text">A line about it for the map.</param>
/// <param name="Longitude">Where its marker sits on the map, in degrees (west is negative).</param>
/// <param name="Latitude">In degrees north.</param>
/// <param name="EntryMap">The map travel to the region arrives on.</param>
/// <param name="EntrySpawn">The spawn point it arrives at.</param>
/// <param name="Maps">Every map in the region, for marking where the party is.</param>
/// <param name="OpensWith">A flag the road there needs; null for always open.</param>
/// <param name="Coming">Not built yet: shown on the map, but the road stays closed.</param>
public sealed record RegionDef(
    string Id, string Name, string Text, double Longitude, double Latitude, string? EntryMap, string? EntrySpawn,
    IReadOnlyList<string> Maps, string? OpensWith, bool Coming);

/// <summary>
/// The world map, loaded from <c>game/data/world.json</c>: regions (where they sit, how to get in,
/// what opens the road) and the roads drawn between them.
/// </summary>
public sealed class WorldAtlas
{
    /// <summary>A map exit leading here opens the world map instead of another field map.</summary>
    public const string ExitId = "world";

    readonly Dictionary<string, RegionDef> regions = new();
    readonly List<(string From, string To)> roads = new();

    public RegionDef this[string id] =>
        regions.TryGetValue(id, out var r) ? r : throw new KeyNotFoundException($"No region called '{id}'.");

    public bool Contains(string id) => regions.ContainsKey(id);

    public IEnumerable<RegionDef> Regions => regions.Values;

    public IReadOnlyList<(string From, string To)> Roads => roads;

    /// <summary>Whether the party can travel to a region now.</summary>
    public static bool IsOpen(RegionDef region, WorldFlags flags) =>
        !region.Coming && region.EntryMap is not null && (region.OpensWith is null || flags.Has(region.OpensWith));

    /// <summary>The region a field map belongs to, if any.</summary>
    public RegionDef? RegionOf(string mapId) => regions.Values.FirstOrDefault(r => r.Maps.Contains(mapId));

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
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("regions", out var list) || list.ValueKind != JsonValueKind.Object)
                throw new FormatException($"{source}: needs an object of \"regions\".");
            foreach (var entry in list.EnumerateObject())
            {
                if (regions.ContainsKey(entry.Name)) throw new FormatException($"{source}: region '{entry.Name}' is already defined.");
                regions[entry.Name] = Read(entry.Name, entry.Value, source);
            }
            if (root.TryGetProperty("roads", out var roadList))
            {
                foreach (var road in roadList.EnumerateArray())
                {
                    if (road.ValueKind != JsonValueKind.Array || road.GetArrayLength() != 2 || road.EnumerateArray().Any(r => r.ValueKind != JsonValueKind.String))
                        throw new FormatException($"{source}: each road is a pair of region ids.");
                    var ends = road.EnumerateArray().Select(r => r.GetString()!).ToArray();
                    roads.Add((ends[0], ends[1]));
                }
            }
        }
    }

    static RegionDef Read(string id, JsonElement e, string source)
    {
        T Fail<T>(string what) => throw new FormatException($"{source}: region '{id}' {what}.");
        if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");
        string Text(string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s ? s : Fail<string>($"needs a \"{name}\"");
        string? Optional(string name) =>
            e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        const string at = "needs an \"at\" of [longitude, latitude] in degrees, west negative, inside North America";
        if (!e.TryGetProperty("at", out var place) || place.ValueKind != JsonValueKind.Array || place.GetArrayLength() != 2)
            Fail<bool>(at);
        var xy = place.EnumerateArray().Select(v => v.GetDouble()).ToArray();
        if (xy[0] is < -180 or > -40 || xy[1] is < 0 or > 85) Fail<bool>(at);

        var coming = e.TryGetProperty("coming", out var c) && c.ValueKind == JsonValueKind.True;
        var entry = e.TryGetProperty("entry", out var en) && en.ValueKind == JsonValueKind.Array && en.GetArrayLength() == 2
            ? en.EnumerateArray().Select(v => v.GetString()).ToArray()
            : null;
        if (!coming && entry is null) Fail<bool>("needs an \"entry\" of [map, spawn] (or \"coming\": true)");
        var maps = e.TryGetProperty("maps", out var m) && m.ValueKind == JsonValueKind.Array
            ? m.EnumerateArray().Select(v => v.GetString() ?? "").ToList()
            : [];
        return new RegionDef(id, Text("name"), Text("text"), xy[0], xy[1], entry?[0], entry?[1], maps, Optional("opensWith"), coming);
    }
}
