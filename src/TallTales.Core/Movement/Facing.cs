namespace TallTales.Core.Movement;

/// <summary>
/// The eight directions a character can face. The first four are the old cardinal facings, in the
/// order sprite sheets have always had them; the diagonals come after, so sheets with only four
/// facings still line up.
/// </summary>
public enum Facing { Down, Up, Left, Right, DownLeft, DownRight, UpLeft, UpRight }

public static class FacingRules
{
    const float DeadZone = 0.01f;

    /// <summary>
    /// How far (in degrees) a movement can stray from the way a character faces before they turn.
    /// A little more than half the 45° between facings, so walking right along the line between two
    /// doesn't flick back and forth.
    /// </summary>
    const float Hold = 30;

    static readonly Facing[] All = Enum.GetValues<Facing>();

    /// <summary>
    /// The facing for a movement direction: the nearest of the eight, unless the one already faced
    /// is still near enough, so a character doesn't flicker between two on a line between them.
    /// </summary>
    public static Facing FromMovement(float x, float y, Facing current)
    {
        if (Math.Abs(x) < DeadZone && Math.Abs(y) < DeadZone) return current;
        if (AngleBetween(x, y, current) <= Hold) return current;
        return Toward(x, y);
    }

    /// <summary>The facing that points most nearly along a direction, for turning to face something.</summary>
    public static Facing Toward(float x, float y) =>
        Math.Abs(x) < DeadZone && Math.Abs(y) < DeadZone ? Facing.Down : All.MinBy(f => AngleBetween(x, y, f));

    /// <summary>One grid step in the direction faced, with y growing downwards (a diagonal steps both ways).</summary>
    public static (int X, int Y) Step(this Facing facing) => facing switch
    {
        Facing.Up => (0, -1),
        Facing.Down => (0, 1),
        Facing.Left => (-1, 0),
        Facing.Right => (1, 0),
        Facing.DownLeft => (-1, 1),
        Facing.DownRight => (1, 1),
        Facing.UpLeft => (-1, -1),
        _ => (1, -1),
    };

    /// <summary>The direction faced as a unit vector, with y growing downwards.</summary>
    public static (float X, float Y) Direction(this Facing facing)
    {
        var (x, y) = facing.Step();
        var length = MathF.Sqrt(x * x + y * y);
        return (x / length, y / length);
    }

    /// <summary>The nearest of the four cardinal facings: on a diagonal, the side-on one (left or right).</summary>
    public static Facing Cardinal(this Facing facing) => facing switch
    {
        Facing.DownLeft or Facing.UpLeft => Facing.Left,
        Facing.DownRight or Facing.UpRight => Facing.Right,
        _ => facing,
    };

    static float AngleBetween(float x, float y, Facing facing)
    {
        var (fx, fy) = facing.Direction();
        var length = MathF.Sqrt(x * x + y * y);
        var dot = Math.Clamp((x * fx + y * fy) / length, -1f, 1f);
        return MathF.Acos(dot) * 180 / MathF.PI;
    }
}
