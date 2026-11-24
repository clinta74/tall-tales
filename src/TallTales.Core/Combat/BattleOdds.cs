namespace TallTales.Core.Combat;

/// <summary>How a blow in a battle turns out. It's decided first; the swing or lunge on screen only shows it.</summary>
public enum Outcome { Hit, Miss, Dodge, Block }

/// <summary>
/// The odds in a battle. Any blow can simply miss now and then; beyond that, whoever's on the
/// receiving end may dodge it: the party more the further they're above the enemy's level, an
/// enemy more the quicker it is and the further it's above the party's. Anything reeling or held
/// can't dodge. A tech never just misses, and is harder to get out of the way of.
/// </summary>
public static class BattleOdds
{
    /// <summary>How often a swing or a lunge simply misses.</summary>
    public const float MissChance = 0.05f;

    /// <summary>How often something that guards (see <see cref="EnemyDef.Guards"/>) blocks a blow; half that for a tech.</summary>
    public const float BlockChance = 0.4f;

    /// <summary>A party member's chance to dodge an enemy's blow.</summary>
    public static float PartyEvasion(int level, int enemyLevel) =>
        Math.Clamp(0.08f + 0.02f * (level - enemyLevel), 0.03f, 0.3f);

    /// <summary>An enemy's chance to dodge a party member's blow.</summary>
    public static float EnemyEvasion(EnemyDef def, int partyLevel) =>
        Math.Clamp((def.ChaseSpeed - 60) / 400f + 0.02f * (def.Level - partyLevel), 0, 0.25f);

    /// <summary>
    /// How a blow turns out, from a roll in [0, 1).
    /// </summary>
    /// <param name="evasion">The receiver's chance to dodge; 0 for anything reeling or held.</param>
    /// <param name="tech">A tech: it never misses, and only half as easy to dodge or block.</param>
    /// <param name="block">The receiver's chance to block what it doesn't dodge; 0 for anything that doesn't guard, or is reeling.</param>
    /// <param name="miss">How often it simply misses, if not the usual (a blinded enemy misses far more).</param>
    public static Outcome Roll(float evasion, double roll, bool tech = false, float block = 0, float? miss = null)
    {
        var missing = miss ?? (tech ? 0 : MissChance);
        var dodge = Math.Clamp(tech ? evasion / 2 : evasion, 0, 1);
        var guard = Math.Clamp(tech ? block / 2 : block, 0, 1);
        if (roll < missing) return Outcome.Miss;
        if (roll < missing + dodge) return Outcome.Dodge;
        return roll < missing + dodge + guard ? Outcome.Block : Outcome.Hit;
    }
}
