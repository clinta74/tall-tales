using Godot;

namespace TallTales.Game;

/// <summary>
/// Follows whichever party member the player is steering, kept inside the map. A map smaller than
/// the screen is centred rather than pinned to its top-left corner.
/// </summary>
public partial class PartyCamera : Camera2D
{
    /// <summary>Looks a little above the feet so the character sits in the middle of the screen, not their shoes.</summary>
    static readonly Vector2 Lift = new(0, -8);

    public Node2D? Target { get; set; }

    public override void _Ready()
    {
        // Follow on the physics tick, in step with the character; physics interpolation smooths
        // both between ticks, so the character doesn't shimmer against the camera on fast screens.
        ProcessCallback = Camera2DProcessCallback.Physics;
        // World art is drawn at two texels per world unit; this shows it one texel per pixel.
        Zoom = new Vector2(2, 2);
        PositionSmoothingEnabled = true;
        PositionSmoothingSpeed = 7;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (Target is not null) GlobalPosition = Target.GlobalPosition + Lift;
    }

    public void SetBounds(Rect2I bounds)
    {
        var view = GetViewportRect().Size / Zoom;
        (LimitLeft, LimitRight) = Fit(bounds.Position.X, bounds.End.X, view.X);
        (LimitTop, LimitBottom) = Fit(bounds.Position.Y, bounds.End.Y, view.Y);
    }

    /// <summary>Jumps straight to the target, for arriving on a new map.</summary>
    public void SnapToTarget()
    {
        if (Target is not null) GlobalPosition = Target.GlobalPosition + Lift;
        ResetSmoothing();
        ResetPhysicsInterpolation();
    }

    static (int Start, int End) Fit(int start, int end, float view)
    {
        var spare = view - (end - start);
        if (spare <= 0) return (start, end);
        var pad = Mathf.CeilToInt(spare / 2);
        return (start - pad, end + pad);
    }
}
