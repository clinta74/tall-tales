using System.Text.Json;
using Godot;

namespace TallTales.Game;

/// <summary>
/// A prop the party can look at (a poster, a cage, Gran's notebook on her table), drawn from the
/// props sheet by its look. The art tool writes each prop's rectangle and anchor (the texel that
/// stands on the ground) into <c>props.json</c> beside the sheet.
/// </summary>
public partial class Thing : FieldEntity
{
    const string Sheet = "res://assets/sprites/props/props.png";

    sealed record Prop(int[] Rect, int[] Anchor);

    static Dictionary<string, Prop>? props;

    static Dictionary<string, Prop> Props => props ??=
        JsonSerializer.Deserialize<Dictionary<string, Prop>>(Godot.FileAccess.GetFileAsString(Sheet.Replace(".png", ".json")),
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

    /// <summary>Whether the props sheet has a prop by this name.</summary>
    public static bool Has(string look) => Props.ContainsKey(look);

    public override void _Ready()
    {
        CollisionLayer = PhysicsLayers.Props;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Position = new Vector2(0, -4), Shape = new RectangleShape2D { Size = new Vector2(14, 8) } });
        if (Data.Look is not { } look || !Props.TryGetValue(look, out var prop))
        {
            GD.PushError($"No prop '{Data.Look}' on the props sheet for '{Data.Id}'.");
            return;
        }
        AddChild(new Sprite2D
        {
            Name = "Sprite",
            Texture = GD.Load<Texture2D>(Sheet),
            Centered = false,
            Scale = new Vector2(0.5f, 0.5f),
            Offset = new Vector2(-prop.Anchor[0], -prop.Anchor[1]),
            RegionEnabled = true,
            RegionRect = new Rect2(prop.Rect[0], prop.Rect[1], prop.Rect[2], prop.Rect[3]),
        });
    }
}
