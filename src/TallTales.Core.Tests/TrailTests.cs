using System.Numerics;
using TallTales.Core.Party;

namespace TallTales.Core.Tests;

public class TrailTests
{
    static void AssertNear(Vector2 expected, Vector2 actual, float within = 0.01f) =>
        Assert.True(Vector2.Distance(expected, actual) < within, $"Expected {expected}, got {actual}.");

    static Trail Walk(Trail trail, Vector2 from, Vector2 to, float stride = 1)
    {
        var steps = (int)MathF.Ceiling(Vector2.Distance(from, to) / stride);
        for (var i = 1; i <= steps; i++) trail.Record(Vector2.Lerp(from, to, (float)i / steps));
        return trail;
    }

    [Fact]
    public void A_fresh_trail_has_everyone_on_the_leader()
    {
        var trail = new Trail();
        trail.Reset([new Vector2(5, 5)]);

        AssertNear(new Vector2(5, 5), trail.PointBehind(0));
        AssertNear(new Vector2(5, 5), trail.PointBehind(40));
        Assert.Equal(0, trail.Length);
    }

    [Fact]
    public void Points_behind_are_measured_along_the_path_round_corners()
    {
        var trail = new Trail(step: 2);
        trail.Reset([Vector2.Zero]);
        Walk(trail, Vector2.Zero, new Vector2(20, 0));
        Walk(trail, new Vector2(20, 0), new Vector2(20, 20));

        AssertNear(new Vector2(20, 20), trail.PointBehind(0));
        AssertNear(new Vector2(20, 10), trail.PointBehind(10));
        // 25 back along the path is round the corner, not 25 back in a straight line. Breadcrumbs
        // trim the corner a little, by less than a step.
        AssertNear(new Vector2(15, 0), trail.PointBehind(25), within: trail.Step);
        AssertNear(Vector2.Zero, trail.PointBehind(500));
    }

    [Fact]
    public void Breadcrumbs_are_dropped_a_step_apart()
    {
        var trail = new Trail(step: 4);
        trail.Reset([Vector2.Zero]);
        Walk(trail, Vector2.Zero, new Vector2(20, 0), stride: 0.5f);

        var points = trail.Points.ToList();
        Assert.InRange(points.Count, 5, 7);
        for (var i = 1; i < points.Count - 1; i++) Assert.True(Vector2.Distance(points[i - 1], points[i]) >= 4);
    }

    [Fact]
    public void Standing_still_adds_nothing()
    {
        var trail = new Trail();
        trail.Reset([Vector2.Zero, new Vector2(10, 0)]);
        var count = trail.Points.Count();

        for (var i = 0; i < 100; i++) trail.Record(new Vector2(10, 0));

        Assert.True(trail.Points.Count() <= count + 1);
        AssertNear(new Vector2(4, 0), trail.PointBehind(6));
    }

    [Fact]
    public void Old_path_is_forgotten_but_enough_is_kept()
    {
        var trail = new Trail(step: 2, maxLength: 50);
        trail.Reset([Vector2.Zero]);
        Walk(trail, Vector2.Zero, new Vector2(300, 0));

        Assert.InRange(trail.Length, 50, 54);
        AssertNear(new Vector2(260, 0), trail.PointBehind(40));
    }

    [Fact]
    public void Reset_lays_the_path_through_where_followers_stand()
    {
        var trail = new Trail();
        // Last follower, first follower, then the new leader.
        trail.Reset([new Vector2(0, 0), new Vector2(0, 18), new Vector2(18, 18)]);

        AssertNear(new Vector2(18, 18), trail.Head);
        AssertNear(new Vector2(0, 18), trail.PointBehind(18));
        AssertNear(new Vector2(0, 0), trail.PointBehind(36));
        Assert.Throws<ArgumentException>(() => trail.Reset([]));
    }
}
