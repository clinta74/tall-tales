using Godot;

namespace TallTales.Game;

/// <summary>A small bobbing arrow over a character's head, shown briefly when the player takes control of them.</summary>
public partial class LeaderMarker : Node2D
{
    double left;

    public override void _Ready()
    {
        // Above everything on the map, including tree canopies in front of the character.
        ZIndex = 10;
        Visible = false;
    }

    public void Flash(double seconds)
    {
        left = seconds;
        Visible = true;
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        left -= delta;
        if (left <= 0) Visible = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var bob = Mathf.Round(Mathf.Sin((float)Time.GetTicksMsec() / 120f) * 1.5f);
        Vector2[] arrow = [new(-4, bob - 3), new(4, bob - 3), new(0, bob + 2)];
        DrawColoredPolygon(arrow, new Color("2a1a0e"));
        Vector2[] inner = [new(-2.5f, bob - 2), new(2.5f, bob - 2), new(0, bob + 0.5f)];
        DrawColoredPolygon(inner, Ui.Accent);
    }
}
