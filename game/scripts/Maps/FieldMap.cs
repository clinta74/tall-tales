using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;

namespace TallTales.Game;

/// <summary>
/// A field map built from a <see cref="MapLayout"/>: a ground layer, then a y-sorted layer holding
/// upright tiles, entities and the party, so characters pass in front of and behind trees by depth.
/// Walls run around the edge so nobody can walk off the map.
/// </summary>
public partial class FieldMap : Node2D
{
    public const int Tile = TileKinds.Size;

    static readonly PackedScene NpcScene = GD.Load<PackedScene>("res://scenes/actors/npcs/npc.tscn");
    static readonly PackedScene SignScene = GD.Load<PackedScene>("res://scenes/actors/npcs/sign.tscn");
    static readonly PackedScene ChestScene = GD.Load<PackedScene>("res://scenes/actors/npcs/chest.tscn");
    static readonly PackedScene CampScene = GD.Load<PackedScene>("res://scenes/actors/npcs/camp.tscn");
    static readonly PackedScene ObstacleScene = GD.Load<PackedScene>("res://scenes/actors/npcs/obstacle.tscn");
    static readonly PackedScene EnemyScene = GD.Load<PackedScene>("res://scenes/actors/enemies/enemy.tscn");

    readonly List<Enemy> enemies = new();
    readonly List<FieldEntity> entities = new();

    public MapLayout Layout { get; private set; } = null!;

    /// <summary>The y-sorted layer characters go on.</summary>
    public Node2D Actors { get; private set; } = null!;

    /// <summary>The enemies put on the map when it was built (some may since have been beaten).</summary>
    public IReadOnlyList<Enemy> Enemies => enemies;

    /// <summary>Whether the map is dark enough that the party carries a lantern.</summary>
    public bool IsDark => ambient.Color.Luminance < 0.5f;

    /// <summary>The light over the whole map; white is plain daylight.</summary>
    CanvasModulate ambient = null!;

    /// <summary>The flags of the map's changes that are painted in now.</summary>
    HashSet<string> appliedFlags = [];

    public Rect2I Bounds => new(0, 0, Layout.Width * Tile, Layout.Height * Tile);

    /// <summary>The controlled party member stepped onto an exit. Raised after physics, so it's safe to change maps.</summary>
    public event Action<MapExit>? ExitReached;

    public event Action<FieldEntity, PartyMember>? EntityInteracted;

    /// <summary>An animal being driven got where it was going (see <see cref="HerdMover"/>).</summary>
    public event Action<HerdDef>? Herded;

    /// <summary>Who herded animals shy away from: the leader's feet. Set by the game.</summary>
    public Func<Vector2?> Herder { get; set; } = () => null;

    /// <summary>An entity on the map by its id, if it's here.</summary>
    public FieldEntity? Entity(string id) => entities.FirstOrDefault(e => IsInstanceValid(e) && e.Data.Id == id);

    /// <summary>How fast a current tile carries whoever's in it, in pixels per second.</summary>
    const float CurrentSpeed = 55;

    /// <summary>The weather over the map now (see <see cref="MapLayout.WeatherFor"/>).</summary>
    public Weather Weather { get; private set; } = Weather.Clear;

    TileMapLayer ground = null!;
    TileMapLayer objects = null!;
    List<Building> buildings = [];

    public void Build(MapLayout layout, WorldFlags flags, PartyRoster party, EnemyBook enemyBook)
    {
        // The map as the story has left it: bridges grown, blight lifted.
        layout = layout.Patched(flags);
        Layout = layout;
        Name = layout.Id;

        var tiles = FieldTileSet.Get();
        var half = Vector2.One * FieldTileSet.LayerScale;
        ground = new TileMapLayer { Name = "Ground", TileSet = tiles, Scale = half };
        AddChild(ground);
        // Flat decorations lie on the ground, under everyone.
        decorFlat = new Node2D { Name = "Decor" };
        AddChild(decorFlat);
        Actors = new Node2D { Name = "Actors", YSortEnabled = true };
        AddChild(Actors);
        objects = new TileMapLayer { Name = "Objects", TileSet = tiles, YSortEnabled = true, Scale = half };
        Actors.AddChild(objects);

        // Buildings with a picture are drawn whole, standing on grass.
        buildings = Buildings.Find(layout).Where(BuildingArt.Has).ToList();
        foreach (var building in buildings)
        {
            Actors.AddChild(BuildingArt.Sprite(building));
            AddChild(BuildingArt.Body(building));
        }
        PaintTiles();
        PaintDecor(flags);
        appliedFlags = layout.Changes.Where(c => flags.Has(c.Flag)).Select(c => c.Flag).ToHashSet();
        Weather = layout.WeatherFor(flags);
        ambient = new CanvasModulate { Name = "Ambient", Color = Light(flags) };
        AddChild(ambient);

        foreach (var entity in layout.Entities.Where(e => EntityInteraction.IsPresent(e, party, flags))) AddEntity(entity, flags);
        // Spots with a pool roll what's there each time the party arrives.
        var rolls = new Random();
        foreach (var spawn in layout.Enemies.Where(e => EntityInteraction.IsPresent(e, flags)))
            if (spawn.Roll(rolls) is { } kind) AddEnemy(spawn, kind, enemyBook);
        foreach (var exit in layout.Exits) AddExit(exit);
        AddEdges();
    }

    void PaintTiles()
    {
        ground.Clear();
        objects.Clear();
        for (var y = 0; y < Layout.Height; y++)
            for (var x = 0; x < Layout.Width; x++)
            {
                var at = new GridPoint(x, y);
                var cell = Layout.CellAt(at);
                var tile = buildings.Any(b => b.Contains(at))
                    ? FieldTileSet.PlainTile(TileKind.Grass, at)
                    : FieldTileSet.GroundTile(Layout, at);
                ground.SetCell(new Vector2I(x, y), FieldTileSet.GroundSource, tile);
                if (cell.Object is { } obj)
                    objects.SetCell(new Vector2I(x, y), FieldTileSet.ObjectSource, FieldTileSet.ObjectTile(Layout, at, obj));
            }
    }

    Node2D decorFlat = null!;
    readonly List<Node2D> decorStanding = [];
    List<DecorSpot> decorShown = [];

    /// <summary>
    /// Lays the decorations showing just now: flat ones on the ground, standing ones among the
    /// characters (sorted by their foot, so you can walk behind a fern). Laid again only if they've changed.
    /// </summary>
    void PaintDecor(WorldFlags flags)
    {
        var spots = GameData.Decor.Place(Layout, flags).ToList();
        if (spots.SequenceEqual(decorShown)) return;
        decorShown = spots;
        foreach (var child in decorFlat.GetChildren()) child.QueueFree();
        foreach (var node in decorStanding.Where(IsInstanceValid)) node.QueueFree();
        decorStanding.Clear();
        foreach (var spot in spots)
        {
            if (DecorArt.Make(spot) is not var (sprite, flat)) continue;
            if (flat) decorFlat.AddChild(sprite);
            else
            {
                Actors.AddChild(sprite);
                decorStanding.Add(sprite);
            }
        }
    }

    /// <summary>
    /// The push on a spot on the map: the current if it's in one, plus the wind on anyone
    /// <paramref name="moving"/> (it speeds you along or holds you back, but doesn't blow anyone
    /// standing still off the map). Nothing pushes while the party is held still (talking, say).
    /// </summary>
    public Vector2 PushAt(Vector2 position, bool moving)
    {
        if (Controls.IsLocked) return Vector2.Zero;
        var wind = moving ? new Vector2(Weather.WindX, Weather.WindY) : Vector2.Zero;
        var at = new GridPoint((int)Mathf.Floor(position.X / Tile), (int)Mathf.Floor(position.Y / Tile));
        if (!Layout.InBounds(at) || TileKinds.Current(Layout.CellAt(at).Ground) is not var (dx, dy)) return wind;
        return new Vector2(dx, dy) * CurrentSpeed + wind;
    }

    Color Light(WorldFlags flags) => Layout.AmbientFor(flags) is { } colour ? new Color(colour) : Colors.White;

    /// <summary>
    /// Catches the map up with flags that have changed: takes away entities that shouldn't be here
    /// any more (a rockfall cleared, say), fades in ones that should now, and changes the light.
    /// </summary>
    public void Refresh(WorldFlags flags, PartyRoster party)
    {
        // A bridge grown or blight lifted since: repaint the map as it is now.
        var due = Layout.Changes.Where(c => flags.Has(c.Flag)).Select(c => c.Flag).ToHashSet();
        if (!due.SetEquals(appliedFlags))
        {
            Layout = GameData.Map(Layout.Id).Patched(flags);
            appliedFlags = due;
            PaintTiles();
        }
        PaintDecor(flags);
        Weather = Layout.WeatherFor(flags);
        var light = Light(flags);
        if (!ambient.Color.IsEqualApprox(light)) ambient.CreateTween().TweenProperty(ambient, "color", light, 1.5);
        var here = entities.Where(IsInstanceValid).Select(e => e.Data).ToHashSet();
        foreach (var data in Layout.Entities.Where(e => !here.Contains(e) && EntityInteraction.IsPresent(e, party, flags)))
        {
            AddEntity(data, flags);
            var node = entities[^1];
            node.Modulate = Colors.Transparent;
            node.CreateTween().TweenProperty(node, "modulate:a", 1f, 0.6);
        }
        foreach (var entity in entities.Where(e => IsInstanceValid(e) && !EntityInteraction.IsPresent(e.Data, party, flags)).ToList())
        {
            entities.Remove(entity);
            var tween = entity.CreateTween();
            tween.TweenProperty(entity, "modulate:a", 0f, 0.4);
            tween.TweenCallback(Callable.From(entity.QueueFree));
            entity.CollisionLayer = 0;
        }
    }

    /// <summary>Where a party member's feet go when arriving at a spawn point.</summary>
    public Vector2 SpawnPosition(string spawn) =>
        Layout.Spawns.TryGetValue(spawn, out var at)
            ? StandingSpot(at)
            : throw new KeyNotFoundException($"Map '{Layout.Id}' has no spawn '{spawn}'.");

    /// <summary>Where a character's feet go to stand on a cell.</summary>
    /// <summary>
    /// Waypoints for walking from one spot to another (click-to-move): round anything solid,
    /// straight where it can be, ending on the spot itself if you can stand there, or walking on
    /// into it if it's an exit (a door). Empty when there's no way.
    /// </summary>
    public List<Vector2> Path(Vector2 from, Vector2 to)
    {
        static GridPoint Cell(Vector2 v) => new((int)Mathf.Floor(v.X / Tile), (int)Mathf.Floor(v.Y / Tile));
        var start = Cell(from);
        var goal = Cell(to);
        if (PathFinder.Find(Layout, start, goal) is not { } cells) return [];
        var points = PathFinder.Smooth(Layout, start, cells).Select(StandingSpot).ToList();
        if (PathFinder.CanStand(Layout, goal))
        {
            if (points.Count > 0) points[^1] = to;
            else points.Add(to);
        }
        else if (Layout.Exits.Any(e => e.Contains(goal))) points.Add(to);
        return points;
    }

    /// <summary>Whether someone can stand at a spot (it's on the map and not inside anything solid).</summary>
    public bool CanStand(Vector2 at) =>
        PathFinder.CanStand(Layout, new GridPoint((int)Mathf.Floor(at.X / Tile), (int)Mathf.Floor(at.Y / Tile)));

    /// <summary>
    /// Whether a battle can put someone at a spot: somewhere they can stand, a tile clear of the
    /// edge of the map, and not on a way out.
    /// </summary>
    public bool CanFightAt(Vector2 at)
    {
        var cell = new GridPoint((int)Mathf.Floor(at.X / Tile), (int)Mathf.Floor(at.Y / Tile));
        if (cell.X < 1 || cell.Y < 1 || cell.X >= Layout.Width - 1 || cell.Y >= Layout.Height - 1) return false;
        return PathFinder.CanStand(Layout, cell) && !Layout.Exits.Any(e => e.Contains(cell));
    }

    /// <summary>A door was tried that doesn't lead anywhere (it's shut).</summary>
    public event Action? DoorTried;

    /// <summary>
    /// Tries a door at a spot: if there's a door there that doesn't lead inside, it's shut, and
    /// whoever tried it gets told so. Returns whether there was a shut door to try.
    /// </summary>
    public bool TryDoor(Vector2 at)
    {
        var cell = new GridPoint((int)Mathf.Floor(at.X / Tile), (int)Mathf.Floor(at.Y / Tile));
        // The probe lands just short of the wall, so look up a cell as well.
        foreach (var c in new[] { cell, new GridPoint(cell.X, cell.Y - 1) })
        {
            if (!Layout.InBounds(c) || Layout.CellAt(c).Ground != TileKind.Door || Buildings.LeadsInside(Layout, c)) continue;
            DoorTried?.Invoke();
            return true;
        }
        return false;
    }

    public static Vector2 StandingSpot(GridPoint cell) => new(cell.X * Tile + Tile / 2, cell.Y * Tile + Tile - 4);

    void AddEntity(MapEntity entity, WorldFlags flags)
    {
        var node = (entity.Kind switch
        {
            EntityKind.Npc => NpcScene,
            EntityKind.Sign => SignScene,
            EntityKind.Camp => CampScene,
            EntityKind.Obstacle => ObstacleScene,
            EntityKind.Chest => ChestScene,
            _ => null,
        })?.Instantiate<FieldEntity>() ?? new Thing();
        node.Name = entity.Id;
        node.Data = entity;
        node.Position = new Vector2(entity.At.X * Tile + Tile / 2, entity.At.Y * Tile + Tile - 2);
        if (node is Chest chest) chest.Opened = flags.Has(EntityInteraction.FlagFor(Layout.Id, entity));
        node.Interacted += (e, who) => EntityInteracted?.Invoke(e, who);
        if (entity.Scale != 1) node.Scale = Vector2.One * entity.Scale;
        if (entity.Herd is { } herd && node is Npc)
        {
            var mover = new HerdMover { Name = "Herd", Herd = herd, Herder = () => Herder() };
            mover.Arrived += h => Herded?.Invoke(h);
            node.AddChild(mover);
        }
        Actors.AddChild(node);
        entities.Add(node);
    }

    /// <summary>Enemies come back every time the party arrives on the map.</summary>
    /// <summary>Puts an enemy down at a cell (for testing); the caller wires it up like the map's own.</summary>
    public Enemy SpawnEnemy(string kind, GridPoint at, EnemyBook book)
    {
        AddEnemy(new EnemySpawn(kind, at), kind, book);
        return enemies[^1];
    }

    Enemy AddEnemy(EnemySpawn spawn, string kind, EnemyBook book)
    {
        var enemy = EnemyScene.Instantiate<Enemy>();
        enemy.Name = $"{kind}_{spawn.At.X}_{spawn.At.Y}";
        enemy.Def = book[kind];
        enemy.Spawn = spawn;
        enemy.Position = enemy.Home = StandingSpot(spawn.At);
        Actors.AddChild(enemy);
        enemies.Add(enemy);
        return enemy;
    }

    void AddExit(MapExit exit)
    {
        var size = new Vector2(exit.Width * Tile, exit.Height * Tile);
        var area = new Area2D
        {
            Name = $"ExitTo_{exit.ToMap}",
            Position = new Vector2(exit.At.X * Tile, exit.At.Y * Tile) + size / 2,
            CollisionLayer = 0,
            CollisionMask = PhysicsLayers.Party,
            Monitorable = false,
        };
        area.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = size } });
        area.BodyEntered += body =>
        {
            if (body is PartyMember { IsControlled: true })
                Callable.From(() => ExitReached?.Invoke(exit)).CallDeferred();
        };
        AddChild(area);
    }

    void AddEdges()
    {
        var edges = new StaticBody2D { Name = "Edges", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        var bounds = Bounds;
        (Vector2 Normal, Vector2 Point)[] sides =
        [
            (Vector2.Down, new Vector2(0, 0)),
            (Vector2.Up, new Vector2(0, bounds.Size.Y)),
            (Vector2.Right, new Vector2(0, 0)),
            (Vector2.Left, new Vector2(bounds.Size.X, 0)),
        ];
        foreach (var (normal, point) in sides)
        {
            edges.AddChild(new CollisionShape2D
            {
                Position = point,
                Shape = new WorldBoundaryShape2D { Normal = normal },
            });
        }
        AddChild(edges);
    }
}
