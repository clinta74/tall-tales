using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class PathFinderTests
{
    static MapLayout Map(params string[] rows) =>
        MapLayout.Parse($$"""{ "id": "m", "rows": [ {{string.Join(", ", rows.Select(r => $"\"{r}\""))}} ], "spawns": { "in": [0, 0] } }""");

    [Fact]
    public void Goes_round_a_wall()
    {
        var map = Map(
            ".......",
            "...W...",
            "...W...",
            "...W...",
            ".......");
        var path = PathFinder.Find(map, new GridPoint(1, 2), new GridPoint(5, 2))!;
        Assert.NotNull(path);
        Assert.Equal(new GridPoint(5, 2), path[^1]);
        Assert.All(path, p => Assert.True(PathFinder.CanStand(map, p)));
        Assert.Contains(path, p => p.Y is 0 or 4);
    }

    [Fact]
    public void Never_cuts_a_corner()
    {
        var map = Map(
            "..W",
            "...",
            "...");
        // From (1,0) to (2,1) diagonally would squeeze past the wall at (2,0).
        var path = PathFinder.Find(map, new GridPoint(1, 0), new GridPoint(2, 1))!;
        Assert.Equal([new GridPoint(1, 1), new GridPoint(2, 1)], path);
    }

    [Fact]
    public void Shut_in_means_no_way()
    {
        var map = Map(
            ".W...",
            "WW...",
            ".....");
        Assert.Null(PathFinder.Find(map, new GridPoint(0, 0), new GridPoint(4, 2)));
    }

    [Fact]
    public void Clicking_a_wall_goes_beside_it()
    {
        var map = Map(
            ".....",
            "..W..",
            ".....");
        var path = PathFinder.Find(map, new GridPoint(0, 1), new GridPoint(2, 1))!;
        Assert.Equal(new GridPoint(1, 1), path[^1]);
    }

    [Fact]
    public void Already_there_is_no_walk()
    {
        Assert.Empty(PathFinder.Find(Map("..."), new GridPoint(1, 0), new GridPoint(1, 0))!);
    }

    [Fact]
    public void Trees_and_rocks_are_in_the_way_but_flowers_arent()
    {
        var map = Map(".T*o.");
        Assert.False(PathFinder.CanStand(map, new GridPoint(1, 0)));
        Assert.True(PathFinder.CanStand(map, new GridPoint(2, 0)));
        Assert.False(PathFinder.CanStand(map, new GridPoint(3, 0)));
    }

    [Fact]
    public void Open_ground_smooths_to_a_straight_line()
    {
        var map = Map(
            "........",
            "........",
            "........",
            "........");
        var path = PathFinder.Find(map, new GridPoint(0, 0), new GridPoint(7, 3))!;
        Assert.Equal([new GridPoint(7, 3)], PathFinder.Smooth(map, new GridPoint(0, 0), path));
    }

    [Fact]
    public void Smoothing_keeps_the_corner_round_a_wall()
    {
        var map = Map(
            ".......",
            "...W...",
            "...W...",
            "...W...",
            ".......");
        var from = new GridPoint(1, 2);
        var smooth = PathFinder.Smooth(map, from, PathFinder.Find(map, from, new GridPoint(5, 2))!);
        Assert.True(smooth.Count >= 2);
        var at = from;
        foreach (var p in smooth)
        {
            Assert.True(PathFinder.Clear(map, at, p));
            at = p;
        }
    }
}
