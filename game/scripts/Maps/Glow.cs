using Godot;

namespace TallTales.Game;

/// <summary>Soft round 2D lights, for campfires and the party's lantern.</summary>
public static class Glow
{
    static Texture2D? texture;

    /// <summary>A round falloff, bright in the middle and gone at the edge.</summary>
    public static Texture2D Texture => texture ??= new GradientTexture2D
    {
        Width = 128,
        Height = 128,
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(0.5f, 0f),
        Gradient = new Gradient
        {
            Offsets = [0f, 0.45f, 1f],
            Colors = [Colors.White, new Color(1, 1, 1, 0.45f), new Color(1, 1, 1, 0)],
        },
    };

    /// <summary>A light <paramref name="radius"/> world units across its glow.</summary>
    public static PointLight2D Light(Color colour, float radius, float energy = 1f) => new()
    {
        Texture = Texture,
        Color = colour,
        Energy = energy,
        TextureScale = radius * 2 / 128f,
        BlendMode = Light2D.BlendModeEnum.Add,
    };
}

/// <summary>
/// The light the party carries on a dark map: it follows whoever is being steered and is only lit
/// when the map's light is dim.
/// </summary>
public partial class Lantern : Node2D
{
    PointLight2D light = null!;

    public Func<Node2D?>? Follow { get; set; }

    public bool Lit
    {
        get => light.Visible;
        set => light.Visible = value;
    }

    public override void _Ready()
    {
        light = Glow.Light(new Color(1f, 0.86f, 0.6f), 120, 1.2f);
        light.Visible = false;
        AddChild(light);
    }

    public override void _Process(double delta)
    {
        if (Follow?.Invoke() is { } target && IsInstanceValid(target)) GlobalPosition = target.GlobalPosition + new Vector2(0, -8);
        var t = Time.GetTicksMsec() / 1000f;
        light.Energy = 1.15f + 0.06f * Mathf.Sin(t * 5.3f);
    }
}
