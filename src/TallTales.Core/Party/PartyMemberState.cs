using TallTales.Core.Items;
using TallTales.Core.Tactics;

namespace TallTales.Core.Party;

/// <summary>How quickly levels come.</summary>
public static class Leveling
{
    public const int MaxLevel = 50;

    /// <summary>
    /// XP needed to go from <paramref name="level"/> to the next: 26, 39, 54, 71... growing faster
    /// the higher you go, so the early levels come quickly and the later ones take some earning.
    /// </summary>
    public static int XpToNext(int level) => 15 + 10 * level + level * level;

    /// <summary>Levels someone can be above an enemy before it's worth less to them.</summary>
    public const int XpGrace = 2;

    /// <summary>
    /// What an enemy worth <paramref name="xp"/> is worth to someone at <paramref name="level"/>:
    /// all of it up to <see cref="XpGrace"/> levels above the enemy, then a fifth less for each level
    /// past that, down to a tenth (always at least 1). Old ground stops paying for itself.
    /// </summary>
    public static int XpFrom(int xp, int level, int enemyLevel)
    {
        if (xp <= 0) return 0;
        var over = level - enemyLevel - XpGrace;
        if (over <= 0) return xp;
        var share = Math.Max(0.1, 1 - 0.2 * over);
        return Math.Max(1, (int)Math.Round(xp * share));
    }
}

/// <summary>One character's running state in the party: level, HP, energy, gear, techs, tactics.</summary>
public sealed class PartyMemberState
{
    public PartyMemberState(CharacterDef def)
    {
        Def = def;
        hp = MaxHp;
        energy = MaxEnergy;
    }

    public CharacterDef Def { get; private set; }

    /// <summary>Gives the character a new name (the player naming the lead).</summary>
    public void Rename(string name) => Def = Def with { Name = name };
    public string Id => Def.Id;

    public int Level { get; private set; } = 1;

    /// <summary>XP gathered toward the next level.</summary>
    public int Xp { get; private set; }

    public int XpToNext => Level >= Leveling.MaxLevel ? 0 : Leveling.XpToNext(Level);

    readonly Dictionary<GearSlot, ItemDef> gear = new();

    /// <summary>What's in each slot.</summary>
    public IReadOnlyDictionary<GearSlot, ItemDef> Gear => gear;

    int GearBonus(Func<ItemDef, int> stat) => gear.Values.Sum(stat);

    public int MaxHp => Def.MaxHp + Def.Growth.Hp * (Level - 1) + GearBonus(g => g.Hp);
    public int MaxEnergy => Def.MaxEnergy + Def.Growth.Energy * (Level - 1) + GearBonus(g => g.MaxEnergy);
    public int Attack => Def.Attack + Def.Growth.Attack * (Level - 1) + GearBonus(g => g.Attack);
    public int Defense => Def.Defense + Def.Growth.Defense * (Level - 1) + GearBonus(g => g.Defense);

    int hp;
    int energy;

    public int Hp
    {
        get => hp;
        set => hp = Math.Clamp(value, 0, MaxHp);
    }

    public int Energy
    {
        get => energy;
        set => energy = Math.Clamp(value, 0, MaxEnergy);
    }

    public bool IsKnockedOut => hp == 0;

    /// <summary>How they fight when the player isn't steering them.</summary>
    public TacticsSettings Tactics { get; } = new();

    // ---- Levels ---------------------------------------------------------------------------------

    /// <summary>
    /// Adds XP, levelling up as many times as it covers. Each level's extra HP and energy come
    /// with it, so a level-up in a fight helps at once.
    /// </summary>
    /// <returns>How many levels were gained.</returns>
    public int GainXp(int amount)
    {
        var gained = 0;
        Xp += Math.Max(0, amount);
        while (Level < Leveling.MaxLevel && Xp >= XpToNext)
        {
            Xp -= XpToNext;
            var (oldHp, oldEnergy) = (MaxHp, MaxEnergy);
            Level++;
            gained++;
            if (!IsKnockedOut) hp += MaxHp - oldHp;
            energy += MaxEnergy - oldEnergy;
        }
        if (Level >= Leveling.MaxLevel) Xp = 0;
        return gained;
    }

    /// <summary>
    /// Brings someone new up to <paramref name="level"/> (never down), at full HP and energy, so a
    /// character who joins late isn't left behind the rest.
    /// </summary>
    public void CatchUp(int level)
    {
        if (level <= Level) return;
        Level = Math.Min(level, Leveling.MaxLevel);
        Xp = 0;
        hp = MaxHp;
        energy = MaxEnergy;
    }

    // ---- Gear -----------------------------------------------------------------------------------

    /// <summary>Puts an item in its slot.</summary>
    /// <returns>What was in the slot before, to go back in the pack.</returns>
    public ItemDef? Equip(ItemDef item)
    {
        if (!item.CanEquip(Id)) throw new InvalidOperationException($"{Def.Name} can't equip '{item.Id}'.");
        var slot = item.Slot!.Value;
        var before = gear.GetValueOrDefault(slot);
        gear[slot] = item;
        Settle();
        return before;
    }

    /// <returns>What was in the slot, to go back in the pack.</returns>
    public ItemDef? Unequip(GearSlot slot)
    {
        if (!gear.Remove(slot, out var before)) return null;
        Settle();
        return before;
    }

    /// <summary>Keeps HP and energy inside new maximums after a change of gear.</summary>
    void Settle()
    {
        Hp = hp;
        Energy = energy;
    }

    // ---- Techs and cooldowns --------------------------------------------------------------------

    readonly List<string> learned = new();

    /// <summary>Every tech they know: their own, then any taught along the way.</summary>
    public IReadOnlyList<string> Techs => Def.Techs.Concat(learned).ToList();

    /// <summary>Techs taught along the way (for saving).</summary>
    public IReadOnlyList<string> Learned => learned;

    /// <summary>Teaches a tech.</summary>
    /// <returns>Whether it was new to them.</returns>
    public bool Learn(string techId)
    {
        if (Techs.Contains(techId)) return false;
        learned.Add(techId);
        return true;
    }

    readonly Dictionary<string, float> cooldowns = new();
    float regen;

    /// <summary>Seconds until a tech can be used again; 0 when ready.</summary>
    public float CooldownLeft(string techId) => cooldowns.GetValueOrDefault(techId);

    public void StartCooldown(string techId, float seconds) => cooldowns[techId] = seconds;

    /// <summary>Every tech ready again, as far as waiting goes (in a battle, energy is all that limits them).</summary>
    public void ClearCooldowns() => cooldowns.Clear();

    /// <summary>Counts cooldowns down and lets energy trickle back (not while knocked out).</summary>
    public void Tick(float delta, float energyPerSecond)
    {
        foreach (var id in cooldowns.Keys.ToList()) cooldowns[id] = Math.Max(0, cooldowns[id] - delta);
        if (IsKnockedOut) return;
        regen += energyPerSecond * delta;
        var whole = (int)regen;
        if (whole == 0) return;
        regen -= whole;
        Energy += whole;
    }

    // ---- Recovery -------------------------------------------------------------------------------

    /// <summary>Back to full HP and energy, getting up if knocked out.</summary>
    public void Restore()
    {
        hp = MaxHp;
        energy = MaxEnergy;
        cooldowns.Clear();
    }

    /// <summary>Gets a knocked-out member back up with part of their HP.</summary>
    /// <returns>Whether they were down.</returns>
    public bool Revive(float fraction)
    {
        if (!IsKnockedOut) return false;
        Hp = Math.Max(1, (int)MathF.Ceiling(MaxHp * fraction));
        return true;
    }

    /// <summary>Sets everything a save holds. Gear goes on before HP and energy so they fit.</summary>
    public void Load(int level, int xp, IEnumerable<ItemDef> wearing, IEnumerable<string> taught, int savedHp, int savedEnergy)
    {
        Level = Math.Clamp(level, 1, Leveling.MaxLevel);
        Xp = Math.Max(0, xp);
        gear.Clear();
        foreach (var item in wearing) gear[item.Slot!.Value] = item;
        learned.Clear();
        foreach (var id in taught) Learn(id);
        cooldowns.Clear();
        Hp = savedHp;
        Energy = savedEnergy;
    }
}
