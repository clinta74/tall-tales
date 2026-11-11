using Godot;

namespace TallTales.Game;

/// <summary>A flat bar showing how full something is, drawn to the pixel.</summary>
public partial class StatBar : Control
{
    static readonly Color Empty = new("0c1024");

    float fraction = 1;

    Color fill = Colors.White;

    public Color Fill
    {
        get => fill;
        set
        {
            if (fill == value) return;
            fill = value;
            QueueRedraw();
        }
    }

    public float Fraction
    {
        get => fraction;
        set
        {
            value = Mathf.Clamp(value, 0, 1);
            if (Mathf.IsEqualApprox(value, fraction)) return;
            fraction = value;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Empty);
        var filled = Mathf.Round(Size.X * fraction);
        if (filled > 0) DrawRect(new Rect2(0, 0, filled, Size.Y), fill);
    }
}
