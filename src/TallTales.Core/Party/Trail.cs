using System.Numerics;

namespace TallTales.Core.Party;

/// <summary>
/// The path the leader has walked, as breadcrumbs dropped every <see cref="Step"/> pixels, so
/// followers can stand a set distance back along it. Measuring along the path rather than in a
/// straight line means followers go round corners the way the leader did instead of cutting them.
/// </summary>
public sealed class Trail
{
    /// <summary>How far the leader moves before another breadcrumb is dropped.</summary>
    public float Step { get; }

    /// <summary>How much path is kept; anything further back is forgotten.</summary>
    public float MaxLength { get; }

    /// <summary>Breadcrumbs, oldest first. The leader's current spot is <see cref="Head"/>, which the newest may sit on.</summary>
    readonly List<Vector2> crumbs = new();

    public Vector2 Head { get; private set; }

    public Trail(float step = 2, float maxLength = 160)
    {
        if (step <= 0) throw new ArgumentOutOfRangeException(nameof(step));
        if (maxLength < step) throw new ArgumentOutOfRangeException(nameof(maxLength));
        Step = step;
        MaxLength = maxLength;
    }

    /// <summary>The whole path, oldest point first, ending at <see cref="Head"/>.</summary>
    public IEnumerable<Vector2> Points => crumbs.Append(Head);

    /// <summary>Total length of the path, in pixels.</summary>
    public float Length => Measure(crumbs, Head);

    /// <summary>
    /// Starts over from a path, oldest point first, with the last point as the leader's spot.
    /// A single point means everyone starts stacked on the leader.
    /// </summary>
    public void Reset(IEnumerable<Vector2> path)
    {
        crumbs.Clear();
        var points = path.ToList();
        if (points.Count == 0) throw new ArgumentException("A trail needs at least one point.", nameof(path));
        Head = points[^1];
        // The head stays a breadcrumb too, so the start of the path is kept once the leader moves off.
        crumbs.AddRange(points);
        Trim();
    }

    /// <summary>Moves the head to the leader's new spot, dropping a breadcrumb once they've gone far enough.</summary>
    public void Record(Vector2 leader)
    {
        Head = leader;
        if (crumbs.Count == 0 || Vector2.Distance(crumbs[^1], leader) >= Step) crumbs.Add(leader);
        Trim();
    }

    /// <summary>
    /// The point <paramref name="distance"/> pixels back along the path from the leader. Past the
    /// oldest breadcrumb, the oldest breadcrumb.
    /// </summary>
    public Vector2 PointBehind(float distance)
    {
        var ahead = Head;
        var left = Math.Max(0, distance);
        for (var i = crumbs.Count - 1; i >= 0; i--)
        {
            var behind = crumbs[i];
            var length = Vector2.Distance(ahead, behind);
            if (length >= left) return length == 0 ? ahead : Vector2.Lerp(ahead, behind, left / length);
            left -= length;
            ahead = behind;
        }
        return ahead;
    }

    /// <summary>Forgets the oldest breadcrumbs while what's left is still at least <see cref="MaxLength"/> long.</summary>
    void Trim()
    {
        while (crumbs.Count > 1 && Measure(crumbs.Skip(1), Head) >= MaxLength) crumbs.RemoveAt(0);
    }

    static float Measure(IEnumerable<Vector2> points, Vector2 head)
    {
        var total = 0f;
        Vector2? previous = null;
        foreach (var p in points.Append(head))
        {
            if (previous is { } q) total += Vector2.Distance(q, p);
            previous = p;
        }
        return total;
    }
}
