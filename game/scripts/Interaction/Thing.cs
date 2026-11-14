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

    /// <summary>A prop's picture from the sheet, for screens that draw props (the keelboat race), or null if there's none.</summary>
    public static AtlasTexture? Texture(string look) =>
        Props.TryGetValue(look, out var prop)
            ? new AtlasTexture { Atlas = GD.Load<Texture2D>(Sheet), Region = new Rect2(prop.Rect[0], prop.Rect[1], prop.Rect[2], prop.Rect[3]) }
            : null;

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
        if (Data.Heals > 0) AddChild(Glow.Light(new Color("a0f080"), 40, 0.35f));
    }

    const float HealReach = 36;
    double healTimer;

    /// <summary>A healing thing (an apple tree grown from Johnny's seed) gives HP back to anyone close, every second.</summary>
    public override void _PhysicsProcess(double delta)
    {
        if (Data.Heals <= 0 || (healTimer += delta) < 1) return;
        healTimer = 0;
        foreach (var member in GetParent().GetChildren().OfType<PartyMember>())
        {
            if (member.IsDown || member.GlobalPosition.DistanceTo(GlobalPosition) > HealReach || member.State.Hp >= member.State.MaxHp) continue;
            member.State.Hp += Data.Heals;
            DamageNumber.Spawn(GetParent(), member.GlobalPosition + new Vector2(0, -22), $"+{Data.Heals}", new Color("90e070"));
        }
    }
}
