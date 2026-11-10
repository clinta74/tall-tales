using Godot;

namespace TallTales.Game;

/// <summary>A soft oval under a character's feet. Put it first among the character's children so it draws underneath.</summary>
public partial class Shadow : Node2D
{
    [Export] public float Radius { get; set; } = 6;

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.45f));
        DrawCircle(Vector2.Zero, Radius, new Color(0, 0, 0, 0.28f));
    }
}
