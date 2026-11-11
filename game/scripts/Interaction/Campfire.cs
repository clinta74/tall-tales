using Godot;

namespace TallTales.Game;

/// <summary>A campfire the party can rest at: everyone back on their feet at full strength.</summary>
public partial class Campfire : FieldEntity
{
    Sprite2D sprite = null!;

    public override void _Ready() => sprite = GetNode<Sprite2D>("Sprite");

    public override void _Process(double delta)
    {
        // A slow, uneven flicker.
        var t = Time.GetTicksMsec() / 1000f;
        var glow = 0.92f + 0.08f * Mathf.Sin(t * 9) * Mathf.Sin(t * 3.7f + 1);
        sprite.SelfModulate = new Color(glow, glow, glow);
    }
}
