using Godot;

namespace TallTales.Game;

/// <summary>
/// The title: Tess's campfire, the name of the game, and Continue (the latest save), New Game,
/// Load Game, Options and Quit. The game is paused under it. A release build shows its version in
/// the corner, asks GitHub for a newer one, and if there is, says so and offers "Get version x.y.z",
/// which opens its release page.
/// </summary>
public partial class TitleScreen : CanvasLayer
{
    public enum Choice { Continue, NewGame, Load, Options, Quit, Update }

    const string Picture = "res://assets/sprites/cards/campfire.png";

    Control root = null!;
    TextureRect picture = null!;
    VBoxContainer menu = null!;
    Label notice = null!;
    UpdateChecker updates = null!;
    List<(Choice Choice, string Text)> entries = [];
    int index;
    TaskCompletionSource<Choice>? asked;
    bool canContinue;

    public bool IsShowing => root.Visible;

    public override void _Ready()
    {
        Layer = 58;
        ProcessMode = ProcessModeEnum.Always;
        root = new ColorRect { Color = new Color("0a0810"), Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        picture = new TextureRect
        {
            Texture = GD.Load<Texture2D>(Picture), StretchMode = TextureRect.StretchModeEnum.Scale,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest, Size = new Vector2(640, 240),
        };
        root.AddChild(picture);
        var title = Ui.Label("Tall Tales", 27, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        title.Position = new Vector2(0, 26);
        title.Size = new Vector2(640, 30);
        root.AddChild(title);
        var tagline = Ui.Label("Every word of it true. Especially the parts made up.", 9, new Color(Ui.Text, 0.8f));
        tagline.HorizontalAlignment = HorizontalAlignment.Center;
        tagline.Position = new Vector2(0, 58);
        tagline.Size = new Vector2(640, 12);
        root.AddChild(tagline);
        menu = new VBoxContainer { Position = new Vector2(270, 256), Size = new Vector2(100, 90) };
        menu.AddThemeConstantOverride("separation", 2);
        root.AddChild(menu);
        if (!UpdateChecker.CurrentVersion.IsDevelopment)
        {
            var version = Ui.Label($"v{UpdateChecker.CurrentVersion}", 9, new Color(Ui.Text, 0.5f));
            version.HorizontalAlignment = HorizontalAlignment.Right;
            version.Position = new Vector2(440, 344);
            version.Size = new Vector2(192, 12);
            root.AddChild(version);
        }
        notice = Ui.Label("", 9, Ui.Accent);
        notice.HorizontalAlignment = HorizontalAlignment.Center;
        notice.Position = new Vector2(0, 242);
        notice.Size = new Vector2(640, 12);
        root.AddChild(notice);
        updates = new UpdateChecker { Name = "UpdateChecker" };
        AddChild(updates);
        updates.UpdateFound += _ => { if (asked is { Task.IsCompleted: false }) Offer(); };
        updates.Start();
    }

    /// <summary>The menu as it stands: Continue if there's a save, and the newer release if one's out.</summary>
    void Offer()
    {
        var keep = entries.Count > 0 ? entries[index].Choice : (Choice?)null;
        entries = [];
        if (canContinue) entries.Add((Choice.Continue, "Continue"));
        entries.AddRange([(Choice.NewGame, "New Game"), (Choice.Load, "Load Game"), (Choice.Options, "Options")]);
        if (UpdateChecker.Found is { } release)
        {
            entries.Add((Choice.Update, $"Get version {release.Version}"));
            notice.Text = $"Version {release.Version} is out";
        }
        entries.Add((Choice.Quit, "Quit"));
        index = Math.Max(0, entries.FindIndex(e => e.Choice == keep));
        Draw();
    }

    /// <summary>Shows the title and waits for a choice. <paramref name="canContinue"/> offers Continue.</summary>
    public async Task<Choice> Ask(bool canContinue)
    {
        this.canContinue = canContinue;
        updates.Start();   // again, in case it was just turned on in the options
        entries = [];
        Offer();
        index = 0;
        Draw();
        if (!root.Visible)
        {
            root.Modulate = Colors.Transparent;
            root.Visible = true;
            CreateTween().TweenProperty(root, "modulate:a", 1f, 0.8);
        }
        Controls.Lock(this);
        GetTree().Paused = true;
        asked = new TaskCompletionSource<Choice>();
        var choice = await asked.Task;
        Controls.Unlock(this);
        return choice;
    }

    /// <summary>Fades the title away (once a game is starting).</summary>
    public async Task Leave()
    {
        var fade = CreateTween();
        fade.TweenProperty(root, "modulate:a", 0f, 0.6);
        await ToSignal(fade, Tween.SignalName.Finished);
        root.Visible = false;
        GetTree().Paused = false;
    }

    public override void _Process(double delta)
    {
        if (!root.Visible) return;
        var t = Time.GetTicksMsec() / 1000f;
        var glow = 0.94f + 0.06f * Mathf.Sin(t * 8.3f) * Mathf.Sin(t * 3.1f + 0.7f);
        picture.Modulate = new Color(glow, glow * 0.98f, glow * 0.95f);
    }

    void Draw()
    {
        foreach (var child in menu.GetChildren()) child.QueueFree();
        for (var i = 0; i < entries.Count; i++)
        {
            var on = i == index;
            var label = Ui.Label($"{(on ? "▶ " : "  ")}{entries[i].Text}", 9, on ? Ui.Accent : Ui.Text);
            menu.AddChild(label);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!root.Visible || asked is null || asked.Task.IsCompleted) return;
        if (e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true)) index = (index + entries.Count - 1) % entries.Count;
        else if (e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true)) index = (index + 1) % entries.Count;
        else if (e.IsActionPressed("interact") || e.IsActionPressed("ui_accept"))
        {
            Sound.Play("confirm");
            // Checked when it was read to be this game's own release page on GitHub. The title stays up.
            if (entries[index].Choice == Choice.Update && UpdateChecker.Found is { } release) OS.ShellOpen(release.Url);
            else asked.TrySetResult(entries[index].Choice);
        }
        else return;
        GetViewport().SetInputAsHandled();
        Draw();
    }
}
