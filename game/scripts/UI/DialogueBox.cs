using Godot;
using TallTales.Core.Dialogue;

namespace TallTales.Game;

/// <summary>
/// The conversation window along the bottom of the screen. Text types out; interact shows the rest
/// of the line at once, then moves to the next one, and closes after the last. The party can't move
/// while it's open.
/// </summary>
public partial class DialogueBox : CanvasLayer
{
    const float CharactersPerSecond = 45;

    PanelContainer panel = null!;
    Label speaker = null!;
    Label text = null!;
    Label more = null!;

    IReadOnlyList<DialogueLine> lines = [];
    int index;
    float typed;
    Action? closed;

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

        more = Ui.Label("▼", 9, Ui.Accent);
        more.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        (more.OffsetLeft, more.OffsetTop, more.OffsetRight, more.OffsetBottom) = (-16, -14, -6, -2);
        panel.AddChild(more);
    }

    /// <summary>Shows a conversation from its first line. <paramref name="onClosed"/> runs once the last line is dismissed.</summary>
    public void Open(IReadOnlyList<DialogueLine> conversation, Action? onClosed = null)
    {
        lines = conversation;
        index = 0;
        closed = onClosed;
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
        more.Visible = LineDone && (Time.GetTicksMsec() / 400) % 2 == 0;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen || !e.IsActionPressed("interact")) return;
        GetViewport().SetInputAsHandled();
        if (!LineDone) text.VisibleCharacters = -1;
        else if (++index < lines.Count) ShowLine();
        else Close();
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
