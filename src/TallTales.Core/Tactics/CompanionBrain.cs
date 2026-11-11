using System.Numerics;
using TallTales.Core.Techs;

namespace TallTales.Core.Tactics;

/// <summary>A party member as a companion sees them.</summary>
public readonly record struct AllyView(string Id, Vector2 Position, float HpFraction, bool IsDown);

/// <summary>An enemy as a companion sees it.</summary>
/// <param name="Id">Stable for as long as the enemy is on the map.</param>
/// <param name="WindingUp">Shuddering before an attack.</param>
/// <param name="TargetId">The party member it's after, if any.</param>
public readonly record struct EnemyView(ulong Id, Vector2 Position, int Hp, int MaxHp, bool WindingUp, string? TargetId);

/// <summary>Everything a companion goes on for one decision.</summary>
/// <param name="LeadersTarget">The enemy the leader last hit, if it's still around.</param>
public sealed record Situation(AllyView Self, AllyView Leader, IReadOnlyList<AllyView> Allies, IReadOnlyList<EnemyView> Enemies, ulong? LeadersTarget = null);

public enum OrderKind
{
    /// <summary>Walk the leader's trail as usual.</summary>
    Follow,
    /// <summary>Walk to <see cref="CompanionOrder.Point"/>.</summary>
    MoveTo,
    /// <summary>Face <see cref="CompanionOrder.Point"/> and swing, up to <see cref="CompanionOrder.ComboLength"/> swings.</summary>
    Attack,
    /// <summary>Help <see cref="CompanionOrder.Ally"/>, lying at <see cref="CompanionOrder.Point"/>, to their feet.</summary>
    HelpUp,
    /// <summary>Dodge in the direction of <see cref="CompanionOrder.Point"/>.</summary>
    Dodge,
    /// <summary>Use <see cref="CompanionOrder.Tech"/>, aimed at <see cref="CompanionOrder.Point"/>.</summary>
    UseTech,
}

public readonly record struct CompanionOrder(OrderKind Kind, Vector2 Point = default, ulong Enemy = 0, string? Ally = null, int ComboLength = 0, string? Tech = null)
{
    public static readonly CompanionOrder Follow = new(OrderKind.Follow);
}

/// <param name="Ready">Off cooldown, affordable, and the user is free to use it.</param>
public readonly record struct TechOption(TechDef Tech, bool Ready);

/// <summary>A companion's techs and energy, for deciding whether to use one.</summary>
/// <param name="ComboReserve">Energy to keep back for combo techs when told to save for them.</param>
public sealed record TechKit(int Energy, int MaxEnergy, int ComboReserve, IReadOnlyList<TechOption> Techs)
{
    public static readonly TechKit None = new(0, 1, 0, []);
}

/// <summary>
/// Decides what a companion does from their tactics, in this order: dodge an attack winding up on
/// them, heal someone badly hurt, fall back if their HP is low, help up a fallen ally if it's safe,
/// fight (with an attack tech when their aggression and energy allow), or follow.
/// Keeps a little memory so it reacts to each wind-up once and doesn't flit between targets.
/// </summary>
public sealed class CompanionBrain(Random random)
{
    /// <summary>A wind-up this close is worth reacting to.</summary>
    const float DodgeAlert = 72;

    /// <summary>Retreat only means something with an enemy this close.</summary>
    const float Danger = 96;

    /// <summary>An ally is safe to help up with no enemy this close to them.</summary>
    const float SafeToHelp = 40;

    /// <summary>Enemies after the companion or the leader are fought a little beyond the usual range.</summary>
    const float SelfDefense = 32;

    /// <summary>Where to stand to hit an enemy: this far off it, along the line between.</summary>
    const float SideReach = 13, EndReach = 11;

    /// <summary>Close enough to that spot to swing.</summary>
    const float InPlace = 4;

    readonly HashSet<ulong> reactedTo = new();
    ulong? engaged;

    /// <summary>How far inside a heal's reach to stand, so the target is surely covered.</summary>
    const float HealMargin = 6;

    public CompanionOrder Decide(Situation s, TacticsSettings tactics, TechKit? kit = null)
    {
        kit ??= TechKit.None;
        var style = AggressionStyle.For(tactics.Aggression);
        var self = s.Self;
        reactedTo.IntersectWith(s.Enemies.Where(e => e.WindingUp).Select(e => e.Id));

        // 1. Get out of the way of an attack about to land on them.
        foreach (var enemy in s.Enemies)
        {
            if (!enemy.WindingUp || enemy.TargetId != self.Id || Vector2.Distance(enemy.Position, self.Position) > DodgeAlert) continue;
            if (!reactedTo.Add(enemy.Id) || random.NextDouble() >= style.DodgeChance) continue;
            var away = self.Position - enemy.Position;
            var side = away == Vector2.Zero ? Vector2.UnitX : Vector2.Normalize(new Vector2(-away.Y, away.X));
            return new CompanionOrder(OrderKind.Dodge, random.Next(2) == 0 ? side : -side);
        }

        // 2. Heal whoever is hurt worst, if anyone is below the line.
        if (tactics.HealFraction > 0 && kit.Techs.FirstOrDefault(t => t.Ready && t.Tech.Effect == TechEffect.Heal && !t.Tech.IsCombo) is { Tech: { } heal })
        {
            var hurt = s.Allies.Where(a => !a.IsDown && a.HpFraction <= tactics.HealFraction).OrderBy(a => a.HpFraction).Cast<AllyView?>().FirstOrDefault();
            if (hurt is { } patient)
            {
                return Vector2.Distance(patient.Position, self.Position) <= heal.Reach - HealMargin
                    ? new CompanionOrder(OrderKind.UseTech, patient.Position, Tech: heal.Id)
                    : new CompanionOrder(OrderKind.MoveTo, patient.Position);
            }
        }

        // 3. Fall back behind the leader when hurt.
        var nearest = s.Enemies.Count == 0 ? (EnemyView?)null : s.Enemies.MinBy(e => Vector2.Distance(e.Position, self.Position));
        if (style.Retreats && tactics.RetreatFraction > 0 && self.HpFraction <= tactics.RetreatFraction &&
            nearest is { } threat && Vector2.Distance(threat.Position, self.Position) <= Danger)
        {
            engaged = null;
            return new CompanionOrder(OrderKind.MoveTo, Behind(s.Leader.Position, threat.Position));
        }

        // 4. Help a fallen ally up when no enemy is on top of them.
        if (tactics.HelpUpAllies)
        {
            var fallen = s.Allies
                .Where(a => a.IsDown && a.Id != self.Id && s.Enemies.All(e => Vector2.Distance(e.Position, a.Position) > SafeToHelp))
                .OrderBy(a => Vector2.Distance(a.Position, self.Position))
                .Cast<AllyView?>().FirstOrDefault();
            if (fallen is { } ally) return new CompanionOrder(OrderKind.HelpUp, ally.Position, Ally: ally.Id);
        }

        // 5. Fight.
        if (style.Fights && Choose(s, tactics, style) is { } target)
        {
            engaged = target.Id;
            var spot = StrikingSpot(self.Position, target.Position);
            if (Vector2.Distance(self.Position, spot) > InPlace) return new CompanionOrder(OrderKind.MoveTo, spot, target.Id);
            if (AttackTech(kit, tactics, style) is { } tech) return new CompanionOrder(OrderKind.UseTech, target.Position, target.Id, Tech: tech.Id);
            return new CompanionOrder(OrderKind.Attack, target.Position, target.Id, ComboLength: style.ComboLength);
        }

        // 6. Nothing to do: keep up with the leader.
        engaged = null;
        return CompanionOrder.Follow;
    }

    /// <summary>
    /// The strongest attack tech they're ready and willing to spend on: their energy has to be full
    /// enough for their aggression, and, if saving for combos, stay above the reserve afterwards.
    /// </summary>
    static TechDef? AttackTech(TechKit kit, TacticsSettings tactics, AggressionStyle style)
    {
        if ((float)kit.Energy / Math.Max(1, kit.MaxEnergy) < style.TechAppetite) return null;
        var reserve = tactics.SaveForCombos ? kit.ComboReserve : 0;
        return kit.Techs
            .Where(t => t.Ready && t.Tech.Effect == TechEffect.Damage && !t.Tech.IsCombo && kit.Energy - t.Tech.Cost >= reserve)
            .Select(t => t.Tech)
            .MaxBy(t => t.Power);
    }

    /// <summary>The enemy to go after, or none. Sticks with the current one while it's still fair game.</summary>
    EnemyView? Choose(Situation s, TacticsSettings tactics, AggressionStyle style)
    {
        var leader = s.Leader;
        var self = s.Self;
        var candidates = s.Enemies.Where(e =>
        {
            var fromLeader = Vector2.Distance(e.Position, leader.Position);
            if (fromLeader > style.Leash) return false;
            if (fromLeader <= style.EngageRange) return true;
            // Anything coming for them or the leader is fair game a little further out.
            var coming = e.TargetId == self.Id || e.TargetId == leader.Id;
            return coming && fromLeader <= style.EngageRange + SelfDefense;
        }).ToList();
        if (candidates.Count == 0) return null;

        EnemyView Nearest(IEnumerable<EnemyView> from) => from.MinBy(e => Vector2.Distance(e.Position, self.Position));

        // Only priorities that pick a particular enemy override the current fight.
        switch (tactics.Target)
        {
            case TargetPriority.LeadersTarget when candidates.Any(e => e.Id == s.LeadersTarget):
                return candidates.First(e => e.Id == s.LeadersTarget);
            case TargetPriority.LeadersAttacker when candidates.Any(e => e.TargetId == leader.Id):
                return Nearest(candidates.Where(e => e.TargetId == leader.Id));
        }

        if (engaged is { } id && candidates.Any(e => e.Id == id)) return candidates.First(e => e.Id == id);

        return tactics.Target switch
        {
            TargetPriority.Weakest => candidates.MinBy(e => e.Hp),
            TargetPriority.Strongest => candidates.MaxBy(e => e.Hp),
            _ => Nearest(candidates),
        };
    }

    /// <summary>
    /// Where to stand to hit an enemy: beside it or above/below it, whichever side the companion is
    /// already on, since swings go in four directions.
    /// </summary>
    public static Vector2 StrikingSpot(Vector2 self, Vector2 enemy)
    {
        var d = self - enemy;
        return MathF.Abs(d.X) >= MathF.Abs(d.Y)
            ? enemy + new Vector2(d.X < 0 ? -SideReach : SideReach, 0)
            : enemy + new Vector2(0, d.Y < 0 ? -EndReach : EndReach);
    }

    /// <summary>A spot just behind the leader, on the far side from the threat.</summary>
    static Vector2 Behind(Vector2 leader, Vector2 threat)
    {
        var away = leader - threat;
        return leader + (away == Vector2.Zero ? Vector2.UnitY : Vector2.Normalize(away)) * 20;
    }
}
