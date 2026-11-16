using TallTales.Core.Options;

namespace TallTales.Core.Tests;

public class MouseBindingTests
{
    [Fact]
    public void By_default_left_walks_right_attacks_middle_uses_a_tech_and_the_wheel_picks_one()
    {
        var m = new MouseBindings();
        Assert.Equal(MouseUse.Move, m.UseOf(MouseButtonChoice.Left));
        Assert.Equal(MouseUse.Attack, m.UseOf(MouseButtonChoice.Right));
        Assert.Equal(MouseUse.Tech, m.UseOf(MouseButtonChoice.Middle));
        Assert.Equal(MouseUse.PickTech, m.UseOf(MouseButtonChoice.Wheel));
        Assert.Null(m.UseOf(MouseButtonChoice.Back));
    }

    [Fact]
    public void Giving_a_button_to_another_use_swaps_them()
    {
        var m = new MouseBindings();
        m.Bind(MouseUse.Tech, MouseButtonChoice.Right);
        Assert.Equal(MouseButtonChoice.Right, m[MouseUse.Tech]);
        Assert.Equal(MouseButtonChoice.Middle, m[MouseUse.Attack]);
    }

    [Fact]
    public void A_use_can_be_turned_off_and_reset()
    {
        var m = new MouseBindings();
        m.Bind(MouseUse.PickTech, MouseButtonChoice.Off);
        m.Bind(MouseUse.Attack, MouseButtonChoice.Off);
        Assert.Equal(MouseButtonChoice.Off, m[MouseUse.PickTech]);
        Assert.Equal(MouseButtonChoice.Off, m[MouseUse.Attack]);
        Assert.Null(m.UseOf(MouseButtonChoice.Wheel));
        m.Reset();
        Assert.Equal(MouseButtonChoice.Wheel, m[MouseUse.PickTech]);
    }

    [Fact]
    public void Cycling_steps_through_the_buttons_and_wraps()
    {
        var m = new MouseBindings();
        m.Cycle(MouseUse.Move, -1);
        Assert.Equal(MouseButtonChoice.Off, m[MouseUse.Move]);
        m.Cycle(MouseUse.Move, -1);
        Assert.Equal(MouseButtonChoice.Forward, m[MouseUse.Move]);
        // No button ever does two things.
        Assert.Equal(m.All.Count(a => a.Button != MouseButtonChoice.Off), m.All.Where(a => a.Button != MouseButtonChoice.Off).Select(a => a.Button).Distinct().Count());
    }
}
