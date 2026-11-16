using Godot;

namespace TallTales.Game;

/// <summary>
/// A thrown net over a party member while it holds them (see <see cref="Projectile"/>): drawn
/// over their body, shaking when they struggle, gone when they're free.
/// </summary>
public partial class NetWrap : Node2D
{
    static readonly Color Rope = new("d8c8a0");
    static readonly Color RopeDark = new("9a8660");
    static readonly Color Weight = new("7a7064");

    /// <summary>Seconds left before it falls away.</summary>
    public double Seconds { get; set; }

    float shake;

    public override void _Ready() => ZIndex = 1;

    public void Shake() => shake = 0.15f;

    public override void _Process(double delta)
    {
        Seconds -= delta;
        shake = Math.Max(0, shake - (float)delta);
        if (Seconds <= 0) QueueFree();
        Position = new Vector2(shake > 0 ? (Time.GetTicksMsec() / 30 % 2 == 0 ? -1 : 1) : 0, 0);
        QueueRedraw();
    }

    public override void _Draw()
    {
        // A dome of mesh from the shoulders to the ground, weighted at the hem.
        const float top = -19, w = 9;
        for (var i = 0; i <= 4; i++)
        {
            var x = -w + i * w / 2;
            DrawLine(new Vector2(x * 0.5f, top), new Vector2(x, 0), Rope, 1);
        }
        for (var j = 0; j <= 3; j++)
        {
            var y = top + j * (-top / 3);
            var half = w * (0.5f + 0.5f * j / 3);
            DrawLine(new Vector2(-half, y), new Vector2(half, y), j == 3 ? RopeDark : Rope, 1);
        }
        for (var i = 0; i < 5; i++)
            DrawCircle(new Vector2(-w + i * w / 2, 0), 1.2f, Weight);
    }
}
