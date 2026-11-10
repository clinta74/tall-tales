using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// The tileset for field maps, built from the atlas at <c>assets/tilesets/field.png</c> (one column
/// per <see cref="TileKind"/>) with each solid tile's collision taken from <see cref="TileKinds.Blocker"/>.
/// </summary>
public static class FieldTileSet
{
    public const string AtlasPath = "res://assets/tilesets/field.png";
    public const int SourceId = 0;

    static TileSet? cached;

    public static TileSet Get() => cached ??= Create(GD.Load<Texture2D>(AtlasPath));

    public static Vector2I AtlasCoords(TileKind kind) => new((int)kind, 0);

    static TileSet Create(Texture2D atlasTexture)
    {
        var size = TileKinds.Size;
        var set = new TileSet { TileSize = new Vector2I(size, size) };
        set.AddPhysicsLayer();
        set.SetPhysicsLayerCollisionLayer(0, PhysicsLayers.World);
        set.SetPhysicsLayerCollisionMask(0, 0);

        var atlas = new TileSetAtlasSource { Texture = atlasTexture, TextureRegionSize = new Vector2I(size, size) };
        set.AddSource(atlas, SourceId);

        foreach (var kind in Enum.GetValues<TileKind>())
        {
            var coords = AtlasCoords(kind);
            atlas.CreateTile(coords);
            var data = atlas.GetTileData(coords, 0);

            // Sort upright things by the bottom of their cell, where they meet the ground.
            if (TileKinds.IsObject(kind)) data.YSortOrigin = size / 2;

            if (TileKinds.Blocker(kind) is { } box)
            {
                // Polygon points are relative to the tile's centre.
                var half = size / 2f;
                data.AddCollisionPolygon(0);
                data.SetCollisionPolygonPoints(0, 0,
                [
                    new Vector2(box.Left - half, box.Top - half), new Vector2(box.Right - half, box.Top - half),
                    new Vector2(box.Right - half, box.Bottom - half), new Vector2(box.Left - half, box.Bottom - half),
                ]);
            }
        }
        return set;
    }
}
