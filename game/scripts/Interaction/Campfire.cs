using Godot;

namespace TallTales.Game;

/// <summary>A campfire the party can rest at: everyone back on their feet at full strength.</summary>
public partial class Campfire : FieldEntity
{
    Sprite2D sprite = null!;
    PointLight2D light = null!;

    public override void _Ready()
    {
        sprite = GetNode<Sprite2D>("Sprite");
        light = Glow.Light(new Color(1f, 0.62f, 0.3f), 70, 0.5f);
        light.Position = new Vector2(0, -8);
        AddChild(light);
    }

    public override void _Process(double delta)
    {
        // A slow, uneven flicker.
        var t = Time.GetTicksMsec() / 1000f;
        var glow = 0.92f + 0.08f * Mathf.Sin(t * 9) * Mathf.Sin(t * 3.7f + 1);
        sprite.SelfModulate = new Color(glow, glow, glow);
        light.Energy = 0.5f * glow;
        light.TextureScale = 140f / 128f * (0.97f + 0.03f * Mathf.Sin(t * 6.1f));
    }
}
