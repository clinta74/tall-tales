using Godot;

namespace TallTales.Game;

/// <summary>The look of a tech going off: a ring for things that hit all round, a saw between two combo partners.</summary>
public partial class TechFlash : Node2D
{
    public enum Kind { Ring, HealRing, Saw, Rope }

    Kind kind;
    float radius;
    Vector2 to;
    double left, total;

    /// <summary>A ring growing out to <paramref name="reach"/> around a spot.</summary>
    public static void Ring(Node parent, Vector2 at, float reach, bool heal, double seconds) =>
        Spawn(parent, at, heal ? Kind.HealRing : Kind.Ring, reach, Vector2.Zero, seconds);

    /// <summary>A saw blade working back and forth between two spots.</summary>
    public static void Saw(Node parent, Vector2 from, Vector2 to, double seconds) =>
        Spawn(parent, from, Kind.Saw, 0, to - from, seconds);

    /// <summary>A lasso thrown from one spot out to another, and hauled back.</summary>
    public static void Rope(Node parent, Vector2 from, Vector2 to, double seconds) =>
        Spawn(parent, from, Kind.Rope, 0, to - from, seconds);

    static void Spawn(Node parent, Vector2 at, Kind kind, float radius, Vector2 to, double seconds)
    {
        var flash = new TechFlash { kind = kind, radius = radius, to = to, total = seconds, left = seconds, ZIndex = 6 };
        parent.AddChild(flash);
        flash.GlobalPosition = at;
    }

    public override void _Process(double delta)
    {
        left -= delta;
        if (left <= 0) QueueFree();
        else QueueRedraw();
    }

    public override void _Draw()
    {
        var t = (float)(1 - left / total);
        var fade = 1 - t * t;
        switch (kind)
        {
            case Kind.Ring:
                DrawArc(new Vector2(0, -7), radius * Mathf.Min(1, 0.4f + t * 1.5f), 0, Mathf.Tau, 32, new Color(1, 1, 0.85f, 0.9f * fade), 3);
                DrawArc(new Vector2(0, -7), radius * Mathf.Min(1, 0.2f + t * 1.5f) - 4, 0, Mathf.Tau, 32, new Color(1, 1, 1, 0.5f * fade), 2);
                break;
            case Kind.HealRing:
                DrawArc(new Vector2(0, -2), radius * Mathf.Min(1, 0.2f + t * 1.2f), 0, Mathf.Tau, 40, new Color(0.55f, 1, 0.55f, 0.8f * fade), 2);
                for (var i = 0; i < 8; i++)
                {
                    var a = i * Mathf.Tau / 8 + t * 2;
                    var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.5f) * radius * 0.6f - new Vector2(0, 10 + t * 18);
                    DrawRect(new Rect2(p - Vector2.One, new Vector2(2, 2)), new Color(0.75f, 1, 0.75f, fade));
                }
                break;
            case Kind.Rope:
            {
                // Out to its full length in the first half, back in the second.
                var reach = t < 0.5f ? t * 2 : 2 - t * 2;
                var end = to * reach;
                var rope = new Color("6a4422");
                var sag = new Vector2(0, 4 * Mathf.Sin(reach * Mathf.Pi));
                DrawPolyline([Vector2.Zero, end / 2 + sag, end], rope, 2);
                DrawArc(end, 5, 0, Mathf.Tau, 12, rope, 2);
                break;
            }
            case Kind.Saw:
                // A toothed blade between the two, its teeth running back and forth.
                var a2 = new Vector2(0, -8);
                var b = to + new Vector2(0, -8);
                var along = (b - a2).Normalized();
                var across = new Vector2(-along.Y, along.X);
                var length = a2.DistanceTo(b);
                var shift = Mathf.Sin(t * 40) * 3;
                var points = new List<Vector2>();
                for (var d = 0f; d <= length; d += 3)
                    points.Add(a2 + along * d + across * (((int)((d + shift) / 3) % 2 == 0) ? 3 : -1));
                DrawLine(a2, b, new Color(0.75f, 0.78f, 0.82f, fade), 3);
                if (points.Count > 1) DrawPolyline(points.ToArray(), new Color(1, 1, 1, fade), 1);
                break;
        }
    }
}
