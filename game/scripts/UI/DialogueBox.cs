using Godot;
using TallTales.Core.Dialogue;

namespace TallTales.Game;

/// <summary>
/// The conversation window along the bottom of the screen. Text types out; interact shows the rest
/// of the line at once, then moves to the next one, and closes after the last. A line with choices
/// lists them under the text: up and down pick, interact answers, and the answer's own
/// conversation (if it has one) carries on from there. The party can't move while it's open.
/// </summary>
public partial class DialogueBox : CanvasLayer
{
    const float CharactersPerSecond = 45;

    PanelContainer panel = null!;
    Label speaker = null!;
    Label text = null!;
    Label more = null!;
    VBoxContainer answers = null!;

    List<DialogueLine> lines = [];
    int index;
    float typed;
    int picked;
    Action? closed;
    Action<DialogueChoice>? chosen;

    public bool IsOpen => panel.Visible;

    public override void _Ready()
    {
        Layer = 20;
        panel = new PanelContainer { Visible = false };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.BottomWide);
        (panel.OffsetLeft, panel.OffsetRight, panel.OffsetTop, panel.OffsetBottom) = (12, -12, -78, -8);
        AddChild(panel);

        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 2);
        panel.AddChild(column);
        speaker = Ui.Label(color: Ui.Accent);
        column.AddChild(speaker);
        text = Ui.Label();
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        column.AddChild(text);
        answers = new VBoxContainer { Visible = false };
        answers.AddThemeConstantOverride("separation", 1);
        column.AddChild(answers);

        more = Ui.Label("▼", 9, Ui.Accent);
        more.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        (more.OffsetLeft, more.OffsetTop, more.OffsetRight, more.OffsetBottom) = (-16, -14, -6, -2);
        panel.AddChild(more);
    }

    /// <summary>
    /// Shows a conversation from its first line. <paramref name="onClosed"/> runs once the last line
    /// is dismissed; <paramref name="onChosen"/> hears each answer picked (to set its flag).
    /// </summary>
    public void Open(IReadOnlyList<DialogueLine> conversation, Action? onClosed = null, Action<DialogueChoice>? onChosen = null)
    {
        lines = conversation.ToList();
        index = 0;
        closed = onClosed;
        chosen = onChosen;
        Controls.Lock(this);
        panel.Visible = true;
        ShowLine();
    }

    public override void _Process(double delta)
    {
        if (!IsOpen) return;
        if (!LineDone)
        {
            typed += CharactersPerSecond * (float)delta;
            text.VisibleCharacters = Math.Min((int)typed, text.GetTotalCharacterCount());
        }
        more.Visible = LineDone && Choices is null && (Time.GetTicksMsec() / 400) % 2 == 0;
        answers.Visible = LineDone && Choices is not null;
    }

    IReadOnlyList<DialogueChoice>? Choices => lines[index].Choices;

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (LineDone && Choices is { } choices)
        {
            var step = e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true) ? -1
                : e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true) ? 1 : 0;
            if (step != 0)
            {
                picked = (picked + step + choices.Count) % choices.Count;
                MarkPicked();
                GetViewport().SetInputAsHandled();
                return;
            }
        }
        if (!e.IsActionPressed("interact")) return;
        GetViewport().SetInputAsHandled();
        if (!LineDone) text.VisibleCharacters = -1;
        else if (Choices is { } list) Answer(list[picked]);
        else Next();
    }

    void Next()
    {
        if (++index < lines.Count) ShowLine();
        else Close();
    }

    /// <summary>Takes an answer: says so, and carries on with its conversation, then the rest.</summary>
    void Answer(DialogueChoice choice)
    {
        chosen?.Invoke(choice);
        if (choice.Then is { } then) lines.InsertRange(index + 1, GameData.Dialogue[then]);
        Next();
    }

    void MarkPicked()
    {
        var i = 0;
        foreach (var child in answers.GetChildren())
        {
            if (child is not Label label) continue;
            var on = i++ == picked;
            label.Text = (on ? "▶ " : "   ") + label.GetMeta("text").AsString();
            label.AddThemeColorOverride("font_color", on ? Ui.Accent : Ui.Text);
        }
    }

    bool LineDone => text.VisibleCharacters < 0 || text.VisibleCharacters >= text.GetTotalCharacterCount();

    void ShowLine()
    {
        var line = lines[index];
        speaker.Text = Ui.Fill(line.Speaker ?? "");
        speaker.Visible = line.Speaker is not null;
        text.Text = Ui.Fill(line.Text);
        text.VisibleCharacters = 0;
        typed = 0;
        more.Visible = false;

        foreach (var child in answers.GetChildren()) child.QueueFree();
        picked = 0;
        var choices = line.Choices ?? [];
        foreach (var choice in choices)
        {
            var label = Ui.Label("", 10);
            label.SetMeta("text", Ui.Fill(choice.Text));
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            answers.AddChild(label);
        }
        answers.Visible = false;
        // Taller when there are answers to fit under the line.
        panel.OffsetTop = -78 - 15 * choices.Count;
        if (choices.Count > 0) MarkPicked();
    }

    void Close()
    {
        panel.Visible = false;
        Controls.Unlock(this);
        var then = closed;
        closed = null;
        then?.Invoke();
    }
}
