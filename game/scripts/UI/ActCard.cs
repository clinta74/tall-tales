using Godot;
using TallTales.Core.Story;

namespace TallTales.Game;

/// <summary>
/// The card between acts: old Tess by her campfire, the act's number and title, and her narration
/// typed out underneath. Interact moves on a line; after the last the card fades away. The game is
/// paused while it shows.
/// </summary>
public partial class ActCard : CanvasLayer
{
    const string Picture = "res://assets/sprites/cards/campfire.png";
    const float CharactersPerSecond = 40;

    Control root = null!;
    TextureRect picture = null!;
    Label number = null!;
    Label title = null!;
    Label speaker = null!;
    Label text = null!;
    Label more = null!;

    IReadOnlyList<Core.Dialogue.DialogueLine> lines = [];
    int index;
    float typed;
    TaskCompletionSource? done;

    public bool IsShowing => root.Visible;

    public override void _Ready()
    {
        Layer = 60;
        ProcessMode = ProcessModeEnum.Always;
        root = new Control { Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var black = new ColorRect { Color = new Color("0a0810") };
        black.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        root.AddChild(black);

        picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(Picture),
            StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            Position = Vector2.Zero,
            Size = new Vector2(640, 240),
        };
        root.AddChild(picture);

        number = Ui.Label("", 11, new Color(Ui.Accent, 0.85f));
        number.HorizontalAlignment = HorizontalAlignment.Center;
        number.Position = new Vector2(0, 10);
        number.Size = new Vector2(640, 16);
        root.AddChild(number);
        title = Ui.Label("", 20, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.AddThemeConstantOverride("outline_size", 4);
        title.AddThemeColorOverride("font_outline_color", new Color("0a0810"));
        title.Position = new Vector2(0, 24);
        title.Size = new Vector2(640, 28);
        root.AddChild(title);

        speaker = Ui.Label("", 11, Ui.Accent);
        speaker.Position = new Vector2(40, 252);
        root.AddChild(speaker);
        text = Ui.Label("", 12);
        text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        text.Position = new Vector2(40, 268);
        text.Size = new Vector2(560, 72);
        root.AddChild(text);
        more = Ui.Label("▼", 9, Ui.Accent);
        more.Position = new Vector2(596, 336);
        root.AddChild(more);
    }

    /// <summary>Shows an act's card and waits until the player has read it.</summary>
    public async Task Show(ActDef act)
    {
        number.Text = act.Number.Length > 0 ? $"Act {act.Number}" : "";
        title.Text = act.Title;
        lines = GameData.Dialogue[act.Dialogue];
        index = 0;
        root.Modulate = Colors.Transparent;
        root.Visible = true;
        Controls.Lock(this);
        GetTree().Paused = true;
        ShowLine();
        var fadeIn = CreateTween();
        fadeIn.TweenProperty(root, "modulate:a", 1f, 0.6);
        done = new TaskCompletionSource();
        await done.Task;
        var fadeOut = CreateTween();
        fadeOut.TweenProperty(root, "modulate:a", 0f, 0.6);
        await ToSignal(fadeOut, Tween.SignalName.Finished);
        root.Visible = false;
        GetTree().Paused = false;
        Controls.Unlock(this);
    }

    public override void _Process(double delta)
    {
        if (!IsShowing) return;
        // The fire flickers.
        var t = Time.GetTicksMsec() / 1000f;
        var glow = 0.94f + 0.06f * Mathf.Sin(t * 8.3f) * Mathf.Sin(t * 3.1f + 0.7f);
        picture.Modulate = new Color(glow, glow * 0.98f, glow * 0.95f);
        if (!LineDone)
        {
            var pace = spokenPace > 0 ? spokenPace : Math.Min(CharactersPerSecond, Settings.CharactersPerSecond * 0.9f);
            typed += (Settings.CharactersPerSecond <= 0 ? 10000 : pace) * (float)delta;
            text.VisibleCharacters = Math.Min((int)typed, text.GetTotalCharacterCount());
        }
        more.Visible = LineDone && (Time.GetTicksMsec() / 400) % 2 == 0;
    }

    public override void _Input(InputEvent e)
    {
        if (!IsShowing || done is null || !(e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")
            || e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })) return;
        GetViewport().SetInputAsHandled();
        if (!LineDone) text.VisibleCharacters = -1;
        else if (++index < lines.Count) ShowLine();
        else
        {
            Sound.Hush();
            var then = done;
            done = null;
            then.TrySetResult();
        }
    }

    bool LineDone => text.VisibleCharacters < 0 || text.VisibleCharacters >= text.GetTotalCharacterCount();

    void ShowLine()
    {
        var line = lines[index];
        speaker.Text = Ui.Fill(line.Speaker ?? "");
        text.Text = Ui.Fill(line.Text);
        text.VisibleCharacters = 0;
        typed = 0;
        // Tess reads her card aloud, when it's been recorded; the words keep pace with her.
        var seconds = Sound.Speak(line.Speaker, line.Text);
        spokenPace = seconds > 0 ? text.GetTotalCharacterCount() / (float)(seconds * 0.85) : 0;
    }

    float spokenPace;
}
