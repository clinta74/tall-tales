using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Movement;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>Techs: winding up, the effect going off (a hit area or a heal), and recovering.</summary>
public partial class PartyMember
{
    /// <summary>Everyone on the field, for heals that reach the whole party nearby.</summary>
    public Func<IEnumerable<PartyMember>> Allies { get; set; } = () => [];

    /// <summary>The tech being performed, if any.</summary>
    public TechDef? Casting => casting;

    /// <summary>Free to start a tech: as free as for anything else, or in the recovery after a swing.</summary>
    public bool CanStartTech => CanAct && (!combo.IsAttacking || combo.Phase == SwingPhase.Recover);

    TechDef? casting;

    /// <summary>The version each of their shape-changing techs was told as last (see <see cref="TechDef.Versions"/>).</summary>
    readonly Dictionary<string, string> lastTold = new();
    static readonly Random telling = new();
    double castTime;
    bool castLive, castDone, castLeads;
    PartyMember? castPartner;

    /// <summary>
    /// Starts a tech whose energy has already been paid. <paramref name="partner"/> is the other
    /// half of a combo; only the one who <paramref name="leads"/> sets off its effect.
    /// </summary>
    public void Cast(TechDef tech, Vector2 aim, PartyMember? partner = null, bool leads = true)
    {
        OnCombo(combo.Cancel());
        dodging = 0;
        helping = 0;
        helpingUp = null;
        casting = tech;
        castTime = 0;
        castLive = castDone = false;
        castLeads = leads;
        castPartner = partner;
        Velocity = Vector2.Zero;
        var toward = (partner?.GlobalPosition ?? aim) - GlobalPosition;
        if (toward.LengthSquared() > 1) Sprite.Pose(FacingRules.Toward(toward.X, toward.Y), walking: false);
        Sprite.Flash(0.05);
        Sound.Play("tech", -3);
        // Damage techs swing; the rest (heals, rallies) are called up with both hands.
        Sprite.Perform(tech.Effect == TechEffect.Damage && tech.Area != TechArea.Around ? Act.Attack : Act.Cast, tech.Duration);
    }

    /// <summary>Spends the energy and starts a tech of their own, if it's ready.</summary>
    public TechReadiness TryTech(TechDef tech, Vector2 aim)
    {
        if (HoldsFire && tech.Effect == TechEffect.Damage)
        {
            // Where fights are battles, a damaging tech near an enemy starts one instead.
            BattleDirector.Challenge(this);
            return TechReadiness.NoPartner;
        }
        var readiness = TechRules.Check(State, tech);
        if (readiness != TechReadiness.Ready || !CanStartTech) return readiness;
        TechRules.Spend(State, tech);
        Cast(Told(tech), aim);
        return readiness;
    }

    /// <summary>
    /// What a tech goes off as this time: itself, or (for one of Gran's) any of its versions but the
    /// last, named over her head so you can see which tale it came out as.
    /// </summary>
    TechDef Told(TechDef tech)
    {
        if (tech.Versions.Count == 0) return tech;
        var id = TechRules.Retell(tech, lastTold.GetValueOrDefault(tech.Id), telling);
        lastTold[tech.Id] = id;
        var version = GameData.Techs[id];
        DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -40), version.Name, Ui.Accent);
        return version;
    }

    void CastTick(float delta)
    {
        var tech = casting!;
        castTime += delta;
        if (!castLive && castTime >= tech.WindUp)
        {
            castLive = true;
            if (castLeads) GoOff(tech);
        }
        if (castLive && !castDone && castTime >= tech.WindUp + tech.Active)
        {
            castDone = true;
            Hitbox.End();
        }
        Velocity = castLive && !castDone && tech.Lunge > 0 ? FacingVector * tech.Lunge : Vector2.Zero;
        MoveAndSlide();
        Sprite.Pose(Facing, walking: Velocity != Vector2.Zero);
        if (castTime >= tech.Duration) EndCast();
    }

    void GoOff(TechDef tech)
    {
        var chest = new Vector2(0, -7);
        if (tech.Effect == TechEffect.Heal)
        {
            foreach (var ally in Allies().Where(a => !a.IsDown && a.GlobalPosition.DistanceTo(GlobalPosition) <= tech.Reach))
                ally.Heal(TechRules.ScaledHeal(tech.Power, State.Level));
            TechFlash.Ring(GetParent(), GlobalPosition, tech.Reach, heal: true, 0.6);
            return;
        }

        Hit Hitting(Vector2 from) => new(tech.Power, Attack, tech.Knockback, from, tech.Breaks, tech.Pulls, tech.Stuns, tech.Blinds);
        // In a battle who it catches, and how, is decided by the battle; this only shows it.
        void Begin(Shape2D shape, Transform2D at, Func<Hit> hit)
        {
            if (!InBattle) Hitbox.Begin(shape, at, hit);
        }
        switch (tech.Area)
        {
            case TechArea.Around:
                Begin(new CircleShape2D { Radius = tech.Reach }, new Transform2D(0, chest), () => Hitting(GlobalPosition));
                TechFlash.Ring(GetParent(), GlobalPosition, tech.Reach, heal: false, tech.Active + 0.1);
                break;
            case TechArea.Front:
                // Out ahead along whichever of the eight ways they face.
                Begin(new RectangleShape2D { Size = new Vector2(tech.Reach, tech.Width) },
                    new Transform2D(FacingVector.Angle(), chest + FacingVector * (tech.Reach / 2 + 4)), () => Hitting(GlobalPosition));
                // A lasso goes out as a rope; anything else is a swing.
                if (tech.Pulls) TechFlash.Rope(GetParent(), GlobalPosition + chest, GlobalPosition + chest + FacingVector * tech.Reach, tech.Active + 0.15);
                else swing.Play(FacingVector, tech.Active + 0.15, heavy: true, reach: Math.Max(16, tech.Reach * 0.7f));
                break;
            case TechArea.Between when castPartner is { } partner && IsInstanceValid(partner):
                var span = partner.GlobalPosition - GlobalPosition;
                var band = new RectangleShape2D { Size = new Vector2(span.Length() + 12, tech.Width) };
                Begin(band, new Transform2D(span.Angle(), chest + span / 2), () => Hitting(GlobalPosition + span / 2));
                TechFlash.Saw(GetParent(), GlobalPosition, partner.GlobalPosition, tech.Active + 0.1);
                break;
        }
    }

    void Heal(int amount)
    {
        var before = State.Hp;
        State.Hp += amount;
        if (State.Hp > before) Sound.Play("heal", -3);
        if (State.Hp > before)
            DamageNumber.Spawn(GetParent(), GlobalPosition + new Vector2(0, -20), $"+{State.Hp - before}", DamageNumber.Healed);
    }

    /// <summary>Stops a tech early (or normally at its end), freeing a combo partner too.</summary>
    void EndCast()
    {
        if (casting is null) return;
        casting = null;
        Hitbox.End();
        var partner = castPartner;
        castPartner = null;
        if (partner is not null && IsInstanceValid(partner) && partner.castPartner == this) partner.EndCast();
    }
}
