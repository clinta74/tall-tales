using System.Text.Json;
using TallTales.Core.Quests;

namespace TallTales.Core.Maps;

/// <summary>
/// A decoration put on a map by hand: a picture from the decorations sheet (see
/// <c>tools/BlenderArt/tallart/decor.py</c>) at a spot in tiles, which can be anywhere, not only a
/// tile's middle. Decorations never block anyone. <paramref name="Flag"/> and <paramref name="Until"/>
/// show it only while the story's at that point (popcorn till the buffalo are in), as for lighting.
/// </summary>
public sealed record MapDecor(string Look, float X, float Y, string? Flag = null, string? Until = null)
{
    public bool Shows(WorldFlags flags) => (Flag is null || flags.Has(Flag)) && (Until is null || !flags.Has(Until));
}

/// <summary>
/// Decorations sprinkled over a map by rule: on open ground of these <paramref name="On"/> kinds,
/// about <paramref name="Density"/> of the cells get one of <paramref name="Looks"/>, at a spot of
/// their own within the cell. <paramref name="Near"/>, if given, keeps them to cells beside one of
/// those kinds, ground or standing (reeds along the water, ferns under the trees). Where they land is fixed by the map and the cell, so a map
/// looks the same every visit.
/// </summary>
public sealed record ScatterRule(IReadOnlyList<TileKind> On, IReadOnlyList<string> Looks, float Density,
    IReadOnlyList<TileKind>? Near = null, string? Flag = null, string? Until = null)
{
    public bool Shows(WorldFlags flags) => (Flag is null || flags.Has(Flag)) && (Until is null || !flags.Has(Until));
}

/// <summary>A decoration where it stands on the map, in tiles.</summary>
public readonly record struct DecorSpot(string Look, float X, float Y);

/// <summary>
/// The sprinkles every map gets unless it says otherwise (<c>game/data/decor.json</c>), and the
/// placing of a map's decorations: its own, its sprinkles, and the defaults.
/// </summary>
public sealed class DecorBook
{
    readonly List<ScatterRule> defaults = [];

    public IReadOnlyList<ScatterRule> Defaults => defaults;

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        var file = JsonSerializer.Deserialize<DecorFile>(json, MapLayout.ReadOptions)
                   ?? throw new FormatException($"{source}: isn't a decorations file.");
        foreach (var (rule, i) in (file.Defaults ?? []).Select((r, i) => (r, i)))
            defaults.Add(MapLayout.ScatterOf(rule, $"{source} defaults[{i}]"));
    }

    /// <summary>Every decoration showing on a map just now, with these flags.</summary>
    public IReadOnlyList<DecorSpot> Place(MapLayout map, WorldFlags flags)
    {
        var spots = map.Decor.Where(d => d.Shows(flags)).Select(d => new DecorSpot(d.Look, d.X, d.Y)).ToList();
        var rules = map.Scatter.Concat(map.PlainGround ? [] : defaults).Where(r => r.Shows(flags)).ToList();
        // Cells where something already stands: nothing's sprinkled on top of it.
        var busy = map.Entities.Select(e => e.At).Concat(map.Spawns.Values).ToHashSet();
        for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var at = new GridPoint(x, y);
                var cell = map.CellAt(at);
                if (cell.Object is not null || busy.Contains(at) || map.Exits.Any(e => e.Contains(at))) continue;
                for (var r = 0; r < rules.Count; r++)
                {
                    var rule = rules[r];
                    if (!rule.On.Contains(cell.Ground)) continue;
                    if (rule.Near is { Count: > 0 } near && map.NeighbourMask(at, c => near.Contains(c.Ground) || c.Object is { } o && near.Contains(o), offMap: false) == 0) continue;
                    if (Hash(map.Id, x, y, r, 0) >= rule.Density) continue;
                    var look = rule.Looks[(int)(Hash(map.Id, x, y, r, 1) * rule.Looks.Count) % rule.Looks.Count];
                    spots.Add(new DecorSpot(look, x + 0.15f + 0.7f * Hash(map.Id, x, y, r, 2), y + 0.2f + 0.6f * Hash(map.Id, x, y, r, 3)));
                    break;
                }
            }
        return spots;
    }

    /// <summary>A number in [0, 1) fixed by the map, the cell, the rule and what it's for.</summary>
    static float Hash(string map, int x, int y, int rule, int salt)
    {
        unchecked
        {
            var h = 2166136261u;
            foreach (var c in map) h = (h ^ c) * 16777619u;
            foreach (var n in new[] { x, y, rule, salt })
            {
                h = (h ^ (uint)n) * 16777619u;
                h ^= h >> 13;
                h *= 0x5bd1e995u;
                h ^= h >> 15;
            }
            return (h & 0xFFFFFF) / (float)0x1000000;
        }
    }

    internal sealed record DecorFile(List<MapLayout.ScatterFile>? Defaults);
}
