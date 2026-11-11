using Godot;

namespace TallTales.Game;

/// <summary>A "!" over an enemy's head when it spots someone.</summary>
public partial class NoticeMark : Node2D
{
    double left;

    public override void _Ready()
    {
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
    }

    public override void _Draw()
    {
        var ink = new Color("20160e");
        var gold = new Color("ffd84a");
        DrawRect(new Rect2(-2, -9, 4, 7), ink);
        DrawRect(new Rect2(-2, -1, 4, 3), ink);
        DrawRect(new Rect2(-1, -8, 2, 5), gold);
        DrawRect(new Rect2(-1, 0, 2, 1), gold);
    }
}
