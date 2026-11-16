namespace TallTales.Core.Options;

/// <summary>What the mouse can do on the field.</summary>
public enum MouseUse
{
    /// <summary>Walk to the pointer, or go and talk to (or attack) what's there.</summary>
    Move,

    /// <summary>Attack: go after the enemy under the pointer, or swing towards the pointer.</summary>
    Attack,

    /// <summary>Use the picked tech, aimed at the pointer.</summary>
    Tech,

    /// <summary>Pick a tech: the wheel turns through them, a button steps on to the next.</summary>
    PickTech,
}

/// <summary>A mouse button (the wheel counts as one, both ways).</summary>
public enum MouseButtonChoice { Off, Left, Right, Middle, Wheel, Back, Forward }

/// <summary>
/// Which mouse button does what. Each use has one button (or none); giving a button to one use
/// swaps it with whatever had it, so no button ever does two things.
/// </summary>
public sealed class MouseBindings
{
    public static readonly IReadOnlyDictionary<MouseUse, MouseButtonChoice> Defaults = new Dictionary<MouseUse, MouseButtonChoice>
    {
        [MouseUse.Move] = MouseButtonChoice.Left,
        [MouseUse.Attack] = MouseButtonChoice.Right,
        [MouseUse.Tech] = MouseButtonChoice.Middle,
        [MouseUse.PickTech] = MouseButtonChoice.Wheel,
    };

    readonly Dictionary<MouseUse, MouseButtonChoice> buttons = new(Defaults);

    public MouseButtonChoice this[MouseUse use] => buttons[use];

    /// <summary>What a button does, if anything.</summary>
    public MouseUse? UseOf(MouseButtonChoice button) =>
        button == MouseButtonChoice.Off ? null : buttons.Where(b => b.Value == button).Select(b => (MouseUse?)b.Key).FirstOrDefault();

    /// <summary>Gives <paramref name="button"/> to <paramref name="use"/>; whatever had it gets this use's old button.</summary>
    public void Bind(MouseUse use, MouseButtonChoice button)
    {
        if (UseOf(button) is { } other && other != use) buttons[other] = buttons[use];
        buttons[use] = button;
    }

    /// <summary>Steps a use on to the next (or previous) button, Off included.</summary>
    public void Cycle(MouseUse use, int step)
    {
        var all = Enum.GetValues<MouseButtonChoice>();
        var i = Array.IndexOf(all, buttons[use]);
        Bind(use, all[((i + step) % all.Length + all.Length) % all.Length]);
    }

    public void Reset()
    {
        foreach (var (use, button) in Defaults) buttons[use] = button;
    }

    /// <summary>Every use with its button, to save.</summary>
    public IEnumerable<(MouseUse Use, MouseButtonChoice Button)> All => buttons.Select(b => (b.Key, b.Value));
}
