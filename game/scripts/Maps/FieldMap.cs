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
    const int Tile = TileKinds.Size;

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
    public bool IsDark => Layout.Ambient is { } a && new Color(a).Luminance < 0.5f;

    public Rect2I Bounds => new(0, 0, Layout.Width * Tile, Layout.Height * Tile);

    /// <summary>The controlled party member stepped onto an exit. Raised after physics, so it's safe to change maps.</summary>
    public event Action<MapExit>? ExitReached;

    public event Action<FieldEntity, PartyMember>? EntityInteracted;

    public void Build(MapLayout layout, WorldFlags flags, PartyRoster party, EnemyBook enemyBook)
    {
        Layout = layout;
        Name = layout.Id;

        var tiles = FieldTileSet.Get();
        var half = Vector2.One * FieldTileSet.LayerScale;
        var ground = new TileMapLayer { Name = "Ground", TileSet = tiles, Scale = half };
        AddChild(ground);
        Actors = new Node2D { Name = "Actors", YSortEnabled = true };
        AddChild(Actors);
        var objects = new TileMapLayer { Name = "Objects", TileSet = tiles, YSortEnabled = true, Scale = half };
        Actors.AddChild(objects);

        // Buildings with a picture are drawn whole, standing on grass.
        var buildings = Buildings.Find(layout).Where(BuildingArt.Has).ToList();
        foreach (var building in buildings)
        {
            Actors.AddChild(BuildingArt.Sprite(building));
            AddChild(BuildingArt.Body(building));
        }

        for (var y = 0; y < layout.Height; y++)
            for (var x = 0; x < layout.Width; x++)
            {
                var at = new GridPoint(x, y);
                var cell = layout.CellAt(at);
                var tile = buildings.Any(b => b.Contains(at))
                    ? FieldTileSet.PlainTile(TileKind.Grass, at)
                    : FieldTileSet.GroundTile(layout, at);
                ground.SetCell(new Vector2I(x, y), FieldTileSet.GroundSource, tile);
                if (cell.Object is { } obj)
                    objects.SetCell(new Vector2I(x, y), FieldTileSet.ObjectSource, FieldTileSet.ObjectTile(layout, at, obj));
            }
        if (layout.Ambient is { } ambient) AddChild(new CanvasModulate { Name = "Ambient", Color = new Color(ambient) });

        foreach (var entity in layout.Entities.Where(e => EntityInteraction.IsPresent(e, party, flags))) AddEntity(entity, flags);
        foreach (var spawn in layout.Enemies.Where(e => EntityInteraction.IsPresent(e, flags))) AddEnemy(spawn, enemyBook);
        foreach (var exit in layout.Exits) AddExit(exit);
        AddEdges();
    }

    /// <summary>Takes away entities that shouldn't be here any more, now flags have changed (a rockfall cleared, say).</summary>
    public void Refresh(WorldFlags flags, PartyRoster party)
    {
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
        Actors.AddChild(node);
        entities.Add(node);
    }

    /// <summary>Enemies come back every time the party arrives on the map.</summary>
    void AddEnemy(EnemySpawn spawn, EnemyBook book)
    {
        var enemy = EnemyScene.Instantiate<Enemy>();
        enemy.Name = $"{spawn.Kind}_{spawn.At.X}_{spawn.At.Y}";
        enemy.Def = book[spawn.Kind];
        enemy.Spawn = spawn;
        enemy.Position = enemy.Home = StandingSpot(spawn.At);
        Actors.AddChild(enemy);
        enemies.Add(enemy);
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
