using Godot;

namespace TallTales.Game;

/// <summary>A quick ring on the ground where the mouse sent the leader: pale to walk, red to attack, gold to talk.</summary>
public partial class ClickMark : Node2D
{
    public enum Kind { Walk, Attack, Talk }

    const double Life = 0.4;
    double age;
    Color colour;

    public static void Show(Node? parent, Vector2 at, Kind kind)
    {
        if (parent is null) return;
        var mark = new ClickMark
        {
            Position = at,
            ZIndex = 5,
            colour = kind switch
            {
                Kind.Attack => new Color("f06a5a"),
                Kind.Talk => Ui.Accent,
                _ => new Color(1, 1, 1, 0.85f),
            },
        };
        parent.AddChild(mark);
    }

    public override void _Process(double delta)
    {
        age += delta;
        if (age >= Life) QueueFree();
        else QueueRedraw();
    }

    public override void _Draw()
    {
        var k = (float)(age / Life);
        var c = new Color(colour, colour.A * (1 - k));
        DrawArc(Vector2.Zero, 3 + 7 * (1 - k), 0, Mathf.Tau, 16, c, 1);
    }
}
