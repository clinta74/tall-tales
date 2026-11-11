using Godot;

namespace TallTales.Game;

/// <summary>
/// The part of an attack that can hit. While a swing is live it lands on every <see cref="Hurtbox"/>
/// it overlaps, once each per swing.
/// </summary>
public partial class Hitbox : Area2D
{
    readonly HashSet<Hurtbox> struck = new();
    RectangleShape2D rect = null!;
    CollisionShape2D shape = null!;
    Func<Hit>? hit;

    /// <summary>A hit landed on a target.</summary>
    public event Action<Combatant>? Landed;

    public bool IsLive => hit is not null;

    public static Hitbox Create(uint targets)
    {
        var box = new Hitbox { Name = "Hitbox", CollisionLayer = 0, CollisionMask = targets, Monitorable = false, Monitoring = true };
        box.rect = new RectangleShape2D { Size = Vector2.One };
        box.shape = new CollisionShape2D { Shape = box.rect };
        box.AddChild(box.shape);
        return box;
    }

    /// <summary>Starts a swing covering <paramref name="area"/> (relative to the owner), hitting with whatever <paramref name="making"/> returns at the moment of contact.</summary>
    public void Begin(Rect2 area, Func<Hit> making)
    {
        rect.Size = area.Size;
        shape.Position = area.GetCenter();
        hit = making;
        struck.Clear();
    }

    public void End() => hit = null;

    public override void _PhysicsProcess(double delta)
    {
        if (hit is null) return;
        foreach (var area in GetOverlappingAreas())
        {
            if (area is not Hurtbox box || struck.Contains(box) || !IsInstanceValid(box.Target)) continue;
            if (!box.Target.TakeHit(hit())) continue;
            struck.Add(box);
            Landed?.Invoke(box.Target);
            if (hit is null) break; // the hit ended the swing (the attacker was knocked out by a counter, say)
        }
    }
}
