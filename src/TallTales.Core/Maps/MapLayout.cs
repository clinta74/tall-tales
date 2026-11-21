using System.Text.Json;
using System.Text.Json.Serialization;

namespace TallTales.Core.Maps;

public readonly record struct GridPoint(int X, int Y);

/// <summary>
/// What an entity is. A <see cref="Thing"/> is any other prop you can look at (a poster, a cage,
/// a notebook on a table), drawn from the props sheet by its "look".
/// </summary>
public enum EntityKind { Npc, Sign, Chest, Camp, Obstacle, Thing }

/// <summary>A conversation that plays once, by itself, when the party arrives on the map.</summary>
/// <param name="Flag">Set once it has played; it won't play again after that.</param>
/// <param name="After">A flag it waits for, if any.</param>
public sealed record MapScene(string Dialogue, string Flag, string? After = null);

/// <summary>Where an enemy stands when the party arrives on the map.</summary>
/// <param name="Flag">Set when it's beaten; it doesn't come back after that. Null for enemies that come back every visit.</param>
/// <param name="Dialogue">What's said once it's beaten (a boss dropping something, say).</param>
public sealed record EnemySpawn(string Kind, GridPoint At, string? Flag = null, string? Dialogue = null)
{
    /// <summary>
    /// For a spot that varies: the kinds that can turn up there and how often, by weight (a
    /// wolf 6, a splinter cat 1). Empty for a spot that's always <see cref="Kind"/>.
    /// </summary>
    public IReadOnlyList<(string Kind, int Weight)> Pool { get; init; } = [];

    /// <summary>How likely anything is there at all on a visit, 0 to 1 (1: always).</summary>
    public float Chance { get; init; } = 1;

    /// <summary>Every kind that can turn up at this spot.</summary>
    public IEnumerable<string> Kinds => Pool.Count > 0 ? Pool.Select(p => p.Kind) : [Kind];

    /// <summary>What turns up this visit, or null for nothing.</summary>
    public string? Roll(Random random)
    {
        if (Chance < 1 && random.NextDouble() >= Chance) return null;
        if (Pool.Count == 0) return Kind;
        var pick = random.Next(Pool.Sum(p => p.Weight));
        foreach (var (kind, weight) in Pool)
        {
            if (pick < weight) return kind;
            pick -= weight;
        }
        return Pool[^1].Kind;
    }
}

/// <summary>
/// A change of light over a map while a story flag holds: from <paramref name="Flag"/> being set
/// until <paramref name="Until"/> is (or for good, if that's null).
/// </summary>
/// <param name="Ambient">The light as <c>#rrggbb</c>.</param>
public sealed record MapLighting(string Flag, string? Until, string Ambient);

/// <summary>
/// A patch of the map that changes once a flag is set: a bridge grown across a stream, blight
/// lifting off a field. <paramref name="Rows"/> are written like the map's own, from <paramref name="At"/>;
/// a space leaves that cell as it was.
/// </summary>
public sealed record MapChange(string Flag, GridPoint At, IReadOnlyList<string> Rows);

/// <summary>A conversation an entity has instead of its usual one, once a world flag is set.</summary>
/// <param name="Sets">A flag to set when the conversation ends.</param>
public sealed record DialogueBranch(string Flag, string Dialogue, string? Sets = null);

/// <summary>
/// An animal that can be driven somewhere by walking up behind it (see <see cref="Movement.Herding"/>):
/// once it's within <paramref name="Radius"/> cells of <paramref name="To"/>, <paramref name="Sets"/> is set.
/// </summary>
public sealed record HerdDef(GridPoint To, int Radius, string Sets);

/// <summary>Something on the map the leader can walk up to and interact with.</summary>
/// <param name="Dialogue">What it says the first time.</param>
/// <param name="Repeat">What it says after that; null repeats <paramref name="Dialogue"/>.</param>
/// <param name="Look">Which sprite an NPC uses.</param>
/// <param name="Joins">The character an NPC becomes when they join the party after talking; once
/// they have, they're no longer on the map.</param>
/// <param name="AfterJoin">What they say once they've joined, e.g. a tutorial.</param>
/// <param name="When">Conversations that take over once a flag is set, checked in order.</param>
/// <param name="HiddenIf">A flag that, once set, takes the entity off the map (a cleared rockfall, say).</param>
/// <param name="Scale">Drawn this many times bigger, for giants.</param>
/// <param name="Gives">An item a chest holds, given the first time it's opened.</param>
/// <param name="Shop">The shop an NPC keeps; their stock comes up after they've spoken.</param>
/// <param name="Sets">A flag set when the first conversation ends (picking up Gran's notebook, say).</param>
/// <param name="JoinsAfter">A flag that has to be set before talking to them makes them join.</param>
/// <param name="ShowIf">A flag the entity waits for before it's on the map at all.</param>
/// <param name="Heals">HP a second it gives back to party members standing close by (an apple tree); 0 for none.</param>
public sealed record MapEntity(EntityKind Kind, string Id, GridPoint At, string Dialogue, string? Repeat, string? Look,
    string? Joins = null, string? AfterJoin = null, IReadOnlyList<DialogueBranch>? When = null, string? HiddenIf = null, float Scale = 1,
    string? Gives = null, string? Shop = null, string? Sets = null, string? JoinsAfter = null, string? ShowIf = null, int Heals = 0)
{
    public IReadOnlyList<DialogueBranch> When { get; init; } = When ?? [];

    /// <summary>
    /// For a post to swing from: the cell the party lands on across the gap. Only someone with a
    /// rope can do it (<see cref="SwingWith"/>); without them it's just talk.
    /// </summary>
    public GridPoint? Swing { get; init; }

    /// <summary>The party member who has to be along to swing from the post (Sluefoot Sue and her lasso).</summary>
    public string? SwingWith { get; init; }

    /// <summary>For an animal that can be driven somewhere: where to, and the flag it sets on arriving.</summary>
    public HerdDef? Herd { get; init; }
}

/// <summary>
/// A strip of cells that moves the party to another map's spawn point, or opens the world map
/// when it leads to <see cref="World.WorldAtlas.ExitId"/>.
/// </summary>
/// <param name="Sign">A sign hung by the door this exit goes in at ("shop": a sign with a money bag).</param>
public sealed record MapExit(GridPoint At, int Width, int Height, string ToMap, string ToSpawn, string? Sign = null)
{
    public static readonly IReadOnlyList<string> Signs = ["shop"];

    public bool ToWorld => ToMap == World.WorldAtlas.ExitId;

    public bool Contains(GridPoint p) => p.X >= At.X && p.X < At.X + Width && p.Y >= At.Y && p.Y < At.Y + Height;
}

public sealed class MapFormatException(string message) : Exception(message);

/// <summary>
/// A field map as authored in <c>game/data/maps/*.json</c>: a grid of tile symbols (see
/// <see cref="TileLegend"/>), named spawn points, interactable entities, exits and enemies. Parsing checks
/// everything that can be checked inside one file, so a broken map fails on load rather than when
/// someone walks into it.
/// </summary>
public sealed class MapLayout
{
    public string Id { get; }
    public string Name { get; }
    public int Width { get; }
    public int Height { get; }
    public IReadOnlyDictionary<string, GridPoint> Spawns { get; }
    public IReadOnlyList<MapEntity> Entities { get; }
    public IReadOnlyList<MapExit> Exits { get; }
    public IReadOnlyList<EnemySpawn> Enemies { get; }

    /// <summary>
    /// The light over the whole map as <c>#rrggbb</c> (dusk in a deep wood, the dark of a tunnel),
    /// or null for plain daylight. Lights (campfires, the party's lantern) show up against it.
    /// </summary>
    public string? Ambient { get; private init; }

    /// <summary>How the map's buildings are built: "cabin" (logs), "sod" (the plains), "brick" (a mill town) or "clapboard" (the coast).</summary>
    public string BuildingStyle { get; private init; } = "cabin";

    public static readonly IReadOnlyList<string> BuildingStyles = ["cabin", "sod", "brick", "clapboard"];

    /// <summary>Conversations that play by themselves on arrival, the first one due.</summary>
    public IReadOnlyList<MapScene> Scenes { get; private init; } = [];

    /// <summary>The weather the story brings, checked in order by <see cref="WeatherFor"/>.</summary>
    public IReadOnlyList<MapWeather> WeatherChanges { get; private init; } = [];

    /// <summary>The weather over the map now: the first of its <see cref="WeatherChanges"/> that holds, otherwise clear.</summary>
    public Weather WeatherFor(Quests.WorldFlags flags) =>
        WeatherChanges.FirstOrDefault(w => (w.Flag is null || flags.Has(w.Flag)) && (w.Until is null || !flags.Has(w.Until)))?.Weather ?? Weather.Clear;

    /// <summary>Patches of the map that change with the story, applied in order by <see cref="Patched"/>.</summary>
    public IReadOnlyList<MapChange> Changes { get; private init; } = [];

    /// <summary>
    /// The map as it stands with these flags: every change whose flag is set laid over it. Returns
    /// this same map if none applies.
    /// </summary>
    public MapLayout Patched(Quests.WorldFlags flags)
    {
        var due = Changes.Where(c => flags.Has(c.Flag)).ToList();
        if (due.Count == 0) return this;
        var patched = (TileLegend.Cell[,])cells.Clone();
        foreach (var change in due)
            for (var dy = 0; dy < change.Rows.Count; dy++)
                for (var dx = 0; dx < change.Rows[dy].Length; dx++)
                {
                    var ch = change.Rows[dy][dx];
                    if (ch != ' ' && TileLegend.TryGet(ch, out var cell)) patched[change.At.X + dx, change.At.Y + dy] = cell;
                }
        return new MapLayout(Id, Name, patched, Spawns, Entities, Exits, Enemies)
        {
            Ambient = Ambient, Scenes = Scenes, Lighting = Lighting, Changes = Changes, WeatherChanges = WeatherChanges,
            BuildingStyle = BuildingStyle, Decor = Decor, Scatter = Scatter, PlainGround = PlainGround,
        };
    }

    /// <summary>Decorations put on the map by hand (see <see cref="MapDecor"/>).</summary>
    public IReadOnlyList<MapDecor> Decor { get; private init; } = [];

    /// <summary>Decorations sprinkled over the map by rule, as well as the defaults (see <see cref="DecorBook"/>).</summary>
    public IReadOnlyList<ScatterRule> Scatter { get; private init; } = [];

    /// <summary>No default sprinkles here (a room, a stage): only the map's own.</summary>
    public bool PlainGround { get; private init; }

    /// <summary>Changes of light the story brings (night falling on a town), checked in order.</summary>
    public IReadOnlyList<MapLighting> Lighting { get; private init; } = [];

    /// <summary>
    /// The light over the map now: the first of its <see cref="Lighting"/> that holds, otherwise
    /// its <see cref="Ambient"/>.
    /// </summary>
    public string? AmbientFor(Quests.WorldFlags flags) =>
        Lighting.FirstOrDefault(l => flags.Has(l.Flag) && (l.Until is null || !flags.Has(l.Until)))?.Ambient ?? Ambient;

    readonly TileLegend.Cell[,] cells;

    MapLayout(string id, string name, TileLegend.Cell[,] cells, IReadOnlyDictionary<string, GridPoint> spawns,
        IReadOnlyList<MapEntity> entities, IReadOnlyList<MapExit> exits, IReadOnlyList<EnemySpawn> enemies)
    {
        Id = id;
        Name = name;
        this.cells = cells;
        Width = cells.GetLength(0);
        Height = cells.GetLength(1);
        Spawns = spawns;
        Entities = entities;
        Exits = exits;
        Enemies = enemies;
    }

    public bool InBounds(GridPoint p) => p.X >= 0 && p.Y >= 0 && p.X < Width && p.Y < Height;

    public TileLegend.Cell CellAt(GridPoint p) => cells[p.X, p.Y];

    public bool IsWalkable(GridPoint p) => InBounds(p) && cells[p.X, p.Y].IsWalkable;

    public static MapLayout Parse(string json)
    {
        MapFile file;
        try
        {
            file = JsonSerializer.Deserialize<MapFile>(json, JsonOptions) ?? throw new MapFormatException("Map file is empty.");
        }
        catch (JsonException e)
        {
            throw new MapFormatException($"Map file isn't valid JSON: {e.Message}");
        }

        var id = Required(file.Id, "id");
        if (file.Rows is not { Count: > 0 }) throw new MapFormatException($"Map '{id}' has no rows.");

        var width = file.Rows[0].Length;
        var cells = new TileLegend.Cell[width, file.Rows.Count];
        for (var y = 0; y < file.Rows.Count; y++)
        {
            var row = file.Rows[y];
            if (row.Length != width)
                throw new MapFormatException($"Map '{id}' row {y} is {row.Length} wide; row 0 is {width}.");
            for (var x = 0; x < width; x++)
            {
                if (!TileLegend.TryGet(row[x], out cells[x, y]))
                    throw new MapFormatException($"Map '{id}' has an unknown tile '{row[x]}' at ({x}, {y}).");
            }
        }

        var map = new MapLayout(id, file.Name ?? id, cells,
            (file.Spawns ?? []).ToDictionary(s => s.Key, s => Point(s.Value, $"spawn '{s.Key}'", id)),
            (file.Entities ?? []).Select(e => Entity(e, id)).ToList(),
            (file.Exits ?? []).Select(e => Exit(e, id)).ToList(),
            (file.Enemies ?? []).Select(e => Enemy(e, id)).ToList())
        {
            Ambient = file.Ambient is null ? null
                : IsColour(file.Ambient) ? file.Ambient
                : throw new MapFormatException($"Map '{id}' has an \"ambient\" of '{file.Ambient}'; it should be a colour like \"#8090b0\"."),
            Scenes = (file.Scenes ?? []).Select((sc, i) => new MapScene(
                Required(sc.Dialogue, $"scenes[{i}].dialogue in '{id}'"), Required(sc.Flag, $"scenes[{i}].flag in '{id}'"), sc.After)).ToList(),
            Lighting = (file.Lighting ?? []).Select((l, i) => new MapLighting(
                Required(l.Flag, $"lighting[{i}].flag in '{id}'"), l.Until,
                l.Ambient is { } colour && IsColour(colour) ? colour
                    : throw new MapFormatException($"Map '{id}' lighting[{i}] needs an \"ambient\" colour like \"#8090b0\"."))).ToList(),
            Changes = (file.Changes ?? []).Select((c, i) => Change(c, i, id, cells)).ToList(),
            WeatherChanges = (file.Weather ?? []).Select((w, i) => Sky(w, i, id)).ToList(),
            BuildingStyle = file.Buildings is null ? "cabin"
                : BuildingStyles.Contains(file.Buildings) ? file.Buildings
                : throw new MapFormatException($"Map '{id}' has buildings of '{file.Buildings}'; they can be {string.Join(", ", BuildingStyles)}."),
            Decor = (file.Decor ?? []).Select((d, i) => new MapDecor(
                Required(d.Look, $"decor[{i}].look in '{id}'"),
                d.At is [var x, var y] && x >= 0 && y >= 0 && x <= cells.GetLength(0) && y <= cells.GetLength(1) ? x : throw new MapFormatException($"Map '{id}' decor[{i}] needs an \"at\" of [x, y] on the map."),
                d.At[1], d.Flag, d.Until)).ToList(),
            Scatter = (file.Scatter ?? []).Select((r, i) => ScatterOf(r, $"map '{id}' scatter[{i}]")).ToList(),
            PlainGround = file.Plain ?? false,
        };
        map.Validate();
        return map;
    }

    void Validate()
    {
        if (Spawns.Count == 0) throw new MapFormatException($"Map '{Id}' has no spawn points.");
        foreach (var (name, at) in Spawns)
        {
            if (!IsWalkable(at)) throw new MapFormatException($"Map '{Id}' spawn '{name}' at ({at.X}, {at.Y}) isn't on walkable ground.");
        }

        var ids = new HashSet<string>();
        foreach (var entity in Entities)
        {
            if (!ids.Add(entity.Id)) throw new MapFormatException($"Map '{Id}' has two entities called '{entity.Id}'.");
            // A thing is a prop and can sit anywhere (a keelboat moored on the river); everyone else needs ground.
            if (entity.Kind != EntityKind.Thing && !IsWalkable(entity.At))
                throw new MapFormatException($"Map '{Id}' entity '{entity.Id}' at ({entity.At.X}, {entity.At.Y}) isn't on walkable ground.");
            if (!InBounds(entity.At))
                throw new MapFormatException($"Map '{Id}' entity '{entity.Id}' at ({entity.At.X}, {entity.At.Y}) is off the map.");
            if (entity.Swing is { } landing && !IsWalkable(landing))
                throw new MapFormatException($"Map '{Id}' entity '{entity.Id}' swings to ({landing.X}, {landing.Y}), which isn't walkable ground.");
            if (entity.Herd is { } herd && !IsWalkable(herd.To))
                throw new MapFormatException($"Map '{Id}' entity '{entity.Id}' is driven to ({herd.To.X}, {herd.To.Y}), which isn't walkable ground.");
        }

        foreach (var enemy in Enemies)
        {
            if (!IsWalkable(enemy.At))
                throw new MapFormatException($"Map '{Id}' enemy '{enemy.Kind}' at ({enemy.At.X}, {enemy.At.Y}) isn't on walkable ground.");
        }

        foreach (var exit in Exits)
        {
            var far = new GridPoint(exit.At.X + exit.Width - 1, exit.At.Y + exit.Height - 1);
            if (exit.Width < 1 || exit.Height < 1 || !InBounds(exit.At) || !InBounds(far))
                throw new MapFormatException($"Map '{Id}' exit to '{exit.ToMap}' isn't inside the map.");
            foreach (var spawn in Spawns.Values)
            {
                // Arriving on an exit would bounce the party straight back out.
                if (exit.Contains(spawn)) throw new MapFormatException($"Map '{Id}' has a spawn point inside its exit to '{exit.ToMap}'.");
            }
        }
    }

    static MapChange Change(ChangeFile c, int i, string mapId, TileLegend.Cell[,] cells)
    {
        var flag = Required(c.Flag, $"changes[{i}].flag in '{mapId}'");
        var at = Point(c.At, $"changes[{i}]", mapId);
        if (c.Rows is not { Count: > 0 }) throw new MapFormatException($"Map '{mapId}' changes[{i}] has no rows.");
        for (var dy = 0; dy < c.Rows.Count; dy++)
            for (var dx = 0; dx < c.Rows[dy].Length; dx++)
            {
                var ch = c.Rows[dy][dx];
                if (ch == ' ') continue;
                var (x, y) = (at.X + dx, at.Y + dy);
                if (x < 0 || y < 0 || x >= cells.GetLength(0) || y >= cells.GetLength(1))
                    throw new MapFormatException($"Map '{mapId}' changes[{i}] runs off the map at ({x}, {y}).");
                if (!TileLegend.TryGet(ch, out _))
                    throw new MapFormatException($"Map '{mapId}' changes[{i}] has an unknown tile '{ch}'.");
            }
        return new MapChange(flag, at, c.Rows);
    }

    static MapWeather Sky(WeatherFile w, int i, string mapId)
    {
        if (!Weather.TryParse(w.Kind, out var kind))
            throw new MapFormatException($"Map '{mapId}' weather[{i}] has a \"kind\" of '{w.Kind}'; it should be clear, dust, fog, rain or wind.");
        var wind = w.Wind switch
        {
            null => (0f, 0f),
            [var x, var y] => (x, y),
            _ => throw new MapFormatException($"Map '{mapId}' weather[{i}] needs a \"wind\" of [x, y] in pixels a second."),
        };
        return new MapWeather(w.Flag, w.Until, new Weather(kind, wind.Item1, wind.Item2));
    }

    static MapEntity Entity(EntityFile e, string mapId)
    {
        var id = Required(e.Id, $"entities[].id in '{mapId}'");
        var kind = e.Kind?.ToLowerInvariant() switch
        {
            "npc" => EntityKind.Npc,
            "sign" => EntityKind.Sign,
            "chest" => EntityKind.Chest,
            "camp" => EntityKind.Camp,
            "obstacle" => EntityKind.Obstacle,
            "thing" => EntityKind.Thing,
            _ => throw new MapFormatException($"Map '{mapId}' entity '{id}' has an unknown kind '{e.Kind}'."),
        };
        if (e.Joins is not null && kind != EntityKind.Npc)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can't join the party; only NPCs can.");
        if (e.JoinsAfter is not null && e.Joins is null)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' has a \"joinsAfter\" but doesn't join.");
        if (e.AfterJoin is not null && e.Joins is null)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' has an \"afterJoin\" but doesn't join.");
        if (e.Scale is { } scale && (scale < 1 || kind != EntityKind.Npc))
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can only have a \"scale\" of 1 or more, and only as an NPC.");
        if (kind == EntityKind.Thing && string.IsNullOrWhiteSpace(e.Look))
            throw new MapFormatException($"Map '{mapId}' entity '{id}' is a thing, so it needs a \"look\" from the props sheet.");
        if (e.Gives is not null && kind is not (EntityKind.Chest or EntityKind.Npc))
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can't give items; only chests and people can.");
        if (e.Shop is not null && kind != EntityKind.Npc)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can't keep a shop; only NPCs can.");
        if ((e.Swing is null) != (e.SwingWith is null))
            throw new MapFormatException($"Map '{mapId}' entity '{id}' needs both a \"swing\" landing and who \"swingWith\", or neither.");
        if (e.Swing is not null && kind != EntityKind.Thing)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can't be swung from; only things (a post) can.");
        if (e.Herd is not null && kind != EntityKind.Npc)
            throw new MapFormatException($"Map '{mapId}' entity '{id}' can't be herded; only NPCs (animals) can.");
        var when = (e.When ?? []).Select((w, i) => new DialogueBranch(
            Required(w.Flag, $"when[{i}].flag of entity '{id}' in '{mapId}'"),
            Required(w.Dialogue, $"when[{i}].dialogue of entity '{id}' in '{mapId}'"), w.Sets)).ToList();
        return new MapEntity(kind, id, Point(e.At, $"entity '{id}'", mapId),
            Required(e.Dialogue, $"dialogue of entity '{id}' in '{mapId}'"), e.Repeat, e.Look, e.Joins, e.AfterJoin,
            when.Count > 0 ? when : null, e.HiddenIf, e.Scale ?? 1, e.Gives, e.Shop, e.Sets, e.JoinsAfter, e.ShowIf, e.Heals ?? 0)
        {
            Swing = e.Swing is null ? null : Point(e.Swing, $"entity '{id}' swing", mapId),
            SwingWith = e.SwingWith,
            Herd = e.Herd is { } h
                ? new HerdDef(Point(h.To, $"entity '{id}' herd", mapId), h.Radius ?? 2, Required(h.Sets, $"herd.sets of entity '{id}' in '{mapId}'"))
                : null,
        };
    }

    static EnemySpawn Enemy(EnemyFile e, string mapId)
    {
        if (e.Pool is { } pool)
        {
            if (e.Kind is not null) throw new MapFormatException($"Map '{mapId}' has an enemy with both a \"kind\" and a \"pool\"; give one.");
            if (pool.Count == 0 || pool.Values.Any(w => w <= 0))
                throw new MapFormatException($"Map '{mapId}' has an enemy pool that needs kinds with weights above 0.");
            if (e.Flag is not null) throw new MapFormatException($"Map '{mapId}' has an enemy pool with a \"flag\"; a one-off enemy has to be one kind.");
            var at = Point(e.At, "enemy pool", mapId);
            var chance = e.Chance ?? 1;
            if (chance is <= 0 or > 1) throw new MapFormatException($"Map '{mapId}' enemy pool at ({at.X}, {at.Y}) needs a \"chance\" above 0, up to 1.");
            var entries = pool.Select(p => (p.Key, p.Value)).ToList();
            return new EnemySpawn(entries[0].Key, at) { Pool = entries, Chance = chance };
        }
        var kind = Required(e.Kind, $"enemies[].kind in '{mapId}'");
        var spawn = new EnemySpawn(kind, Point(e.At, $"enemy '{kind}'", mapId), e.Flag, e.Dialogue);
        if (e.Chance is { } c)
        {
            if (c is <= 0 or > 1) throw new MapFormatException($"Map '{mapId}' enemy '{kind}' needs a \"chance\" above 0, up to 1.");
            spawn = spawn with { Chance = c };
        }
        return spawn;
    }

    static MapExit Exit(ExitFile e, string mapId)
    {
        var to = Required(e.To, $"exits[].to in '{mapId}'");
        var size = e.Size ?? [1, 1];
        if (size.Length != 2) throw new MapFormatException($"Map '{mapId}' exit to '{to}' needs a size of [width, height].");
        var spawn = to == World.WorldAtlas.ExitId ? e.Spawn ?? "" : Required(e.Spawn, $"spawn of exit to '{to}' in '{mapId}'");
        if (e.Sign is { } sign && !MapExit.Signs.Contains(sign))
            throw new MapFormatException($"Map '{mapId}' exit to '{to}' has a sign '{sign}'; signs can be {string.Join(", ", MapExit.Signs)}.");
        return new MapExit(Point(e.At, $"exit to '{to}'", mapId), size[0], size[1], to, spawn, e.Sign);
    }

    /// <summary>A sprinkle rule as written: "on" and "near" name ground kinds (Grass, Snow, Sand...).</summary>
    internal static ScatterRule ScatterOf(ScatterFile r, string where)
    {
        static TileKind Kind(string name, string where) =>
            Enum.TryParse<TileKind>(name, ignoreCase: true, out var k) ? k : throw new MapFormatException($"{where}: there's no ground called '{name}'.");
        if (r.On is not { Count: > 0 }) throw new MapFormatException($"{where} needs \"on\": the ground kinds it sprinkles.");
        if (r.Looks is not { Count: > 0 }) throw new MapFormatException($"{where} needs \"looks\": the decorations it sprinkles.");
        if (r.Density is not (> 0 and <= 1)) throw new MapFormatException($"{where} needs a \"density\" above 0, up to 1.");
        return new ScatterRule(r.On.Select(n => Kind(n, where)).ToList(), r.Looks, r.Density.Value,
            r.Near?.Select(n => Kind(n, where)).ToList(), r.Flag, r.Until);
    }

    internal static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    static bool IsColour(string text) =>
        text.Length == 7 && text[0] == '#' && text.Skip(1).All(Uri.IsHexDigit);

    /// <summary>
    /// Which of a cell's four neighbours pass a test, as bits: 1 north, 2 east, 4 south, 8 west.
    /// Cells off the map count as <paramref name="offMap"/>: by default passing, so the edges of
    /// the map don't draw borders.
    /// </summary>
    public int NeighbourMask(GridPoint p, Func<TileLegend.Cell, bool> test, bool offMap = true)
    {
        var mask = 0;
        (int Dx, int Dy, int Bit)[] sides = [(0, -1, 1), (1, 0, 2), (0, 1, 4), (-1, 0, 8)];
        foreach (var (dx, dy, bit) in sides)
        {
            var n = new GridPoint(p.X + dx, p.Y + dy);
            if (InBounds(n) ? test(CellAt(n)) : offMap) mask |= bit;
        }
        return mask;
    }

    static GridPoint Point(int[]? xy, string what, string mapId) =>
        xy is [var x, var y] ? new GridPoint(x, y) : throw new MapFormatException($"Map '{mapId}' {what} needs a position of [x, y].");

    static string Required(string? value, string what) =>
        string.IsNullOrWhiteSpace(value) ? throw new MapFormatException($"Missing {what}.") : value;

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    sealed record MapFile(string? Id, string? Name, List<string>? Rows, Dictionary<string, int[]>? Spawns,
        List<EntityFile>? Entities, List<ExitFile>? Exits, List<EnemyFile>? Enemies, string? Ambient, List<SceneFile>? Scenes,
        List<LightingFile>? Lighting, List<ChangeFile>? Changes, List<WeatherFile>? Weather, string? Buildings,
        List<DecorFile>? Decor, List<ScatterFile>? Scatter, bool? Plain);

    sealed record DecorFile(string? Look, float[]? At, string? Flag, string? Until);

    internal sealed record ScatterFile(List<string>? On, List<string>? Looks, float? Density, List<string>? Near, string? Flag, string? Until);

    sealed record WeatherFile(string? Kind, string? Flag, string? Until, float[]? Wind);

    sealed record ChangeFile(string? Flag, int[]? At, List<string>? Rows);

    sealed record LightingFile(string? Flag, string? Until, string? Ambient);

    sealed record SceneFile(string? Dialogue, string? Flag, string? After);

    sealed record EnemyFile(string? Kind, int[]? At, string? Flag, string? Dialogue, Dictionary<string, int>? Pool, float? Chance);

    sealed record BranchFile(string? Flag, string? Dialogue, string? Sets);

    sealed record EntityFile(string? Kind, string? Id, int[]? At, string? Dialogue, string? Repeat, string? Look, string? Joins, string? AfterJoin,
        List<BranchFile>? When, string? HiddenIf, float? Scale, string? Gives, string? Shop, string? Sets,
        string? JoinsAfter, string? ShowIf, int? Heals, int[]? Swing, string? SwingWith, HerdFile? Herd);

    sealed record HerdFile(int[]? To, int? Radius, string? Sets);

    sealed record ExitFile(int[]? At, int[]? Size, string? To, string? Spawn, string? Sign);
}
