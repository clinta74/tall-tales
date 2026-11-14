using Godot;
using TallTales.Core.Movement;

namespace TallTales.Game;

/// <summary>
/// Plays a character sheet: 4 walk frames across (stand, step, stand, other step) by 4 facings
/// down, in <see cref="Facing"/> order, with the feet a twelfth of a frame above its bottom, at the
/// node's origin. A frame covers 16x24 world units whatever its size in texels: a 32x48 frame is
/// the usual, and something drawn bigger in game (a boss) has a sheet rendered bigger to match,
/// so it stays crisp. A soft shadow sits under the feet.
/// </summary>
public partial class CharacterSprite : AnimatedSprite2D
{
    const int Frames = 4;
    const float WalkFps = 8;

    /// <summary>World units across a frame.</summary>
    public const float WorldWidth = 16;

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
    bool down;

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

    public override void _Ready()
    {
        Centered = false;
        flashMaterial = new ShaderMaterial { Shader = FlashShader };
        Material = flashMaterial;
        AddChild(new Sprite2D { Name = "Shadow", Texture = Shadow(), ShowBehindParent = true, Position = new Vector2(0, -1) });
        Rebuild();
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

    public override void _Process(double delta)
    {
        if (flashLeft <= 0) return;
        flashLeft -= delta;
        flashMaterial.SetShaderParameter("flash", flashLeft > 0 ? 1f : 0f);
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
            // Turned on its side about the feet, then shifted so the body lies across them.
            Rotation = down ? -Mathf.Pi / 2 : 0;
            if (GetNodeOrNull<Sprite2D>("Shadow") is { } shadow) shadow.Visible = !down;
            Position = down ? new Vector2(10, -4) : Vector2.Zero;
            Modulate = down ? new Color(0.75f, 0.7f, 0.7f) : Colors.White;
            if (down) Pose(Facing, walking: false);
        }
    }

    /// <summary>Faces a direction, walking or standing.</summary>
    public void Pose(Facing facing, bool walking)
    {
        Facing = facing;
        var animation = AnimationName(facing, walking);
        if (SpriteFrames is not null && Animation != animation) Play(animation);
    }

    void Rebuild()
    {
        if (sheet is null) return;
        frameWidth = sheet.GetWidth() / Frames;
        frameHeight = sheet.GetHeight() / Frames;
        var texels = WorldWidth / frameWidth;
        Scale = new Vector2(texels, texels);
        Offset = new Vector2(-frameWidth / 2, -(frameHeight - frameHeight / 12));
        // The shadow's texels are half a world unit, like a 32-wide sheet's.
        if (GetNodeOrNull<Sprite2D>("Shadow") is { } shadow) shadow.Scale = Vector2.One * (0.5f / texels);
        var frames = new SpriteFrames();
        frames.RemoveAnimation("default");
        foreach (var facing in Enum.GetValues<Facing>())
        {
            var row = (int)facing;
            var idle = AnimationName(facing, walking: false);
            frames.AddAnimation(idle);
            frames.AddFrame(idle, Cell(0, row));

            var walk = AnimationName(facing, walking: true);
            frames.AddAnimation(walk);
            frames.SetAnimationSpeed(walk, WalkFps);
            for (var column = 0; column < Frames; column++) frames.AddFrame(walk, Cell(column, row));
        }
        SpriteFrames = frames;
        Animation = "";
        Pose(Facing, walking: false);
    }

    AtlasTexture Cell(int column, int row) =>
        new() { Atlas = sheet, Region = new Rect2(column * frameWidth, row * frameHeight, frameWidth, frameHeight) };

    /// <summary>One frame of a sheet: standing, facing <paramref name="facing"/>.</summary>
    public static AtlasTexture Still(Texture2D sheet, Facing facing = Facing.Down)
    {
        var (w, h) = (sheet.GetWidth() / Frames, sheet.GetHeight() / Frames);
        return new AtlasTexture { Atlas = sheet, Region = new Rect2(0, (int)facing * h, w, h) };
    }

    static StringName AnimationName(Facing facing, bool walking) => $"{(walking ? "walk" : "idle")}_{facing.ToString().ToLowerInvariant()}";
}
