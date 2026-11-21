using System.Text.Json;
using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// The decorations sheet (<c>tools/BlenderArt/tallart/decor.py</c>): small pictures laid over a map,
/// flat ones on the ground and standing ones sorted with the characters, none of them in anyone's way.
/// </summary>
public static class DecorArt
{
    const string Sheet = "res://assets/sprites/decor/decor.png";

    sealed record Piece(int[] Rect, int[] Anchor, bool Flat);

    static Dictionary<string, Piece>? pieces;
    static Texture2D? texture;
    static readonly HashSet<string> warned = [];

    static Dictionary<string, Piece> Pieces => pieces ??=
        JsonSerializer.Deserialize<Dictionary<string, Piece>>(Godot.FileAccess.GetFileAsString(Sheet.Replace(".png", ".json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

    /// <summary>A decoration's sprite standing on its spot, and whether it lies flat; null if the sheet hasn't got it.</summary>
    public static (Sprite2D Sprite, bool Flat)? Make(DecorSpot spot)
    {
        if (!Pieces.TryGetValue(spot.Look, out var piece))
        {
            if (warned.Add(spot.Look)) GD.PushError($"No decoration '{spot.Look}' on the decorations sheet.");
            return null;
        }
        texture ??= GD.Load<Texture2D>(Sheet);
        var sprite = new Sprite2D
        {
            Texture = texture,
            Centered = false,
            Scale = new Vector2(0.5f, 0.5f),
            Offset = new Vector2(-piece.Anchor[0], -piece.Anchor[1]),
            RegionEnabled = true,
            RegionRect = new Rect2(piece.Rect[0], piece.Rect[1], piece.Rect[2], piece.Rect[3]),
            Position = new Vector2(spot.X * FieldMap.Tile, spot.Y * FieldMap.Tile),
        };
        return (sprite, piece.Flat);
    }
}
