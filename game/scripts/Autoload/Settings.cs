using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Options;

namespace TallTales.Game;

/// <summary>
/// The player's options, kept in <c>user://settings.cfg</c> apart from the saves: music, sound and
/// voice volume, whether lines are spoken, how fast text types, windowed or fullscreen, any keys they've rebound, and what the
/// mouse buttons do.
/// </summary>
public partial class Settings : Node
{
    /// <summary>Beside the saves when a test run moves those (<c>--save-dir</c>), so tests leave the player's options alone.</summary>
    static string File =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--save-dir="))?["--save-dir=".Length..] is { } dir
            ? $"{dir}/settings.cfg" : "user://settings.cfg";

    /// <summary>Text speeds, slowest first, in characters a second (0: the whole line at once).</summary>
    public static readonly (string Name, float Speed)[] TextSpeeds = [("Slow", 25), ("Normal", 45), ("Fast", 90), ("Instant", 0)];

    /// <summary>The actions the player can rebind, and what they're called in the options.</summary>
    public static readonly (string Action, string Name)[] Rebindable =
    [
        ("move_up", "Up"), ("move_down", "Down"), ("move_left", "Left"), ("move_right", "Right"),
        ("interact", "Talk / confirm"), ("attack", "Attack"), ("tech", "Techs"), ("dodge", "Dodge"),
        ("switch_next", "Switch next"), ("switch_prev", "Switch back"), ("pack", "Pack"), ("notebook", "Notebook"),
        ("tactics", "Tactics"), ("menu", "Pause"),
    ];

    // Music starts well under the effects, so it sits behind the game rather than on top of it.
    public static float MusicVolume { get; set; } = 0.5f;
    public static float SfxVolume { get; set; } = 0.8f;
    public static float VoiceVolume { get; set; } = 0.9f;

    /// <summary>Whether lines of dialogue are spoken aloud (those that have been recorded).</summary>
    public static bool Voices { get; set; } = true;
    public static int TextSpeed { get; set; } = 1;
    public static bool Fullscreen { get; set; }

    /// <summary>Whether a release build asks GitHub for a newer version at launch.</summary>
    public static bool CheckForUpdates { get; set; } = true;

    /// <summary>How hard the fighting is: how hard enemies hit and how much it takes to stagger them.</summary>
    public static Difficulty Difficulty { get; set; } = Difficulty.Normal;

    public static DifficultyRules Rules => DifficultyRules.For(Difficulty);

    /// <summary>Turn-based battles on the map (where they're being tried out), or real-time fights.</summary>
    public static FightStyle Fights { get; set; } = FightStyle.Turns;

    /// <summary>In a battle, whether time stops while a command is picked.</summary>
    public static BattleTime BattleTime { get; set; } = BattleTime.Wait;

    /// <summary>What each mouse button does on the field.</summary>
    public static MouseBindings Mouse { get; } = new();

    /// <summary>The mouse uses, and what they're called in the options.</summary>
    public static readonly (MouseUse Use, string Name)[] MouseUses =
        [(MouseUse.Move, "Walk / talk"), (MouseUse.Attack, "Attack"), (MouseUse.Tech, "Use tech"), (MouseUse.PickTech, "Pick tech")];

    /// <summary>Characters a second dialogue types out at; 0 shows each line at once.</summary>
    public static float CharactersPerSecond => TextSpeeds[Math.Clamp(TextSpeed, 0, TextSpeeds.Length - 1)].Speed;

    /// <summary>The keys as they were before any rebinding, for "reset".</summary>
    static readonly Dictionary<string, InputEventKey?> Defaults = new();

    public override void _Ready()
    {
        foreach (var (action, _) in Rebindable) Defaults[action] = FirstKey(action)?.Duplicate() as InputEventKey;
        var config = new ConfigFile();
        if (config.Load(File) == Error.Ok)
        {
            MusicVolume = (float)config.GetValue("audio", "music", MusicVolume);
            SfxVolume = (float)config.GetValue("audio", "sfx", SfxVolume);
            VoiceVolume = (float)config.GetValue("audio", "voice", VoiceVolume);
            Voices = (bool)config.GetValue("audio", "voices", Voices);
            TextSpeed = (int)config.GetValue("text", "speed", TextSpeed);
            Fullscreen = (bool)config.GetValue("display", "fullscreen", Fullscreen);
            CheckForUpdates = (bool)config.GetValue("game", "check_updates", CheckForUpdates);
            if (Enum.TryParse<Difficulty>((string)config.GetValue("game", "difficulty", Difficulty.ToString()), out var difficulty)) Difficulty = difficulty;
            if (Enum.TryParse<FightStyle>((string)config.GetValue("game", "fights", Fights.ToString()), out var fights)) Fights = fights;
            if (Enum.TryParse<BattleTime>((string)config.GetValue("game", "battle_time", BattleTime.ToString()), out var time)) BattleTime = time;
            foreach (var (action, _) in Rebindable)
            {
                var code = (long)config.GetValue("keys", action, 0L);
                if (code != 0) Bind(action, (Key)code, save: false);
            }
            foreach (var (use, _) in MouseUses)
                if (config.HasSectionKey("mouse", use.ToString()) && Enum.TryParse<MouseButtonChoice>((string)config.GetValue("mouse", use.ToString()), out var button))
                    Mouse.Bind(use, button);
        }
        Apply();
    }

    /// <summary>Puts the volumes and window mode into effect.</summary>
    public static void Apply()
    {
        // Scripted test runs (--steps) play silently, so they don't sound off while you work.
        var silent = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--steps="));
        Sound.SetVolume(music: true, silent ? 0 : MusicVolume);
        Sound.SetVolume(music: false, silent ? 0 : SfxVolume);
        Sound.SetVoiceVolume(silent ? 0 : VoiceVolume);
        // Headless test runs and the editor's embedded window keep their own mode.
        if (DisplayServer.GetName() == "headless") return;
        var want = Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
        if (DisplayServer.WindowGetMode() != want) DisplayServer.WindowSetMode(want);
    }

    public static void Save()
    {
        var config = new ConfigFile();
        config.SetValue("audio", "music", MusicVolume);
        config.SetValue("audio", "sfx", SfxVolume);
        config.SetValue("audio", "voice", VoiceVolume);
        config.SetValue("audio", "voices", Voices);
        config.SetValue("text", "speed", TextSpeed);
        config.SetValue("display", "fullscreen", Fullscreen);
        config.SetValue("game", "check_updates", CheckForUpdates);
        config.SetValue("game", "difficulty", Difficulty.ToString());
        config.SetValue("game", "fights", Fights.ToString());
        config.SetValue("game", "battle_time", BattleTime.ToString());
        foreach (var (action, _) in Rebindable)
        {
            var key = FirstKey(action);
            if (key is not null && (Defaults.GetValueOrDefault(action) is not { } d || d.PhysicalKeycode != key.PhysicalKeycode))
                config.SetValue("keys", action, (long)key.PhysicalKeycode);
        }
        foreach (var (use, button) in Mouse.All) config.SetValue("mouse", use.ToString(), button.ToString());
        config.Save(File);
    }

    /// <summary>The first keyboard key on an action: the one the options show and rebinding replaces.</summary>
    public static InputEventKey? FirstKey(string action) =>
        InputMap.HasAction(action) ? InputMap.ActionGetEvents(action).OfType<InputEventKey>().FirstOrDefault() : null;

    /// <summary>Puts <paramref name="key"/> on an action in place of its first key, taking it off any other action it was on.</summary>
    public static void Bind(string action, Key key, bool save = true)
    {
        foreach (var (other, _) in Rebindable)
            foreach (var e in InputMap.ActionGetEvents(other).OfType<InputEventKey>().Where(k => k.PhysicalKeycode == key).ToList())
                InputMap.ActionEraseEvent(other, e);
        if (FirstKey(action) is { } old) InputMap.ActionEraseEvent(action, old);
        var events = InputMap.ActionGetEvents(action).ToList();
        foreach (var e in events) InputMap.ActionEraseEvent(action, e);
        InputMap.ActionAddEvent(action, new InputEventKey { PhysicalKeycode = key });
        foreach (var e in events) InputMap.ActionAddEvent(action, e);
        if (save) Save();
    }

    /// <summary>Every rebindable action back on its first default key.</summary>
    public static void ResetKeys()
    {
        foreach (var (action, _) in Rebindable)
            if (Defaults.GetValueOrDefault(action) is { } key) Bind(action, key.PhysicalKeycode, save: false);
        Save();
    }

    /// <summary>Every mouse button back to what it did at first.</summary>
    public static void ResetMouse()
    {
        Mouse.Reset();
        Save();
    }

    /// <summary>Which of the choosable buttons a Godot mouse button is (both ways of the wheel are the wheel).</summary>
    public static MouseButtonChoice ChoiceOf(MouseButton button) => button switch
    {
        MouseButton.Left => MouseButtonChoice.Left,
        MouseButton.Right => MouseButtonChoice.Right,
        MouseButton.Middle => MouseButtonChoice.Middle,
        MouseButton.WheelUp or MouseButton.WheelDown => MouseButtonChoice.Wheel,
        MouseButton.Xbutton1 => MouseButtonChoice.Back,
        MouseButton.Xbutton2 => MouseButtonChoice.Forward,
        _ => MouseButtonChoice.Off,
    };

    /// <summary>The Godot button for a choice, to ask whether it's held down (None for the wheel and Off).</summary>
    public static MouseButton ButtonOf(MouseButtonChoice choice) => choice switch
    {
        MouseButtonChoice.Left => MouseButton.Left,
        MouseButtonChoice.Right => MouseButton.Right,
        MouseButtonChoice.Middle => MouseButton.Middle,
        MouseButtonChoice.Back => MouseButton.Xbutton1,
        MouseButtonChoice.Forward => MouseButton.Xbutton2,
        _ => MouseButton.None,
    };

    /// <summary>A mouse button's name for the options screen.</summary>
    public static string MouseName(MouseButtonChoice choice) => choice switch
    {
        MouseButtonChoice.Off => "-",
        MouseButtonChoice.Wheel => "Wheel",
        MouseButtonChoice.Back => "Back button",
        MouseButtonChoice.Forward => "Forward button",
        _ => $"{choice} click",
    };

    /// <summary>A key's name for the options screen.</summary>
    public static string KeyName(string action) =>
        FirstKey(action) is { } key ? OS.GetKeycodeString(key.PhysicalKeycode) : "-";
}
