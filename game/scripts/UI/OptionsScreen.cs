using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Options;

namespace TallTales.Game;

/// <summary>
/// The options, from the title screen or the pause menu: difficulty, music, sound and voices, text speed,
/// fullscreen, checking for updates, the keys, and the mouse buttons. Up and down pick a row, left and right change it,
/// interact opens the keys or the mouse page (or, there, waits for the new key or button).
/// Everything is kept as soon as it's changed.
/// </summary>
public partial class OptionsScreen : CanvasLayer
{
    sealed record Row(Func<string> Name, Func<string> Value, Action<int>? Change, Action? Use);

    Control root = null!;
    VBoxContainer list = null!;
    Label title = null!;
    Label hint = null!;
    List<Row> rows = [];
    int index;
    /// <summary>On the keys or the mouse page rather than the main one.</summary>
    bool keys;
    string? waitingFor;
    MouseUse? waitingForMouse;
    Action? closed;

    public bool IsOpen => root.Visible;

    public override void _Ready()
    {
        Layer = 59;
        ProcessMode = ProcessModeEnum.Always;
        root = new ColorRect { Color = new Color(0, 0, 0, 0.55f), Visible = false };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(root);
        var panel = new PanelContainer { CustomMinimumSize = new Vector2(300, 0) };
        panel.AddThemeStyleboxOverride("panel", Ui.Window());
        panel.SetAnchorsPreset(Control.LayoutPreset.Center);
        panel.GrowHorizontal = Control.GrowDirection.Both;
        panel.GrowVertical = Control.GrowDirection.Both;
        root.AddChild(panel);
        var column = new VBoxContainer();
        column.AddThemeConstantOverride("separation", 3);
        panel.AddChild(column);
        title = Ui.Label("Options", 9, Ui.Accent);
        title.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(title);
        list = new VBoxContainer();
        list.AddThemeConstantOverride("separation", 1);
        column.AddChild(list);
        hint = Ui.Label("", 9, new Color(Ui.Text, 0.7f));
        hint.HorizontalAlignment = HorizontalAlignment.Center;
        column.AddChild(hint);
    }

    public void Open(Action? onClosed = null)
    {
        closed = onClosed;
        root.Visible = true;
        Controls.Lock(this);
        ShowMain();
    }

    void ShowMain()
    {
        keys = false;
        title.Text = "Options";
        hint.Text = "Left / Right: change    Interact: choose    Back: done";
        rows =
        [
            new(() => "Difficulty", () => DifficultyRules.Describe(Settings.Difficulty),
                d => { Settings.Difficulty = (Difficulty)Math.Clamp((int)Settings.Difficulty + d, 0, Enum.GetValues<Difficulty>().Length - 1); Changed(); Sound.Play("move"); }, null),
            new(() => "Fights", () => Settings.Fights == FightStyle.Turns ? "Turns" : "Action",
                _ => { Settings.Fights = Settings.Fights == FightStyle.Turns ? FightStyle.Action : FightStyle.Turns; Changed(); Sound.Play("move"); }, null),
            new(() => "Battle time", () => Settings.BattleTime == BattleTime.Wait ? "Wait" : "Active",
                _ => { Settings.BattleTime = Settings.BattleTime == BattleTime.Wait ? BattleTime.Active : BattleTime.Wait; Changed(); Sound.Play("move"); }, null),
            new(() => "Music", () => Percent(Settings.MusicVolume), d => { Settings.MusicVolume = Step(Settings.MusicVolume, d); Changed(); }, null),
            new(() => "Sound", () => Percent(Settings.SfxVolume), d => { Settings.SfxVolume = Step(Settings.SfxVolume, d); Changed(); Sound.Play("move"); }, null),
            new(() => "Voices", () => Settings.Voices ? "On" : "Off", _ => { Settings.Voices = !Settings.Voices; Changed(); Sound.Play("move"); }, null),
            new(() => "Voice volume", () => Percent(Settings.VoiceVolume), d => { Settings.VoiceVolume = Step(Settings.VoiceVolume, d); Changed(); }, null),
            new(() => "Text speed", () => Settings.TextSpeeds[Settings.TextSpeed].Name,
                d => { Settings.TextSpeed = Math.Clamp(Settings.TextSpeed + d, 0, Settings.TextSpeeds.Length - 1); Changed(); }, null),
            new(() => "Display", () => Settings.Fullscreen ? "Fullscreen" : "Window", _ => { Settings.Fullscreen = !Settings.Fullscreen; Changed(); }, null),
            new(() => "Updates", () => Settings.CheckForUpdates ? "Check" : "Off",
                _ => { Settings.CheckForUpdates = !Settings.CheckForUpdates; Changed(); Sound.Play("move"); }, null),
            new(() => "Controls", () => "›", null, ShowKeys),
            new(() => "Mouse", () => "›", null, ShowMouse),
            new(() => "Back", () => "", null, Close),
        ];
        index = 0;
        Draw();
    }

    void ShowKeys()
    {
        keys = true;
        title.Text = "Controls";
        hint.Text = "Interact: press a new key for it    Back: done";
        rows = Settings.Rebindable
            .Select(r => new Row(() => r.Name, () => waitingFor == r.Action ? "press a key..." : Settings.KeyName(r.Action), null, () => waitingFor = r.Action))
            .Append(new Row(() => "Reset to defaults", () => "", null, () => { Settings.ResetKeys(); Draw(); }))
            .Append(new Row(() => "Back", () => "", null, ShowMain))
            .ToList();
        index = 0;
        Draw();
    }

    void ShowMouse()
    {
        keys = true;
        title.Text = "Mouse";
        hint.Text = "Left / Right: change    Interact: click a button for it    Back: done";
        rows = Settings.MouseUses
            .Select(r => new Row(() => r.Name,
                () => waitingForMouse == r.Use ? "click a button..." : Settings.MouseName(Settings.Mouse[r.Use]),
                d => { Settings.Mouse.Cycle(r.Use, d); Settings.Save(); Sound.Play("move"); },
                () => waitingForMouse = r.Use))
            .Append(new Row(() => "Reset to defaults", () => "", null, () => { Settings.ResetMouse(); Draw(); }))
            .Append(new Row(() => "Back", () => "", null, ShowMain))
            .ToList();
        index = 0;
        Draw();
    }

    static string Percent(float v) => $"{Mathf.RoundToInt(v * 100)}%";

    static float Step(float v, int d) => Mathf.Clamp(Mathf.Snapped(v + d * 0.1f, 0.1f), 0, 1);

    static void Changed()
    {
        Settings.Apply();
        Settings.Save();
    }

    void Draw()
    {
        foreach (var child in list.GetChildren()) child.QueueFree();
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            var on = i == index;
            var line = new HBoxContainer();
            var name = Ui.Label($"{(on ? "▶" : " ")} {row.Name()}", 9, on ? Ui.Accent : Ui.Text);
            name.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            line.AddChild(name);
            var value = row.Value();
            if (row.Change is not null && on) value = $"◀ {value} ▶";
            line.AddChild(Ui.Label(value, 9, on ? Ui.Accent : Ui.Text));
            list.AddChild(line);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (!IsOpen) return;
        if (waitingForMouse is { } mouseUse)
        {
            if (e is InputEventMouseButton { Pressed: true } click && Settings.ChoiceOf(click.ButtonIndex) is var button && button != MouseButtonChoice.Off)
            {
                Settings.Mouse.Bind(mouseUse, button);
                Settings.Save();
                waitingForMouse = null;
                Sound.Play("confirm");
                Draw();
            }
            else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu") || e is InputEventKey { Pressed: true, PhysicalKeycode: Key.Escape })
            {
                waitingForMouse = null;
                Sound.Play("cancel");
                Draw();
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (waitingFor is { } action)
        {
            if (e is InputEventKey { Pressed: true, Echo: false } key)
            {
                if (key.PhysicalKeycode != Key.Escape) Settings.Bind(action, key.PhysicalKeycode);
                waitingFor = null;
                Sound.Play("confirm");
                Draw();
            }
            else if (e is not InputEventKey && (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu")))
            {
                // A pad's back button gives up waiting (only keys can be bound here).
                waitingFor = null;
                Sound.Play("cancel");
                Draw();
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        var row = rows[index];
        if (e.IsActionPressed("ui_up", allowEcho: true) || e.IsActionPressed("move_up", allowEcho: true)) index = (index + rows.Count - 1) % rows.Count;
        else if (e.IsActionPressed("ui_down", allowEcho: true) || e.IsActionPressed("move_down", allowEcho: true)) index = (index + 1) % rows.Count;
        else if ((e.IsActionPressed("ui_left", allowEcho: true) || e.IsActionPressed("move_left", allowEcho: true)) && row.Change is { } less) less(-1);
        else if ((e.IsActionPressed("ui_right", allowEcho: true) || e.IsActionPressed("move_right", allowEcho: true)) && row.Change is { } more) more(1);
        else if ((e.IsActionPressed("interact") || e.IsActionPressed("ui_accept")) && row.Use is { } use) { Sound.Play("confirm"); use(); }
        else if (e.IsActionPressed("ui_cancel") || e.IsActionPressed("menu"))
        {
            Sound.Play("cancel");
            if (keys) ShowMain();
            else Close();
        }
        else return;
        GetViewport().SetInputAsHandled();
        if (IsOpen) Draw();
    }

    void Close()
    {
        root.Visible = false;
        Controls.Unlock(this);
        var then = closed;
        closed = null;
        then?.Invoke();
    }
}
