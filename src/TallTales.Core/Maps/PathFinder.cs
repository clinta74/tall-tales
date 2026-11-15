namespace TallTales.Core.Maps;

/// <summary>
/// Finds a way across a map for click-to-move: A* over the cells you can stand on, in eight
/// directions but never cutting a corner past something solid, then smoothed so the party walks
/// straight wherever it can see straight.
/// </summary>
public static class PathFinder
{
    const int Straight = 10, Diagonal = 14;

    /// <summary>Whether a character can stand on a cell: walkable ground with nothing solid on it.</summary>
    public static bool CanStand(MapLayout map, GridPoint p)
    {
        if (!map.InBounds(p)) return false;
        var cell = map.CellAt(p);
        return TileKinds.IsWalkable(cell.Ground) && (cell.Object is not { } obj || TileKinds.IsWalkable(obj));
    }

    /// <summary>
    /// The cells to walk through from <paramref name="from"/> to <paramref name="to"/>, not counting
    /// the start; empty when already there, null when there's no way. A goal you can't stand on
    /// (a wall, a tree) is swapped for the nearest cell beside it you can.
    /// </summary>
    /// <param name="limit">How many cells to look at before giving up.</param>
    public static IReadOnlyList<GridPoint>? Find(MapLayout map, GridPoint from, GridPoint to, int limit = 6000)
    {
        if (!CanStand(map, to))
        {
            if (Nearest(map, to, from) is not { } near) return null;
            to = near;
        }
        if (from == to) return [];

        var open = new PriorityQueue<GridPoint, int>();
        var cost = new Dictionary<GridPoint, int> { [from] = 0 };
        var came = new Dictionary<GridPoint, GridPoint>();
        open.Enqueue(from, Guess(from, to));
        var looked = 0;
        while (open.TryDequeue(out var at, out _))
        {
            if (at == to) return Walk(came, from, to);
            if (++looked > limit) return null;
            foreach (var (next, step) in Neighbours(map, at))
            {
                var total = cost[at] + step;
                if (cost.TryGetValue(next, out var known) && known <= total) continue;
                cost[next] = total;
                came[next] = at;
                open.Enqueue(next, total + Guess(next, to));
            }
        }
        return null;
    }

    /// <summary>
    /// Drops the corners a walker doesn't need: keeps a cell only where the way from the last kept
    /// one to the cell after it isn't clear. The result still ends at the goal.
    /// </summary>
    public static IReadOnlyList<GridPoint> Smooth(MapLayout map, GridPoint from, IReadOnlyList<GridPoint> path)
    {
        if (path.Count < 2) return path;
        var kept = new List<GridPoint>();
        var anchor = from;
        for (var i = 0; i < path.Count - 1; i++)
        {
            if (Clear(map, anchor, path[i + 1])) continue;
            kept.Add(path[i]);
            anchor = path[i];
        }
        kept.Add(path[^1]);
        return kept;
    }

    /// <summary>Whether a straight walk between two cell centres stays on cells you can stand on, with a body's width to spare.</summary>
    public static bool Clear(MapLayout map, GridPoint a, GridPoint b)
    {
        float ax = a.X + 0.5f, ay = a.Y + 0.5f, bx = b.X + 0.5f, by = b.Y + 0.5f;
        var steps = (int)MathF.Ceiling(MathF.Max(MathF.Abs(bx - ax), MathF.Abs(by - ay)) * 4) + 1;
        for (var i = 0; i <= steps; i++)
        {
            var t = (float)i / steps;
            float x = ax + (bx - ax) * t, y = ay + (by - ay) * t;
            foreach (var (ox, oy) in new[] { (-0.3f, -0.3f), (0.3f, -0.3f), (-0.3f, 0.3f), (0.3f, 0.3f) })
                if (!CanStand(map, new GridPoint((int)MathF.Floor(x + ox), (int)MathF.Floor(y + oy)))) return false;
        }
        return true;
    }

    /// <summary>The cell nearest <paramref name="goal"/> (within a few) that you can stand on, closer to <paramref name="from"/> between equals.</summary>
    static GridPoint? Nearest(MapLayout map, GridPoint goal, GridPoint from)
    {
        GridPoint? best = null;
        var bestScore = int.MaxValue;
        for (var r = 1; r <= 3 && best is null; r++)
            for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    var p = new GridPoint(goal.X + dx, goal.Y + dy);
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r || !CanStand(map, p)) continue;
                    var score = (dx * dx + dy * dy) * 100 + Guess(p, from);
                    if (score < bestScore) (best, bestScore) = (p, score);
                }
        return best;
    }

    static IEnumerable<(GridPoint, int)> Neighbours(MapLayout map, GridPoint p)
    {
        for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0) continue;
                var n = new GridPoint(p.X + dx, p.Y + dy);
                if (!CanStand(map, n)) continue;
                // A diagonal step needs both of the cells it passes between.
                if (dx != 0 && dy != 0 && (!CanStand(map, new GridPoint(p.X + dx, p.Y)) || !CanStand(map, new GridPoint(p.X, p.Y + dy)))) continue;
                yield return (n, dx != 0 && dy != 0 ? Diagonal : Straight);
            }
    }

    static int Guess(GridPoint a, GridPoint b)
    {
        int dx = Math.Abs(a.X - b.X), dy = Math.Abs(a.Y - b.Y);
        return Straight * Math.Max(dx, dy) + (Diagonal - Straight) * Math.Min(dx, dy);
    }

    static List<GridPoint> Walk(Dictionary<GridPoint, GridPoint> came, GridPoint from, GridPoint to)
    {
        var path = new List<GridPoint>();
        for (var at = to; at != from; at = came[at]) path.Add(at);
        path.Reverse();
        return path;
    }
}
