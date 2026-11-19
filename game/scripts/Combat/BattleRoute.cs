using Godot;

namespace TallTales.Game;

/// <summary>
/// Where someone's walking to in a battle, and the way there round anything in the way (the map's
/// own path-finding, as for click-to-walk). Someone held up (by another body, say) for a while is
/// counted as there, so a turn never waits on them for ever.
/// </summary>
public sealed class BattleRoute
{
    const float Reached = 3;
    const double GiveUp = 0.6;

    readonly List<Vector2> points = [];
    Vector2 lastSpot;
    double stuck;

    public Vector2? Goal { get; private set; }

    /// <summary>Heads for <paramref name="goal"/> (null to stand), finding a way there from <paramref name="from"/>.</summary>
    public void Set(Vector2? goal, Vector2 from, FieldMap? field)
    {
        Goal = goal;
        points.Clear();
        stuck = 0;
        lastSpot = from;
        if (goal is not { } g) return;
        var path = field?.Path(from, g) ?? [];
        points.AddRange(path.Count > 0 ? path : [g]);
    }

    /// <summary>There (or as near as it's going to get), or not going anywhere.</summary>
    public bool Done => Goal is null || points.Count == 0;

    /// <summary>The next point to walk to from <paramref name="at"/>, or null once there.</summary>
    public Vector2? Next(Vector2 at, double delta)
    {
        while (points.Count > 0 && at.DistanceTo(points[0]) < Reached) points.RemoveAt(0);
        if (points.Count == 0) return null;
        stuck = at.DistanceTo(lastSpot) < 0.3f ? stuck + delta : 0;
        lastSpot = at;
        if (stuck > GiveUp)
        {
            points.Clear();
            return null;
        }
        return points[0];
    }
}
