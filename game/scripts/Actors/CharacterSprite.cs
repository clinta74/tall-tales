using Godot;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>
/// Plays a character sheet: 4 walk frames across (stand, step, stand, other step) by 4 facings
/// down, in <see cref="Facing"/> order, each 16x24 with the feet at the node's origin.
/// </summary>
public partial class CharacterSprite : AnimatedSprite2D
{
    const int FrameWidth = 16, FrameHeight = 24, Frames = 4;
    const float WalkFps = 8;

    public static string SheetPath(string look) => $"res://assets/sprites/characters/{look}.png";

    Texture2D? sheet;

    [Export]
    public Texture2D? Sheet
    {
        get => sheet;
        set
        {
            sheet = value;
            if (IsInsideTree()) Rebuild();
        }
    }

    public Facing Facing { get; private set; } = Facing.Down;

    public override void _Ready()
    {
        Centered = false;
        Offset = new Vector2(-FrameWidth / 2, -(FrameHeight - 2));
        Rebuild();
    }

    /// <summary>Faces a direction, walking or standing.</summary>
    public void Pose(Facing facing, bool walking)
    {
        Facing = facing;
        var animation = AnimationName(facing, walking);
        if (SpriteFrames is not null && Animation != animation) Play(animation);
    }

    void Rebuild()
    {
        if (sheet is null) return;
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        foreach (var facing in Enum.GetValues<Facing>())
        {
            var row = (int)facing;
            var idle = AnimationName(facing, walking: false);
            frames.AddAnimation(idle);
            frames.AddFrame(idle, Cell(0, row));

            var walk = AnimationName(facing, walking: true);
            frames.AddAnimation(walk);
            frames.SetAnimationSpeed(walk, WalkFps);
            for (var column = 0; column < Frames; column++) frames.AddFrame(walk, Cell(column, row));
        }
        SpriteFrames = frames;
        Animation = "";
        Pose(Facing, walking: false);
    }

    AtlasTexture Cell(int column, int row) =>
        new() { Atlas = sheet, Region = new Rect2(column * FrameWidth, row * FrameHeight, FrameWidth, FrameHeight) };

    static StringName AnimationName(Facing facing, bool walking) => $"{(walking ? "walk" : "idle")}_{facing.ToString().ToLowerInvariant()}";
}
