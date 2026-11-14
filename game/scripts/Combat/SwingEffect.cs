using Godot;

namespace TallTales.Game;

/// <summary>The white arc of a weapon swing, swept across the way the attacker faces.</summary>
public partial class SwingEffect : Node2D
{
    /// <summary>Where the swing is centred, relative to the feet: about chest height.</summary>
    static readonly Vector2 Centre = new(0, -8);
    const float Sweep = 2.2f;

    double left, total;
    float angle, radius;

    public override void _Ready()
    {
        ZIndex = 5;
        Visible = false;
    }

    /// <param name="reach">Radius of the arc; the default suits a sword swing.</param>
    public void Play(Vector2 direction, double seconds, bool heavy, float? reach = null)
    {
        Sound.Play("swing", heavy ? -2 : -5, 0.12f);
        angle = direction.Angle();
        radius = reach ?? (heavy ? 16 : 13);
        total = left = seconds;
        Visible = true;
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!Visible) return;
        left -= delta;
        if (left <= 0) Visible = false;
        QueueRedraw();
    }

    public override void _Draw()
    {
        var t = (float)Mathf.Clamp(1 - left / total, 0, 1);
        var start = angle - Sweep / 2;
        // The blade sweeps across quickly, leaving a trail that shortens and fades.
        var head = start + Sweep * Mathf.Min(1, t * 2f);
        var tail = Mathf.Max(start, head - 1.6f + t * 1.2f);
        if (head <= tail) return;
        var fade = 1 - Mathf.Max(0, t - 0.5f) / 0.5f;
        DrawArc(Centre, radius, tail, head, 12, new Color(1, 1, 1, 0.95f * fade), 4);
        DrawArc(Centre, radius - 3, tail + 0.25f, head, 12, new Color(1, 0.95f, 0.7f, 0.7f * fade), 2);
    }
}
