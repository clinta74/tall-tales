using Godot;

namespace TallTales.Game;

/// <summary>A chest that shows open once its contents are taken.</summary>
public partial class Chest : FieldEntity
{
    static readonly Rect2 ClosedRegion = new(32, 0, 32, 32);
    static readonly Rect2 OpenRegion = new(64, 0, 32, 32);

    bool opened;

    public bool Opened
    {
        get => opened;
        set
        {
            opened = value;
            if (IsInsideTree()) GetNode<Sprite2D>("Sprite").RegionRect = opened ? OpenRegion : ClosedRegion;
        }
    }

    public override void _Ready() => Opened = opened;
}
