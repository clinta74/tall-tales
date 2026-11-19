using Godot;
using TallTales.Core.Combat;

namespace TallTales.Game;

/// <summary>
/// Something thrown at the party (see <see cref="ThrowDef"/>): an agropelter's branch, tumbling
/// end over end, or a wrangler's net, opening as it flies. It goes in a low arc along the ground
/// with its shadow under it, hits the first party member in its way, and is stopped by anything
/// solid. Dodging through it, or stepping aside, is the answer.
/// </summary>
public partial class Projectile : Node2D
{
    /// <summary>How high it rises over a full-range throw, in pixels.</summary>
    const float Peak = 14;

    /// <summary>How far past its range it carries before it falls, as a share of the range.</summary>
    const float Carry = 1.25f;

    ThrowDef def = null!;
    Vector2 direction;
    int attack;
    float travelled;
    float spin;
    bool spent;
    Hitbox? hitbox;
    float? landsAt;
    Node2D body = null!;

    /// <summary>Throws <paramref name="def"/> from <paramref name="from"/> (the thrower's feet) along <paramref name="direction"/>.</summary>
    /// <param name="landsAt">
    /// In a battle, where the throw's already decided: it lands this far off and hurts nobody by
    /// itself (the battle applies the blow). Null for a real throw that hits whoever it meets.
    /// </param>
    public static Projectile Throw(Node parent, Vector2 from, Vector2 direction, ThrowDef def, int attack, float? landsAt = null)
    {
        var p = new Projectile { def = def, direction = direction.Normalized(), attack = attack, GlobalPosition = from, ZIndex = 1, landsAt = landsAt };
        parent.AddChild(p);
        p.GlobalPosition = from;
        Sound.Play("throw", -4);
        return p;
    }

    public override void _Ready()
    {
        body = new ThrownBody { Kind = def.Kind };
        AddChild(body);
        if (landsAt is not null) return;
        hitbox = Hitbox.Create(PhysicsLayers.PartyHurt);
        AddChild(hitbox);
        var radius = def.Kind == "net" ? 8 : 6;
        hitbox.Begin(new CircleShape2D { Radius = radius }, new Transform2D(0, new Vector2(0, -8)),
            () => new Hit(def.Power, attack, def.Kind == "net" ? 30 : 110, GlobalPosition - direction * 8, Stuns: def.Holds));
        hitbox.Landed += target =>
        {
            if (def.Holds > 0) Sound.Play("snare", -2);
            Spend(fall: false);
        };
    }

    public override void _PhysicsProcess(double delta)
    {
        if (spent) return;
        var dt = (float)delta;
        var step = direction * def.Speed * dt;
        // Stopped by walls, trees and rocks (whatever the party can't walk through).
        var space = GetWorld2D().DirectSpaceState;
        var ray = PhysicsRayQueryParameters2D.Create(GlobalPosition, GlobalPosition + step, PhysicsLayers.World);
        if (space.IntersectRay(ray) is { Count: > 0 } wall)
        {
            GlobalPosition = (Vector2)wall["position"] - direction * 2;
            Spend(fall: true);
            return;
        }
        GlobalPosition += step;
        travelled += step.Length();

        var reach = landsAt ?? def.Range * Carry;
        var t = Math.Clamp(travelled / reach, 0, 1);
        body.Position = new Vector2(0, -6 - 4 * Peak * t * (1 - t));
        spin += dt * (def.Kind == "net" ? 3 : 14);
        body.Rotation = def.Kind == "net" ? 0.25f * Mathf.Sin(spin) : spin;
        if (body is ThrownBody b) b.Open = def.Kind == "net" ? Math.Min(1, 0.35f + t * 2) : 1;
        QueueRedraw();
        if (travelled >= reach) Spend(fall: true);
    }

    /// <summary>It hit someone, or the ground, or a wall: it drops, and fades.</summary>
    void Spend(bool fall)
    {
        if (spent) return;
        spent = true;
        hitbox?.End();
        var tween = CreateTween();
        if (fall) tween.TweenProperty(body, "position:y", -1f, 0.12);
        tween.TweenInterval(fall ? 0.35 : 0.05);
        tween.TweenProperty(this, "modulate:a", 0f, 0.25);
        tween.TweenCallback(Callable.From(QueueFree));
    }

    public override void _Draw()
    {
        // Its shadow, on the ground under it, smaller the higher it flies.
        var height = -body.Position.Y;
        var w = Math.Max(3, 7 - height * 0.15f);
        DrawSetTransform(Vector2.Zero, 0, new Vector2(1, 0.45f));
        DrawCircle(Vector2.Zero, w, new Color(0, 0, 0, 0.3f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>The thing in the air, drawn by hand.</summary>
    partial class ThrownBody : Node2D
    {
        public string Kind { get; set; } = "branch";

        /// <summary>How far a net has opened, 0 to 1.</summary>
        public float Open { get; set; } = 1;

        static readonly Color Bark = new("6b4a2b");
        static readonly Color BarkLight = new("8f6a3f");
        static readonly Color Leaf = new("4f7a32");
        static readonly Color Rope = new("d8c8a0");
        static readonly Color RopeDark = new("9a8660");

        public override void _Process(double delta) => QueueRedraw();

        public override void _Draw()
        {
            if (Kind == "net") DrawNet();
            else DrawBranch();
        }

        void DrawBranch()
        {
            DrawLine(new Vector2(-7, 0), new Vector2(7, 0), Bark, 2);
            DrawLine(new Vector2(-6, -1), new Vector2(5, -1), BarkLight, 1);
            DrawLine(new Vector2(-2, 0), new Vector2(-5, -4), Bark, 1);
            DrawLine(new Vector2(3, 0), new Vector2(6, 4), Bark, 1);
            DrawCircle(new Vector2(-5, -5), 1.6f, Leaf);
            DrawCircle(new Vector2(6, 5), 1.6f, Leaf);
            DrawCircle(new Vector2(8, 0), 1.4f, Leaf);
        }

        void DrawNet()
        {
            var r = 3 + 6 * Open;
            // The weighted rim, then the mesh across it.
            DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 14, RopeDark, 1.5f);
            for (var i = -2; i <= 2; i++)
            {
                var o = i * r / 2.5f;
                var half = Mathf.Sqrt(Math.Max(0, r * r - o * o));
                DrawLine(new Vector2(o, -half), new Vector2(o, half), Rope, 1);
                DrawLine(new Vector2(-half, o), new Vector2(half, o), Rope, 1);
            }
            for (var i = 0; i < 6; i++)
                DrawCircle(Vector2.FromAngle(i * Mathf.Tau / 6) * r, 1.2f, new Color("7a7064"));
        }
    }
}
