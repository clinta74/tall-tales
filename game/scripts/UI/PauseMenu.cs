using Godot;

namespace TallTales.Game;

/// <summary>Pauses the game on the menu button: Resume, Party, Tactics, Quests, Notebook (once Wren has it), Load and Quit.</summary>
public partial class PauseMenu : CanvasLayer
{
    Control root = null!;
    Button resume = null!;
    Button tacticsButton = null!;
    TacticsScreen tactics = null!;
    QuestScreen quests = null!;
    Button questsButton = null!;
    NotebookScreen notebook = null!;
    Button notebookButton = null!;
    PartyScreen partyScreen = null!;
    Button partyButton = null!;
    SaveScreen saves = null!;
    Button loadButton = null!;
    Button optionsButton = null!;

    /// <summary>Opens the options, coming back to the menu after. Set by the game.</summary>
    public Action<Action> Options { get; set; } = _ => { };

    /// <summary>Loads a saved game. Set by the game.</summary>
    public Action<TallTales.Core.Save.SaveData> LoadGame { get; set; } = _ => { };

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
        partyScreen = GetNode<PartyScreen>("../PartyScreen");
        saves = GetNode<SaveScreen>("../SaveScreen");
        quests = GetNode<QuestScreen>("../QuestScreen");
        notebook = GetNode<NotebookScreen>("../NotebookScreen");
        resume = AddButton(column, "Resume", Close);
        partyButton = AddButton(column, "Party", () => Over(partyButton, back => partyScreen.Open(back)));
        tacticsButton = AddButton(column, "Tactics", OpenTactics);
        questsButton = AddButton(column, "Quests", OpenQuests);
        notebookButton = AddButton(column, "Notebook", () => Over(notebookButton, back => notebook.Open(back)));
        loadButton = AddButton(column, "Load", OpenLoad);
        optionsButton = AddButton(column, "Options", () => Over(optionsButton, back => Options(back)));
        AddButton(column, "Quit", () => GetTree().Quit());
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (tactics.IsOpen || quests.IsOpen || notebook.IsOpen || partyScreen.IsOpen || saves.IsOpen || GetNode<WorldMapScreen>("../WorldMapScreen").IsOpen
            || GetNode<ActCard>("../ActCard").IsShowing || GetNodeOrNull<OptionsScreen>("../OptionsScreen") is { IsOpen: true }
            || GetNodeOrNull<TitleScreen>("../TitleScreen") is { IsShowing: true }) return;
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

    /// <summary>Hides the menu while another screen is up, and comes back to <paramref name="from"/> after.</summary>
    void Over(Button from, Action<Action> open)
    {
        root.Visible = false;
        open(() =>
        {
            root.Visible = true;
            GetTree().Paused = true;
            from.GrabFocus();
        });
    }

    void OpenLoad() => Over(loadButton, back => saves.OpenToLoad(save =>
    {
        root.Visible = false;
        GetTree().Paused = false;
        LoadGame(save);
    }, back));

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
        notebookButton.Visible = GameData.Flags.Has(Core.Story.Notebook.HasFlag);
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
        button.AddThemeFontSizeOverride("font_size", 9);
        button.Pressed += pressed;
        parent.AddChild(button);
        return button;
    }
}
