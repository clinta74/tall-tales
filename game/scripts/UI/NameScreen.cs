using Godot;

namespace TallTales.Game;

/// <summary>
/// Asks what the lead is called, at the start of a new game. The default name is filled in;
/// Enter takes whatever's typed (or the default, if it's left blank).
/// </summary>
public partial class NameScreen : CanvasLayer
{
    const int MaxLength = 12;

    ColorRect shade = null!;
    LineEdit field = null!;
    TaskCompletionSource<string>? answer;
    string fallback = "";

    public override void _Ready()
    {
        Layer = 55;
        ProcessMode = ProcessModeEnum.Always;
        shade = new ColorRect { Color = new Color("0a0810"), Visible = false };
        shade.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(shade);

        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        shade.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 8);
        panel.AddChild(column);

        var ask = Ui.Label("Gran always said a name is the first tall tale anybody tells about you.", 10);
        ask.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        ask.CustomMinimumSize = new Vector2(280, 0);
        column.AddChild(ask);
        var question = Ui.Label("What do folks call you?", 12, Ui.Accent);
        question.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(question);
        field = new LineEdit { MaxLength = MaxLength, Alignment = HorizontalAlignment.Center, CustomMinimumSize = new Vector2(180, 0) };
        field.AddThemeFontSizeOverride("font_size", 14);
        field.TextSubmitted += _ => Confirm();
        column.AddChild(field);
        var hint = Ui.Label("Type a name, then press Enter", 9, new Color(Ui.Text, 0.6f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    /// <summary>Asks for a name and returns it once given.</summary>
    public Task<string> Ask(string suggested)
    {
        fallback = suggested;
        field.Text = suggested;
        field.SelectAll();
        shade.Visible = true;
        Controls.Lock(this);
        field.GrabFocus();
        answer = new TaskCompletionSource<string>();
        return answer.Task;
    }

    public override void _Input(InputEvent e)
    {
        if (!shade.Visible) return;
        if (e.IsActionPressed("ui_text_submit")) Confirm();
    }

    void Confirm()
    {
        if (answer is null) return;
        var name = field.Text.Trim();
        if (name.Length == 0) name = fallback;
        shade.Visible = false;
        Controls.Unlock(this);
        var then = answer;
        answer = null;
        then.TrySetResult(name);
    }
}
