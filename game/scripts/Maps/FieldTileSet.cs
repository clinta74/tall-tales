using System.Text.Json;
using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// The tileset for field maps, built from the two atlases the Blender art tool writes
/// (<c>tools/BlenderArt</c>): <c>ground.png</c> and <c>objects.png</c>, each with a JSON manifest
/// saying where every kind's tiles are. Art is drawn at 32 texels a tile and the tile layers are
/// shown at half size, so a tile still covers <see cref="TileKinds.Size"/> world units.
/// <para>
/// Ground kinds come in random variants, or (when "masked") in a version for each way the four
/// neighbours can differ, so a path gets grass verges and water gets banks. Objects can be bigger
/// than a cell (a tree's canopy spreads over its neighbours); each has a texel "anchor" that stands
/// on its cell.
/// </para>
/// </summary>
public static class FieldTileSet
{
    public const string GroundAtlas = "res://assets/tilesets/ground.png";
    public const string ObjectAtlas = "res://assets/tilesets/objects.png";
    public const int GroundSource = 0, ObjectSource = 1;

    /// <summary>Texels across a tile in the atlases.</summary>
    public const int Texels = 32;

    /// <summary>Tile layers are drawn at this scale to fit art to the map grid.</summary>
    public const float LayerScale = (float)TileKinds.Size / Texels;

    /// <summary>How far below the cell's middle an object's ground point sits, in texels.</summary>
    const int Footing = 6;

    const float WaterFrame = 0.28f;

    /// <param name="Tops">
    /// For a kind that piles up (cliffs): the variant is chosen by how far the cell is from the
    /// bottom of its pile, not at random. 0 is the face (the lowest two cells), 2 the top just
    /// above the face, 1 the rest of the top.
    /// </param>
    sealed record GroundKind(int Row, int Variants, int Frames, bool Masked, string[]? EdgeWhen, string[]? EdgeWhenNot, bool Tops);
    sealed record ObjectVariant(int X, int Y, int W, int H, int[] Anchor);
    sealed record ObjectKind(ObjectVariant[] Variants, bool Masked, string[]? ConnectsTo);

    static TileSet? cached;
    static Dictionary<TileKind, GroundKind> ground = new();
    static Dictionary<TileKind, ObjectKind> objects = new();

    static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    public static TileSet Get() => cached ??= Create();

    /// <summary>The ground tile for a cell, picked from its kind's variants and neighbours.</summary>
    public static Vector2I GroundTile(MapLayout map, GridPoint p)
    {
        var kind = map.CellAt(p).Ground;
        var spec = Ground(kind);
        var mask = 0;
        if (spec.Masked)
        {
            var when = Kinds(spec.EdgeWhen);
            var unless = Kinds(spec.EdgeWhenNot);
            // Bits are set for the sides with a border, so test for "different" and flip.
            mask = 15 & ~map.NeighbourMask(p, c => when.Length > 0 ? !when.Contains(c.Ground) : unless.Contains(c.Ground));
        }
        var variant = spec.Tops ? PileVariant(map, p, kind) : Pick(p, spec.Variants);
        return new Vector2I(variant * (spec.Masked ? 16 : 1) + mask, spec.Row);
    }

    /// <summary>A variant of a kind that doesn't depend on its neighbours, for a cell (the grass under a building).</summary>
    public static Vector2I PlainTile(TileKind kind, GridPoint p)
    {
        var spec = Ground(kind);
        return new Vector2I(Pick(p, spec.Variants) * (spec.Masked ? 16 : 1), spec.Row);
    }

    /// <summary>The object tile for a cell's object.</summary>
    public static Vector2I ObjectTile(MapLayout map, GridPoint p, TileKind kind)
    {
        var spec = Object(kind);
        var index = spec.Masked
            ? map.NeighbourMask(p, c => c.Object is { } o && Kinds(spec.ConnectsTo).Contains(o), offMap: false)
            : Pick(p, spec.Variants.Length);
        var v = spec.Variants[index];
        return new Vector2I(v.X, v.Y);
    }

    /// <summary>One variant of an object, as a texture (for drawing it outside a map).</summary>
    public static AtlasTexture ObjectTexture(TileKind kind, int variant = 0)
    {
        Get();
        var v = Object(kind).Variants[variant];
        return new AtlasTexture
        {
            Atlas = GD.Load<Texture2D>(ObjectAtlas),
            Region = new Rect2(v.X * Texels, v.Y * Texels, v.W * Texels, v.H * Texels),
        };
    }

    static int PileVariant(MapLayout map, GridPoint p, TileKind kind)
    {
        var below = 0;
        while (below < 3 && map.InBounds(new GridPoint(p.X, p.Y + below + 1)) && map.CellAt(new GridPoint(p.X, p.Y + below + 1)).Ground == kind)
            below++;
        // Off the bottom of the map counts as more of the pile.
        if (!map.InBounds(new GridPoint(p.X, p.Y + below + 1))) below = 3;
        return below <= 1 ? 0 : below == 2 ? 2 : 1;
    }

    /// <summary>A fixed, scattered choice for a cell, so a map looks the same every visit.</summary>
    static int Pick(GridPoint p, int count)
    {
        var h = (uint)(p.X * 73856093) ^ (uint)(p.Y * 19349663);
        h ^= h >> 13;
        h *= 0x5bd1e995;
        h ^= h >> 15;
        return (int)(h % (uint)count);
    }

    static TileKind[] Kinds(string[]? names) => (names ?? []).Select(Enum.Parse<TileKind>).ToArray();

    static GroundKind Ground(TileKind kind) =>
        ground.TryGetValue(kind, out var spec) ? spec : throw new KeyNotFoundException($"No ground art for {kind} in {GroundAtlas}.");

    static ObjectKind Object(TileKind kind) =>
        objects.TryGetValue(kind, out var spec) ? spec : throw new KeyNotFoundException($"No object art for {kind} in {ObjectAtlas}.");

    static Dictionary<TileKind, T> Manifest<T>(string atlas) =>
        JsonSerializer.Deserialize<Dictionary<string, T>>(Godot.FileAccess.GetFileAsString(atlas.Replace(".png", ".json")), Json)!
            .ToDictionary(e => Enum.Parse<TileKind>(e.Key), e => e.Value);

    static TileSet Create()
    {
        ground = Manifest<GroundKind>(GroundAtlas);
        objects = Manifest<ObjectKind>(ObjectAtlas);

        var set = new TileSet { TileSize = new Vector2I(Texels, Texels) };
        set.AddPhysicsLayer();
        set.SetPhysicsLayerCollisionLayer(0, PhysicsLayers.World);
        set.SetPhysicsLayerCollisionMask(0, 0);

        var groundSource = new TileSetAtlasSource { Texture = GD.Load<Texture2D>(GroundAtlas), TextureRegionSize = new Vector2I(Texels, Texels) };
        set.AddSource(groundSource, GroundSource);
        foreach (var (kind, spec) in ground)
        {
            var perFrame = spec.Variants * (spec.Masked ? 16 : 1);
            for (var column = 0; column < perFrame; column++)
            {
                var coords = new Vector2I(column, spec.Row);
                groundSource.CreateTile(coords);
                if (spec.Frames > 1)
                {
                    // Frames sit a whole frame's worth of columns apart.
                    groundSource.SetTileAnimationSeparation(coords, new Vector2I(perFrame - 1, 0));
                    groundSource.SetTileAnimationFramesCount(coords, spec.Frames);
                    for (var f = 0; f < spec.Frames; f++) groundSource.SetTileAnimationFrameDuration(coords, f, WaterFrame);
                }
                Block(groundSource.GetTileData(coords, 0), kind);
            }
        }

        var objectSource = new TileSetAtlasSource { Texture = GD.Load<Texture2D>(ObjectAtlas), TextureRegionSize = new Vector2I(Texels, Texels) };
        set.AddSource(objectSource, ObjectSource);
        foreach (var (kind, spec) in objects)
        {
            foreach (var v in spec.Variants)
            {
                var coords = new Vector2I(v.X, v.Y);
                objectSource.CreateTile(coords, new Vector2I(v.W, v.H));
                var data = objectSource.GetTileData(coords, 0);
                // Tiles are drawn centred on their cell, less the texture origin; move the anchor
                // texel onto the cell's ground point.
                var size = new Vector2I(v.W, v.H) * Texels;
                data.TextureOrigin = new Vector2I(v.Anchor[0], v.Anchor[1] - Footing) - size / 2;
                // Sort upright things by where they meet the ground.
                data.YSortOrigin = Footing;
                Block(data, kind);
            }
        }
        return set;
    }

    static void Block(TileData data, TileKind kind)
    {
        if (TileKinds.Blocker(kind) is not { } box) return;
        // Polygon points are relative to the cell's middle, in texels.
        var k = (float)Texels / TileKinds.Size;
        var half = Texels / 2f;
        data.AddCollisionPolygon(0);
        data.SetCollisionPolygonPoints(0, 0,
        [
            new Vector2(box.Left * k - half, box.Top * k - half), new Vector2(box.Right * k - half, box.Top * k - half),
            new Vector2(box.Right * k - half, box.Bottom * k - half), new Vector2(box.Left * k - half, box.Bottom * k - half),
        ]);
    }
}
