using Godot;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>What a character is doing, beyond standing and walking.</summary>
public enum Act { Attack, Cast, Hurt }

/// <summary>
/// Plays a character sheet rendered by the art tool. The sheet is <see cref="Columns"/> frames
/// across; down it go the <see cref="Animations"/> in order, each a row per facing (in
/// <see cref="Facing"/> order). The feet sit four texels above its bottom (scaled with the sheet),
/// at the node's origin. A frame is 32 world units tall whatever its size in texels: people are
/// 32x64, critters 48x64 (the top of a frame is headroom for hats and swings), and anything drawn
/// bigger in game (a boss) has its sheet rendered bigger to match, so it stays crisp. A soft shadow sits under the feet.
/// <para>
/// Standing loops a slow breathing idle; walking loops the walk. <see cref="Perform"/> runs an attack,
/// cast or flinch once over a given time and then goes back; <see cref="Hold"/> freezes on one of
/// its frames (a wind-up) until <see cref="Release"/>. <see cref="Down"/> lies them down.
/// </para>
/// </summary>
public partial class CharacterSprite : AnimatedSprite2D
{
    public const int Columns = 8;

    /// <summary>The animations on a sheet, in order, and how many frames each has. Matches the art tool.</summary>
    public static readonly (string Name, int Frames)[] Animations =
        [("idle", 4), ("walk", 8), ("attack", 4), ("cast", 2), ("hurt", 1), ("down", 1)];

    const float IdleFps = 3.5f, WalkFps = 12;

    /// <summary>World units down a frame.</summary>
    public const float WorldHeight = 32;

    /// <summary>A frame's height in texels, in a sheet drawn at the usual size, and where the feet are in it.</summary>
    const int BaseHeight = 64, FootTexels = 4;

    static Texture2D? shadowTexture;

    int frameWidth = 32, frameHeight = 48;

    public static string SheetPath(string look) => $"res://assets/sprites/characters/{look}.png";

    /// <summary>Washes the sprite towards white by <c>flash</c>, for the blink of a hit.</summary>
    static readonly Shader FlashShader = new()
    {
        Code = """
            shader_type canvas_item;
            uniform float flash : hint_range(0.0, 1.0) = 0.0;
            void fragment() {
                vec4 c = texture(TEXTURE, UV) * COLOR;
                COLOR = vec4(mix(c.rgb, vec3(1.0), flash), c.a);
            }
            """,
    };

    ShaderMaterial flashMaterial = null!;
    double flashLeft;
    bool down, walking;

    // A one-off act: which, how far through, how long, the frame it starts on, and a frame to hold.
    Act? act;
    double actTime, actLength;
    int actFrom;
    int? held;

    Texture2D? sheet;

    [Export]
    public Texture2D? Sheet
    {
        get => sheet;
        set
        {
            sheet = value;
            if (IsInsideTree()) Rebuild();
        }
    }

    public Facing Facing { get; private set; } = Facing.Down;

    /// <summary>Whether an attack, cast or flinch is playing or held.</summary>
    public bool IsActing => act is not null;

    public override void _Ready()
    {
        Centered = false;
        flashMaterial = new ShaderMaterial { Shader = FlashShader };
        Material = flashMaterial;
        AddChild(new Sprite2D { Name = "Shadow", Texture = Shadow(), ShowBehindParent = true, Position = new Vector2(0, -1) });
        Rebuild();
    }

    public override void _Process(double delta)
    {
        if (flashLeft > 0)
        {
            flashLeft -= delta;
            flashMaterial.SetShaderParameter("flash", flashLeft > 0 ? 1f : 0f);
        }
        if (act is { } current && !down)
        {
            if (held is null) actTime += delta;
            if (held is null && actTime >= actLength)
            {
                act = null;
                Loop();
                return;
            }
            var frames = FramesOf(current);
            var frame = held ?? Math.Min(frames - 1, actFrom + (int)(actTime / actLength * (frames - actFrom)));
            Freeze(AnimationName(current.ToString().ToLowerInvariant(), Facing), frame);
        }
    }

    /// <summary>A soft dark ellipse for under a character's feet.</summary>
    static Texture2D Shadow()
    {
        if (shadowTexture is not null) return shadowTexture;
        const int w = 24, h = 9;
        var image = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        for (var y = 0; y < h; y++)
            for (var x = 0; x < w; x++)
            {
                var dx = (x + 0.5f - w / 2f) / (w / 2f);
                var dy = (y + 0.5f - h / 2f) / (h / 2f);
                var d = dx * dx + dy * dy;
                if (d < 1) image.SetPixel(x, y, new Color(0.08f, 0.06f, 0.14f, d < 0.5f ? 0.38f : 0.24f));
            }
        return shadowTexture = ImageTexture.CreateFromImage(image);
    }

    /// <summary>Goes white for a moment.</summary>
    public void Flash(double seconds = 0.1)
    {
        flashLeft = seconds;
        flashMaterial.SetShaderParameter("flash", 1f);
    }

    /// <summary>Lying on the ground, knocked out.</summary>
    public bool Down
    {
        get => down;
        set
        {
            down = value;
            act = null;
            held = null;
            if (down) Freeze(AnimationName("down", Facing), 0);
            else Loop();
        }
    }

    /// <summary>Faces a direction, walking or standing. An act in progress keeps playing, turned to match.</summary>
    public void Pose(Facing facing, bool walking)
    {
        Facing = facing;
        this.walking = walking;
        if (!down && act is null) Loop();
    }

    /// <summary>Plays an act once over <paramref name="seconds"/>, from frame <paramref name="from"/>, then goes back to standing or walking.</summary>
    public void Perform(Act what, double seconds, int from = 0)
    {
        if (down) return;
        act = what;
        actTime = 0;
        actLength = Math.Max(0.05, seconds);
        actFrom = Math.Clamp(from, 0, FramesOf(what) - 1);
        held = null;
    }

    /// <summary>Holds one frame of an act (a wind-up) until <see cref="Release"/> or another act.</summary>
    public void Hold(Act what, int frame)
    {
        if (down) return;
        act = what;
        held = Math.Clamp(frame, 0, FramesOf(what) - 1);
    }

    /// <summary>Lets go of a held or playing act.</summary>
    public void Release()
    {
        if (act is null) return;
        act = null;
        held = null;
        if (!down) Loop();
    }

    /// <summary>Plays the idle or walk loop for the current facing.</summary>
    void Loop()
    {
        if (SpriteFrames is null) return;
        var animation = AnimationName(walking ? "walk" : "idle", Facing);
        if (Animation != animation || !IsPlaying())
        {
            // Keep the step in time when turning mid-walk; start idles somewhere different each time.
            var keep = Animation.ToString().StartsWith(walking ? "walk" : "idle") ? Frame : (int)(GD.Randi() % 4);
            Play(animation);
            Frame = keep % SpriteFrames.GetFrameCount(animation);
        }
    }

    void Freeze(StringName animation, int frame)
    {
        if (SpriteFrames is null) return;
        if (Animation != animation) Animation = animation;
        Stop();
        Frame = frame;
    }

    static int FramesOf(Act what) => Animations.First(a => a.Name == what.ToString().ToLowerInvariant()).Frames;

    void Rebuild()
    {
        if (sheet is null) return;
        var facings = FacingsOf(sheet);
        frameWidth = sheet.GetWidth() / Columns;
        frameHeight = sheet.GetHeight() / (Animations.Length * facings);
        var texels = WorldHeight / frameHeight;
        Scale = new Vector2(texels, texels);
        // Feet stand FootTexels up from the bottom of the frame (in an unscaled sheet).
        Offset = new Vector2(-frameWidth / 2, -(frameHeight - frameHeight * FootTexels / BaseHeight));
        // The shadow's texels are half a world unit, like a usual sheet's.
        if (GetNodeOrNull<Sprite2D>("Shadow") is { } shadow) shadow.Scale = Vector2.One * (0.5f / texels);

        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        for (var a = 0; a < Animations.Length; a++)
        {
            var (name, count) = Animations[a];
            foreach (var facing in Enum.GetValues<Facing>())
            {
                var animation = AnimationName(name, facing);
                frames.AddAnimation(animation);
                frames.SetAnimationSpeed(animation, name == "walk" ? WalkFps : IdleFps);
                frames.SetAnimationLoopMode(animation, name is "idle" or "walk" ? SpriteFrames.LoopMode.Linear : SpriteFrames.LoopMode.None);
                var row = a * facings + RowOf(facing, facings);
                for (var column = 0; column < count; column++) frames.AddFrame(animation, Cell(column, row));
            }
        }
        SpriteFrames = frames;
        Animation = "";
        if (down) Freeze(AnimationName("down", Facing), 0);
        else Loop();
    }

    AtlasTexture Cell(int column, int row) =>
        new() { Atlas = sheet, Region = new Rect2(column * frameWidth, row * frameHeight, frameWidth, frameHeight) };

    /// <summary>One frame of a sheet: standing, facing <paramref name="facing"/>.</summary>
    public static AtlasTexture Still(Texture2D sheet, Facing facing = Facing.Down)
    {
        var size = FrameSize(sheet);
        return new AtlasTexture { Atlas = sheet, Region = new Rect2(0, RowOf(facing, FacingsOf(sheet)) * size.Y, size.X, size.Y) };
    }

    /// <summary>The size of one frame of a sheet, in texels.</summary>
    public static Vector2I FrameSize(Texture2D sheet) =>
        new(sheet.GetWidth() / Columns, sheet.GetHeight() / (Animations.Length * FacingsOf(sheet)));

    /// <summary>
    /// How many facings a sheet holds: eight, or four for a sheet drawn before the diagonals. Told
    /// apart by shape: a four-facing frame is never more than twice as tall as it is wide (people
    /// are 32x64, critters 48x64), and read as four-facing, an eight-facing sheet's frames would be.
    /// </summary>
    public static int FacingsOf(Texture2D sheet) =>
        sheet.GetHeight() / (Animations.Length * 4f) / (sheet.GetWidth() / (float)Columns) > 2.2f ? 8 : 4;

    /// <summary>The row of a facing within an animation's block: on a four-facing sheet, a diagonal shows side-on.</summary>
    static int RowOf(Facing facing, int facings) => (int)(facings == 8 ? facing : facing.Cardinal());

    static StringName AnimationName(string name, Facing facing) => $"{name}_{facing.ToString().ToLowerInvariant()}";
}
