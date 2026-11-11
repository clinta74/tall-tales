namespace TallTales.Core.Tactics;

/// <summary>How eager a companion is to fight.</summary>
public enum Aggression { Reckless, Aggressive, Balanced, Defensive, Passive }

/// <summary>Which enemy a companion picks when there's a choice.</summary>
public enum TargetPriority
{
    Nearest,
    /// <summary>The one with the least HP left, to finish it off.</summary>
    Weakest,
    /// <summary>The one with the most HP left.</summary>
    Strongest,
    /// <summary>Whatever the leader last hit.</summary>
    LeadersTarget,
    /// <summary>Whatever is going after the leader.</summary>
    LeadersAttacker,
}

/// <summary>When a companion falls back behind the leader.</summary>
public enum RetreatAt { Never, QuarterHp, HalfHp }

/// <summary>How hurt someone has to be before a companion spends a healing tech on them.</summary>
public enum HealAt { Never, QuarterHp, HalfHp }

/// <summary>One party member's orders for when the player isn't steering them.</summary>
public sealed class TacticsSettings
{
    public Aggression Aggression { get; set; } = Aggression.Balanced;
    public TargetPriority Target { get; set; } = TargetPriority.Nearest;

    /// <summary>Helps knocked-out allies to their feet when it's safe to.</summary>
    public bool HelpUpAllies { get; set; } = true;

    public RetreatAt Retreat { get; set; } = RetreatAt.QuarterHp;

    public HealAt Heal { get; set; } = HealAt.HalfHp;

    /// <summary>Keeps enough energy back for their most expensive combo tech, so it's there when the player calls for it.</summary>
    public bool SaveForCombos { get; set; }

    /// <summary>The HP fraction at or below which they heal someone; 0 for never.</summary>
    public float HealFraction => Heal switch
    {
        HealAt.QuarterHp => 0.25f,
        HealAt.HalfHp => 0.5f,
        _ => 0,
    };

    /// <summary>The HP fraction at or below which they retreat; 0 for never.</summary>
    public float RetreatFraction => Retreat switch
    {
        RetreatAt.QuarterHp => 0.25f,
        RetreatAt.HalfHp => 0.5f,
        _ => 0,
    };
}

/// <summary>What each <see cref="Aggression"/> setting means in practice.</summary>
/// <param name="Fights">Whether they start fights at all.</param>
/// <param name="EngageRange">How far from the leader an enemy can be for them to go after it.</param>
/// <param name="Leash">How far from the leader they'll chase before giving up and coming back.</param>
/// <param name="ComboLength">How many swings of the combo they throw before letting up.</param>
/// <param name="DodgeChance">The chance they dodge an enemy winding up an attack on them.</param>
/// <param name="Retreats">Whether their retreat setting applies.</param>
/// <param name="TechAppetite">How full their energy has to be (as a fraction) before they spend it on an attack tech; above 1 for never.</param>
public sealed record AggressionStyle(bool Fights, float EngageRange, float Leash, int ComboLength, double DodgeChance, bool Retreats, float TechAppetite)
{
    public static AggressionStyle For(Aggression aggression) => aggression switch
    {
        Aggression.Reckless => new(Fights: true, EngageRange: 200, Leash: 260, ComboLength: 3, DodgeChance: 0.1, Retreats: false, TechAppetite: 0),
        Aggression.Aggressive => new(Fights: true, EngageRange: 144, Leash: 192, ComboLength: 3, DodgeChance: 0.35, Retreats: true, TechAppetite: 0),
        Aggression.Balanced => new(Fights: true, EngageRange: 96, Leash: 128, ComboLength: 2, DodgeChance: 0.6, Retreats: true, TechAppetite: 0.5f),
        Aggression.Defensive => new(Fights: true, EngageRange: 48, Leash: 72, ComboLength: 1, DodgeChance: 0.85, Retreats: true, TechAppetite: 1),
        _ => new(Fights: false, EngageRange: 0, Leash: 0, ComboLength: 0, DodgeChance: 0.9, Retreats: true, TechAppetite: 2),
    };
}
