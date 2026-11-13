using TallTales.Core.Party;

namespace TallTales.Core.Items;

/// <summary>What using an item did.</summary>
/// <param name="Why">Why nothing happened, when it didn't (the item isn't used up then).</param>
public readonly record struct ItemResult(bool Used, int Healed = 0, int Energy = 0, bool Revived = false, string? Why = null);

public static class ItemRules
{
    /// <summary>
    /// Uses a consumable on a party member. A healing item can't help someone knocked out (that
    /// needs a reviving one), and nothing is wasted on someone it wouldn't help.
    /// </summary>
    public static ItemResult Use(ItemDef item, PartyMemberState target)
    {
        if (Check(item, target) is { } why) return new(false, Why: why);

        if (target.IsKnockedOut)
        {
            target.Revive(item.Revive);
            var upWith = target.Hp;
            var extra = Apply(item, target);
            return new(true, upWith + extra.Healed, extra.Energy, Revived: true);
        }

        var done = Apply(item, target);
        return new(true, done.Healed, done.Energy);
    }

    /// <summary>Why an item wouldn't help someone, or null if it would. Uses nothing.</summary>
    public static string? Check(ItemDef item, PartyMemberState target)
    {
        if (item.Kind != ItemKind.Consumable) return "can't be used like that";
        if (target.IsKnockedOut) return item.Revive > 0 ? null : $"{target.Def.Name} is knocked out";
        if (item.Revive > 0 && item.Heal == 0 && item.Energy == 0) return $"{target.Def.Name} isn't knocked out";
        var wouldHeal = item.Heal > 0 && target.Hp < target.MaxHp;
        var wouldEnergise = item.Energy > 0 && target.Energy < target.MaxEnergy;
        return wouldHeal || wouldEnergise ? null : $"{target.Def.Name} doesn't need it";
    }

    static (int Healed, int Energy) Apply(ItemDef item, PartyMemberState target)
    {
        var (hp, energy) = (target.Hp, target.Energy);
        target.Hp += item.Heal;
        target.Energy += item.Energy;
        return (target.Hp - hp, target.Energy - energy);
    }
}
