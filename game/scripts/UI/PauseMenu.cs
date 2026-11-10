using Godot;

namespace TallTales.Game;

/// <summary>Pauses the game on the menu button. Only Resume and Quit for now; the party, tactics and items screens hang off it later.</summary>
public partial class PauseMenu : CanvasLayer
{
    Control root = null!;
    Button resume = null!;

    public override void _Ready()
    {
        Layer = 30;
        ProcessMode = ProcessModeEnum.Always;

        root = new ColorRect { Color = new Color(0, 0, 0, 0.45f), Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);

        var panel = new PanelContainer();
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 4);
        panel.AddChild(column);
        var title = Ui.Label("Paused", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        resume = AddButton(column, "Resume", Close);
        AddButton(column, "Quit", () => GetTree().Quit());
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("menu") || (root.Visible && e.IsActionPressed("ui_cancel")))
        {
            if (root.Visible) Close();
            else Open();
            GetViewport().SetInputAsHandled();
        }
    }

    void Open()
    {
        root.Visible = true;
        GetTree().Paused = true;
        resume.GrabFocus();
    }

    void Close()
    {
        root.Visible = false;
        GetTree().Paused = false;
    }

    static Button AddButton(Container parent, string text, Action pressed)
    {
        var button = new Button { Text = text, CustomMinimumSize = new Vector2(96, 0) };
        button.AddThemeFontSizeOverride("font_size", 11);
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }
}
