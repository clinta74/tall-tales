using TallTales.Core.Movement;

namespace TallTales.Core.Tests;

public class FacingTests
{
    [Theory]
    [InlineData(5, 1, Facing.Right)]
    [InlineData(-5, 1, Facing.Left)]
    [InlineData(1, -5, Facing.Up)]
    [InlineData(-1, 4, Facing.Down)]
    [InlineData(3, 3, Facing.DownRight)]
    [InlineData(-3, -3, Facing.UpLeft)]
    [InlineData(-4, 3, Facing.DownLeft)]
    [InlineData(2, -3, Facing.UpRight)]
    public void Toward_picks_the_nearest_of_eight(float x, float y, Facing expected) =>
        Assert.Equal(expected, FacingRules.Toward(x, y));

    [Theory]
    [InlineData(0f, -1f, Facing.Up)]
    [InlineData(0f, 1f, Facing.Down)]
    [InlineData(1f, 0f, Facing.Right)]
    [InlineData(0.707f, -0.707f, Facing.UpRight)]
    [InlineData(-0.707f, 0.707f, Facing.DownLeft)]
    [InlineData(0.2f, 0.95f, Facing.Down)]
    public void Movement_faces_the_way_it_goes(float x, float y, Facing expected) =>
        Assert.Equal(expected, FacingRules.FromMovement(x, y, Facing.Left));

    [Fact]
    public void Standing_still_keeps_the_facing() =>
        Assert.Equal(Facing.UpRight, FacingRules.FromMovement(0, 0, Facing.UpRight));

    [Fact]
    public void Walking_near_the_line_between_two_facings_doesnt_flicker()
    {
        // 25° off straight right: right if you were facing right, down-right if you were facing that.
        var (x, y) = (MathF.Cos(25 * MathF.PI / 180), MathF.Sin(25 * MathF.PI / 180));
        Assert.Equal(Facing.Right, FacingRules.FromMovement(x, y, Facing.Right));
        Assert.Equal(Facing.DownRight, FacingRules.FromMovement(x, y, Facing.DownRight));
        // From somewhere else it picks the nearest.
        Assert.Equal(Facing.DownRight, FacingRules.FromMovement(x, y, Facing.Up));
    }

    [Fact]
    public void Step_and_direction_point_the_way_faced()
    {
        Assert.Equal((0, -1), Facing.Up.Step());
        Assert.Equal((-1, 1), Facing.DownLeft.Step());
        var (x, y) = Facing.UpRight.Direction();
        Assert.Equal(1, x * x + y * y, 3);
        Assert.True(x > 0 && y < 0);
    }

    [Theory]
    [InlineData(Facing.Down, Facing.Down)]
    [InlineData(Facing.UpLeft, Facing.Left)]
    [InlineData(Facing.DownRight, Facing.Right)]
    public void Four_way_sheets_show_a_diagonal_side_on(Facing facing, Facing expected) =>
        Assert.Equal(expected, facing.Cardinal());
}
