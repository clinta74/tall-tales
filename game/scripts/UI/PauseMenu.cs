using Godot;

namespace TallTales.Game;

/// <summary>Pauses the game on the menu button: Resume, Tactics, Quests and Quit. Party and item screens hang off it later.</summary>
public partial class PauseMenu : CanvasLayer
{
    Control root = null!;
    Button resume = null!;
    Button tacticsButton = null!;
    TacticsScreen tactics = null!;
    QuestScreen quests = null!;
    Button questsButton = null!;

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
        tactics = GetNode<TacticsScreen>("../TacticsScreen");
        resume = AddButton(column, "Resume", Close);
        tacticsButton = AddButton(column, "Tactics", OpenTactics);
        quests = GetNode<QuestScreen>("../QuestScreen");
        questsButton = AddButton(column, "Quests", OpenQuests);
        AddButton(column, "Quit", () => GetTree().Quit());
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (tactics.IsOpen || quests.IsOpen) return;
        if (e.IsActionPressed("menu") || (root.Visible && e.IsActionPressed("ui_cancel")))
        {
            if (root.Visible) Close();
            else Open();
            GetViewport().SetInputAsHandled();
        }
    }

    void OpenTactics()
    {
        root.Visible = false;
        tactics.Open(() =>
        {
            root.Visible = true;
            tacticsButton.GrabFocus();
        });
    }

    void OpenQuests()
    {
        root.Visible = false;
        quests.Open(() =>
        {
            root.Visible = true;
            questsButton.GrabFocus();
        });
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
