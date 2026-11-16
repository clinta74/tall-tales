using Godot;

namespace TallTales.Game;

/// <summary>
/// The player's options, kept in <c>user://settings.cfg</c> apart from the saves: music and sound
/// volume, how fast text types, windowed or fullscreen, and any keys they've rebound.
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
        ("switch_next", "Switch next"), ("switch_prev", "Switch back"), ("tactics", "Tactics"), ("menu", "Menu"),
    ];

    // Music starts well under the effects, so it sits behind the game rather than on top of it.
    public static float MusicVolume { get; set; } = 0.5f;
    public static float SfxVolume { get; set; } = 0.8f;
    public static int TextSpeed { get; set; } = 1;
    public static bool Fullscreen { get; set; }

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
            TextSpeed = (int)config.GetValue("text", "speed", TextSpeed);
            Fullscreen = (bool)config.GetValue("display", "fullscreen", Fullscreen);
            foreach (var (action, _) in Rebindable)
            {
                var code = (long)config.GetValue("keys", action, 0L);
                if (code != 0) Bind(action, (Key)code, save: false);
            }
        }
        Apply();
    }

    /// <summary>Puts the volumes and window mode into effect.</summary>
    public static void Apply()
    {
        Sound.SetVolume(music: true, MusicVolume);
        Sound.SetVolume(music: false, SfxVolume);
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
        config.SetValue("text", "speed", TextSpeed);
        config.SetValue("display", "fullscreen", Fullscreen);
        foreach (var (action, _) in Rebindable)
        {
            var key = FirstKey(action);
            if (key is not null && (Defaults.GetValueOrDefault(action) is not { } d || d.PhysicalKeycode != key.PhysicalKeycode))
                config.SetValue("keys", action, (long)key.PhysicalKeycode);
        }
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

    /// <summary>A key's name for the options screen.</summary>
    public static string KeyName(string action) =>
        FirstKey(action) is { } key ? OS.GetKeycodeString(key.PhysicalKeycode) : "-";
}
