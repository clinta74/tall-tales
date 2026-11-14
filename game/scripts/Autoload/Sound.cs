using Godot;

namespace TallTales.Game;

/// <summary>
/// Music and sound effects. Music crossfades from one looping track to the next; effects play
/// from a small pool of players so they can overlap, and the same effect asked for twice in a
/// moment only plays once. Both have their own bus, so their volumes can be set apart. Menus get
/// their clicks here too, so every screen sounds the same without each one asking.
/// </summary>
public partial class Sound : Node
{
    const string MusicBus = "Music";
    const string SfxBus = "Sfx";
    const double FadeTime = 0.9;

    static Sound? instance;

    readonly List<AudioStreamPlayer> pool = new();
    readonly Dictionary<string, AudioStream?> streams = new();
    readonly Dictionary<string, ulong> lastPlayed = new();
    AudioStreamPlayer musicA = null!, musicB = null!;
    string? track;

    /// <summary>Turns off the menu clicks while a screen uses the same buttons for something else (paddling).</summary>
    public static bool MenuClicks { get; set; } = true;

    public override void _EnterTree()
    {
        instance = this;
        ProcessMode = ProcessModeEnum.Always;
        foreach (var bus in new[] { MusicBus, SfxBus })
        {
            if (AudioServer.GetBusIndex(bus) >= 0) continue;
            AudioServer.AddBus();
            var index = AudioServer.BusCount - 1;
            AudioServer.SetBusName(index, bus);
            AudioServer.SetBusSend(index, "Master");
        }
        for (var i = 0; i < 10; i++)
        {
            var player = new AudioStreamPlayer { Bus = SfxBus };
            AddChild(player);
            pool.Add(player);
        }
        musicA = new AudioStreamPlayer { Bus = MusicBus };
        musicB = new AudioStreamPlayer { Bus = MusicBus };
        AddChild(musicA);
        AddChild(musicB);
    }

    public override void _Ready() => GetViewport().GuiFocusChanged += _ => Play("move");

    /// <summary>Plays an effect from <c>assets/audio/sfx</c>, with its pitch nudged a little so repeats don't drone.</summary>
    public static void Play(string name, float volumeDb = 0, float wobble = 0.05f)
    {
        if (instance is not { } s || s.Load($"res://assets/audio/sfx/{name}.wav") is not { } stream) return;
        var now = Time.GetTicksMsec();
        if (s.lastPlayed.TryGetValue(name, out var then) && now - then < 45) return;
        s.lastPlayed[name] = now;
        var player = s.pool.FirstOrDefault(p => !p.Playing) ?? s.pool[0];
        player.Stream = stream;
        player.VolumeDb = volumeDb;
        player.PitchScale = 1 + (float)GD.RandRange(-wobble, wobble);
        player.Play();
    }

    /// <summary>Crossfades to a track from <c>assets/audio/music</c>; null fades out. The same track carries on.</summary>
    public static void Music(string? name)
    {
        if (instance is not { } s || s.track == name) return;
        s.track = name;
        var from = s.musicA.Playing ? s.musicA : s.musicB;
        var to = from == s.musicA ? s.musicB : s.musicA;
        if (from.Playing)
        {
            var fade = s.CreateTween();
            fade.TweenProperty(from, "volume_db", -60f, FadeTime);
            fade.TweenCallback(Callable.From(from.Stop));
        }
        if (name is null || s.Load($"res://assets/audio/music/{name}.wav") is not AudioStreamWav stream) return;
        Loop(stream);
        to.Stream = stream;
        to.VolumeDb = -60;
        to.Play();
        s.CreateTween().TweenProperty(to, "volume_db", 0f, FadeTime);
    }

    /// <summary>Sets a bus's volume from 0 (silent) to 1 (full).</summary>
    public static void SetVolume(bool music, float level)
    {
        var bus = AudioServer.GetBusIndex(music ? MusicBus : SfxBus);
        if (bus < 0) return;
        AudioServer.SetBusVolumeDb(bus, Mathf.LinearToDb(Mathf.Max(level, 0.0001f)));
        AudioServer.SetBusMute(bus, level <= 0.001f);
    }

    static void Loop(AudioStreamWav wav)
    {
        if (wav.LoopMode != AudioStreamWav.LoopModeEnum.Disabled) return;
        wav.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
        wav.LoopBegin = 0;
        wav.LoopEnd = (int)(wav.GetLength() * wav.MixRate);
    }

    AudioStream? Load(string path)
    {
        if (!streams.TryGetValue(path, out var stream))
            streams[path] = stream = ResourceLoader.Exists(path) ? GD.Load<AudioStream>(path) : null;
        return stream;
    }

    public override void _Input(InputEvent e)
    {
        if (!MenuClicks || e.IsEcho()) return;
        var focus = GetViewport().GuiGetFocusOwner();
        if (focus is BaseButton && focus.IsVisibleInTree() && e.IsActionPressed("ui_accept")) Play("confirm");
        else if ((focus?.IsVisibleInTree() ?? false) && e.IsActionPressed("ui_cancel")) Play("cancel");
        else if (focus is null && GetTree().Paused && Menuing(e)) Play("move");
    }

    /// <summary>Up or down in one of the game's own lists (the tech menu, a shop).</summary>
    static bool Menuing(InputEvent e) =>
        e.IsActionPressed("ui_up") || e.IsActionPressed("ui_down") || e.IsActionPressed("move_up") || e.IsActionPressed("move_down");
}
