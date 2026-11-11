namespace TallTales.Core.Movement;

/// <summary>The four directions a character's sprite can face.</summary>
public enum Facing { Down, Up, Left, Right }

public static class FacingRules
{
    /// <summary>
    /// The facing for a movement direction. Movement is 8-way but sprites face 4 ways, so on a
    /// diagonal the character keeps facing whichever of the two directions it already faced. Walking
    /// up-right after walking up stays facing up instead of flicking between the two.
    /// </summary>
    public static Facing FromMovement(float x, float y, Facing current)
    {
        const float deadZone = 0.01f;
        var ax = Math.Abs(x);
        var ay = Math.Abs(y);
        if (ax < deadZone && ay < deadZone) return current;

        var horizontal = x < 0 ? Facing.Left : Facing.Right;
        var vertical = y < 0 ? Facing.Up : Facing.Down;
        if (ax < deadZone) return vertical;
        if (ay < deadZone) return horizontal;

        // A diagonal, or near enough that it shouldn't win either way: keep a facing that is still part of it.
        if (Math.Abs(ax - ay) < 0.25f * Math.Max(ax, ay))
            return current == horizontal || current == vertical ? current : horizontal;
        return ax > ay ? horizontal : vertical;
    }

    /// <summary>The facing that points most nearly along a direction, for turning to face something.</summary>
    public static Facing Toward(float x, float y) =>
        Math.Abs(x) >= Math.Abs(y) ? (x < 0 ? Facing.Left : Facing.Right) : (y < 0 ? Facing.Up : Facing.Down);

    /// <summary>One grid step in the direction faced, with y growing downwards.</summary>
    public static (int X, int Y) Step(this Facing facing) => facing switch
    {
        Facing.Up => (0, -1),
        Facing.Down => (0, 1),
        Facing.Left => (-1, 0),
        _ => (1, 0),
    };
}
