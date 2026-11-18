using Godot;

namespace TallTales.Game;

/// <summary>
/// Defines the game's input actions with keyboard and gamepad defaults, and keeps track of who has
/// taken control away from the party (a dialogue box, a map transition). An action already defined
/// in Project Settings → Input Map keeps that binding instead.
/// </summary>
public partial class Controls : Node
{
    static readonly HashSet<object> Locks = new();

    /// <summary>Whether something has taken the controls away from the party.</summary>
    public static bool IsLocked => Locks.Count > 0;

    public static void Lock(object owner) => Locks.Add(owner);

    public static void Unlock(object owner) => Locks.Remove(owner);

    public override void _EnterTree()
    {
        Define("move_left", Key(Godot.Key.A), Key(Godot.Key.Left), Pad(JoyButton.DpadLeft), Stick(JoyAxis.LeftX, -1));
        Define("move_right", Key(Godot.Key.D), Key(Godot.Key.Right), Pad(JoyButton.DpadRight), Stick(JoyAxis.LeftX, 1));
        Define("move_up", Key(Godot.Key.W), Key(Godot.Key.Up), Pad(JoyButton.DpadUp), Stick(JoyAxis.LeftY, -1));
        Define("move_down", Key(Godot.Key.S), Key(Godot.Key.Down), Pad(JoyButton.DpadDown), Stick(JoyAxis.LeftY, 1));
        Define("interact", Key(Godot.Key.E), Key(Godot.Key.Enter), Key(Godot.Key.Space), Pad(JoyButton.A));
        Define("attack", Key(Godot.Key.J), Pad(JoyButton.X));
        Define("tech", Key(Godot.Key.K), Pad(JoyButton.Y));
        Define("dodge", Key(Godot.Key.L), Key(Godot.Key.Shift), Pad(JoyButton.B));
        Define("switch_next", Key(Godot.Key.R), Key(Godot.Key.Tab), Pad(JoyButton.RightShoulder));
        Define("switch_prev", Key(Godot.Key.Q), Pad(JoyButton.LeftShoulder));
        Define("pack", Key(Godot.Key.I), Pad(JoyButton.Back));
        Define("notebook", Key(Godot.Key.N), Pad(JoyButton.RightStick));
        Define("tactics", Key(Godot.Key.T));
        Define("menu", Key(Godot.Key.Escape), Pad(JoyButton.Start));
    }

    static void Define(string action, params InputEvent[] events)
    {
        if (InputMap.HasAction(action)) return;
        InputMap.AddAction(action, 0.25f);
        foreach (var e in events) InputMap.ActionAddEvent(action, e);
    }

    static InputEventKey Key(Key key) => new() { PhysicalKeycode = key };

    static InputEventJoypadButton Pad(JoyButton button) => new() { ButtonIndex = button };

    static InputEventJoypadMotion Stick(JoyAxis axis, float value) => new() { Axis = axis, AxisValue = value };
}
