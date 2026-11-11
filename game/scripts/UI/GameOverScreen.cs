using Godot;

namespace TallTales.Game;

/// <summary>Shown when the whole party is down: the game stops, and "Try again" starts the map over.</summary>
public partial class GameOverScreen : CanvasLayer
{
    ColorRect shade = null!;
    Control panel = null!;
    Button retry = null!;

    /// <summary>The player chose to try again.</summary>
    public event Action? Retry;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 40;
        ProcessMode = ProcessModeEnum.Always;

        shade = new ColorRect { Color = new Color("2a0808", 0), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var box = new PanelContainer();
        box.AddThemeStyleboxOverride("panel", Ui.Window());
        box.SetAnchorsPreset(Control.LayoutPreset.Center);
        box.GrowHorizontal = Control.GrowDirection.Both;
        box.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(box);
        panel = box;

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        box.AddChild(column);
        var title = Ui.Label("The party has fallen.", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);

        retry = new Button { Text = "Try again", CustomMinimumSize = new Vector2(96, 0), SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter };
        retry.AddThemeFontSizeOverride("font_size", 11);
        retry.Pressed += () =>
        {
            Close();
            Retry?.Invoke();
        };
        column.AddChild(retry);
    }

    public void Open()
    {
        shade.Visible = true;
        panel.Modulate = new Color(1, 1, 1, 0);
        GetTree().Paused = true;
        var tween = CreateTween();
        tween.TweenProperty(shade, "color:a", 0.75f, 0.8);
        tween.TweenProperty(panel, "modulate:a", 1f, 0.3);
        tween.TweenCallback(Callable.From(() => retry.GrabFocus()));
    }

    void Close()
    {
        shade.Visible = false;
        GetTree().Paused = false;
    }
}
