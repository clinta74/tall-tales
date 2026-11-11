using Godot;
using TallTales.Core.Quests;

namespace TallTales.Game;

/// <summary>The quest log, from the pause menu: every quest started, with its current goal or that it's done.</summary>
public partial class QuestScreen : CanvasLayer
{
    ColorRect shade = null!;
    VBoxContainer list = null!;
    Action? closed;

    public bool IsOpen => shade.Visible;

    public override void _Ready()
    {
        Layer = 35;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color(0, 0, 0, 0.5f), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(320, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 6);
        panel.AddChild(column);
        var title = Ui.Label("Quests", 13, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 6);
        column.AddChild(list);
        var hint = Ui.Label("Esc: back", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Open(Action? onClosed = null)
    {
        closed = onClosed;
        foreach (var child in list.GetChildren()) child.QueueFree();
        var any = false;
        foreach (var quest in GameData.Quests.All)
        {
            var progress = QuestLog.ProgressOf(quest, GameData.Flags);
            if (progress.Status == QuestStatus.NotStarted) continue;
            any = true;
            var done = progress.Status == QuestStatus.Complete;
            var entry = new VBoxContainer();
            entry.AddThemeConstantOverride("separation", 1);
            entry.AddChild(Ui.Label($"{quest.Name}   {(done ? "Done" : $"{progress.Stage}/{quest.Stages.Count}")}", 11, done ? new Color(Ui.Text, 0.6f) : Ui.Accent));
            var goal = Ui.Label(done ? "Finished." : Ui.Fill(quest.Stages[progress.Stage].Goal), 10, done ? new Color(Ui.Text, 0.5f) : Ui.Text);
            goal.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            goal.CustomMinimumSize = new Vector2(300, 0);
            entry.AddChild(goal);
            list.AddChild(entry);
        }
        if (!any) list.AddChild(Ui.Label("No quests yet. Talk to people.", 10));
        shade.Visible = true;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || !(e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu") || e.IsActionPressed("ui_accept"))) return;
        GetViewport().SetInputAsHandled();
        shade.Visible = false;
        var then = closed;
        closed = null;
        then?.Invoke();
    }
}
