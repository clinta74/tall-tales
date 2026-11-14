using System.Text.Json;
using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// Pictures of whole buildings, rendered by the art tool for each building shape it finds in the
/// maps (<c>assets/sprites/buildings</c>, with each picture's anchor in <c>buildings.json</c>). A
/// building with a picture is drawn as one y-sorted sprite standing on ground, with a solid block
/// for its footprint; one without falls back to roof and wall tiles.
/// </summary>
public static class BuildingArt
{
    const string Dir = "res://assets/sprites/buildings";

    sealed record Entry(int[] Anchor);

    static Dictionary<string, Entry>? manifest;

    static Dictionary<string, Entry> Manifest => manifest ??= Godot.FileAccess.FileExists($"{Dir}/buildings.json")
        ? JsonSerializer.Deserialize<Dictionary<string, Entry>>(Godot.FileAccess.GetFileAsString($"{Dir}/buildings.json"),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new()
        : new();

    public static bool Has(Building building) => Manifest.ContainsKey(building.ArtName);

    /// <summary>The building's picture, standing at the middle of its front wall's foot.</summary>
    public static Sprite2D Sprite(Building building)
    {
        var anchor = Manifest[building.ArtName].Anchor;
        const int tile = TileKinds.Size;
        return new Sprite2D
        {
            Name = building.ArtName,
            Texture = GD.Load<Texture2D>($"{Dir}/{building.ArtName}.png"),
            Centered = false,
            Scale = Vector2.One * FieldTileSet.LayerScale,
            Offset = new Vector2(-anchor[0], -anchor[1]),
            Position = new Vector2((building.At.X + building.Width / 2f) * tile, (building.At.Y + building.Height) * tile),
        };
    }

    /// <summary>A solid block over the building's footprint.</summary>
    public static StaticBody2D Body(Building building)
    {
        const int tile = TileKinds.Size;
        var size = new Vector2(building.Width, building.Height) * tile;
        var body = new StaticBody2D { Name = $"{building.ArtName}_body", CollisionLayer = PhysicsLayers.World, CollisionMask = 0 };
        body.Position = new Vector2(building.At.X, building.At.Y) * tile + size / 2;
        body.AddChild(new CollisionShape2D { Shape = new RectangleShape2D { Size = size } });
        return body;
    }
}
