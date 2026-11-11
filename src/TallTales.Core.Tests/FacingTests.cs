using TallTales.Core.Movement;

namespace TallTales.Core.Tests;

public class FacingTests
{
    [Theory]
    [InlineData(5, 1, Facing.Right)]
    [InlineData(-5, 4, Facing.Left)]
    [InlineData(1, -5, Facing.Up)]
    [InlineData(-2, 3, Facing.Down)]
    [InlineData(3, 3, Facing.Right)]
    public void Toward_picks_the_axis_the_direction_mostly_runs_along(float x, float y, Facing expected) =>
        Assert.Equal(expected, FacingRules.Toward(x, y));

    [Theory]
    [InlineData(0f, -1f, Facing.Up)]
    [InlineData(0f, 1f, Facing.Down)]
    [InlineData(-1f, 0f, Facing.Left)]
    [InlineData(1f, 0f, Facing.Right)]
    [InlineData(0.9f, -0.3f, Facing.Right)]
    [InlineData(0.2f, 0.95f, Facing.Down)]
    public void Straight_and_mostly_straight_movement_faces_that_way(float x, float y, Facing expected) =>
        Assert.Equal(expected, FacingRules.FromMovement(x, y, Facing.Left));

    [Fact]
    public void Standing_still_keeps_the_facing() =>
        Assert.Equal(Facing.Up, FacingRules.FromMovement(0, 0, Facing.Up));

    [Theory]
    [InlineData(Facing.Up, Facing.Up)]
    [InlineData(Facing.Right, Facing.Right)]
    [InlineData(Facing.Down, Facing.Right)]
    [InlineData(Facing.Left, Facing.Right)]
    public void A_diagonal_keeps_a_facing_that_is_part_of_it(Facing current, Facing expected) =>
        Assert.Equal(expected, FacingRules.FromMovement(0.707f, -0.707f, current));

    [Fact]
    public void Step_points_the_way_faced()
    {
        Assert.Equal((0, -1), Facing.Up.Step());
        Assert.Equal((0, 1), Facing.Down.Step());
        Assert.Equal((-1, 0), Facing.Left.Step());
        Assert.Equal((1, 0), Facing.Right.Step());
    }
}
