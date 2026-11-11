using Godot;

namespace TallTales.Game;

/// <summary>A setting with a few values: left and right step through them, and so does clicking.</summary>
public partial class CycleButton : Button
{
    string[] options = ["-"];
    int index;

    /// <summary>The value changed, to this index.</summary>
    public event Action<int>? Changed;

    public string[] Options
    {
        get => options;
        set
        {
            options = value.Length > 0 ? value : ["-"];
            Index = index;
        }
    }

    public int Index
    {
        get => index;
        set
        {
            index = ((value % options.Length) + options.Length) % options.Length;
            Text = $"‹  {options[index]}  ›";
        }
    }

    public override void _Ready()
    {
        FocusMode = FocusModeEnum.All;
        Alignment = HorizontalAlignment.Center;
        AddThemeFontSizeOverride("font_size", 11);
        Pressed += () => Step(1);
    }

    public override void _GuiInput(InputEvent e)
    {
        var step = e.IsActionPressed("ui_left", allowEcho: true) ? -1 : e.IsActionPressed("ui_right", allowEcho: true) ? 1 : 0;
        if (step == 0) return;
        Step(step);
        AcceptEvent();
    }

    void Step(int by)
    {
        Index += by;
        Changed?.Invoke(Index);
    }
}
