using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>
/// Anyone who fights on the field, party or enemy: takes hits through a <see cref="Hurtbox"/>,
/// deals them through a <see cref="Hitbox"/>, flashes, shows damage, and gets knocked back and
/// briefly stunned.
/// </summary>
public abstract partial class Combatant : CharacterBody2D
{
    /// <summary>How fast knockback dies away, in pixels per second per second.</summary>
    const float KnockbackFriction = 800;

    static readonly Random Rolls = new();

    /// <summary>The body area hits land on and enemy lunges hit with, relative to the feet.</summary>
    protected static readonly Rect2 BodyArea = new(-6, -16, 12, 16);

    protected CharacterSprite Sprite { get; private set; } = null!;
    protected Hitbox Hitbox { get; private set; } = null!;
    protected Hurtbox Hurtbox { get; private set; } = null!;

    /// <summary>Push from the last hit, fading out.</summary>
    protected Vector2 Knockback { get; set; }

    /// <summary>Seconds left unable to act after a hit.</summary>
    protected double Stunned { get; set; }

    /// <summary>Seconds left during which hits don't land.</summary>
    protected double Invulnerable { get; set; }

    /// <summary>Seconds left with armour cracked: every hit counts half the defense (<see cref="Damage.Cracked"/>).</summary>
    public double Cracked { get; private set; }

    static readonly Color CrackedColor = new("f0a040");

    public abstract int Attack { get; }
    public abstract int Defense { get; }
    public abstract bool IsDown { get; }

    /// <summary>The hurtbox layer this side is hit on.</summary>
    protected abstract uint HurtLayer { get; }

    /// <summary>The hurtbox layer this side's attacks look for.</summary>
    protected abstract uint TargetLayer { get; }

    protected abstract Color DamageColor { get; }

    public override void _Ready()
    {
        Sprite = GetNode<CharacterSprite>("Sprite");
        Hurtbox = Hurtbox.Create(this, HurtLayer, BodyArea);
        AddChild(Hurtbox);
        Hitbox = Hitbox.Create(TargetLayer);
        AddChild(Hitbox);
    }

    /// <summary>Takes a hit unless down or invulnerable.</summary>
    /// <returns>Whether it landed.</returns>
    public bool TakeHit(Hit hit)
    {
        if (IsDown || Invulnerable > 0) return false;
        var defense = Cracked > 0 ? Damage.Cracked(Defense) : Defense;
        var damage = Damage.Calculate(hit.Power, hit.Attack, defense, Rolls.NextDouble());
        var scale = DamageScale(hit);
        if (scale != 1) damage = Math.Max(1, (int)Math.Round(damage * scale));
        LoseHp(damage);
        Sound.Play(this is Enemy ? "hit" : "hurt", -2);
        DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -20), damage.ToString(), Cracked > 0 ? CrackedColor : DamageColor);
        if (hit.Breaks > 0 && !IsDown)
        {
            if (Cracked <= 0) DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -32), "CRACKED", CrackedColor);
            Cracked = Math.Max(Cracked, hit.Breaks);
        }
        Sprite.Flash();
        var away = GlobalPosition - hit.From;
        Knockback = (away == Vector2.Zero ? Vector2.Down : away.Normalized()) * hit.Knockback * KnockbackTaken;
        // A pull hauls it in, to slide to a stop just in front of whoever pulled.
        if (hit.Pulls && !ResistsPull && away != Vector2.Zero)
            Knockback = -away.Normalized() * TechRules.PullSpeed(away.Length(), KnockbackFriction);
        OnHit(hit, damage);
        if (Flinched) Sprite.Perform(Act.Hurt, 0.28);
        return true;
    }

    protected abstract void LoseHp(int amount);

    /// <summary>How much of a hit's damage lands, after the stats (an enemy's guard, the difficulty).</summary>
    protected virtual float DamageScale(Hit hit) => 1;

    /// <summary>Whether the last hit made it flinch (an enemy that keeps its poise doesn't).</summary>
    protected virtual bool Flinched => true;

    /// <summary>Too big to haul about with a rope.</summary>
    protected virtual bool ResistsPull => false;

    /// <summary>How much of a hit's knockback this takes (a bear hardly budges).</summary>
    protected virtual float KnockbackTaken => 1;

    /// <summary>Can't be hurt for a while (Johnny Appleseed's orchard round the party).</summary>
    public void Shield(double seconds) => Invulnerable = Math.Max(Invulnerable, seconds);

    /// <summary>
    /// Moves with the body's velocity, slowed by rain, plus the push of any current (or of the wind, while moving), without
    /// either building up in the velocity it keeps.
    /// </summary>
    protected void Slide()
    {
        var field = GetParent()?.GetParent() as FieldMap;
        var push = field?.PushAt(GlobalPosition, moving: Velocity != Vector2.Zero) ?? Vector2.Zero;
        var scale = field?.Weather.SpeedScale ?? 1;
        Velocity = Velocity * scale + push;
        MoveAndSlide();
        Velocity = (Velocity - push) / scale;
    }

    /// <summary>React to a hit that landed: stun, cancel attacks, fall if out of HP.</summary>
    protected abstract void OnHit(Hit hit, int damage);

    /// <summary>Counts down stun and invulnerability and lets knockback fade. Call first each physics tick.</summary>
    protected void TickCombat(float delta)
    {
        Stunned = Math.Max(0, Stunned - delta);
        Invulnerable = Math.Max(0, Invulnerable - delta);
        if (Cracked > 0)
        {
            Cracked = Math.Max(0, Cracked - delta);
            // Cracked armour glints now and then, so it's plain who to hit.
            Sprite.SelfModulate = Cracked > 0 && (int)(Cracked * 4) % 2 == 0 ? new Color(1.25f, 1.05f, 0.8f) : Colors.White;
        }
        Knockback = Knockback.MoveToward(Vector2.Zero, KnockbackFriction * delta);
    }
}
