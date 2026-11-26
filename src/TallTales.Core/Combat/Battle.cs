using System.Numerics;

namespace TallTales.Core.Combat;

/// <summary>How fights go: in real time, or as a battle on the map where everyone takes turns.</summary>
public enum FightStyle { Turns, Action }

/// <summary>How a battle opens: see <see cref="BattleRules.OpeningFor"/>.</summary>
public enum Opening { Even, Ambush, FirstStrike }

/// <summary>In a battle, whether time stops while the player picks a command or keeps running.</summary>
public enum BattleTime { Wait, Active }

/// <summary>
/// The time gauges of a battle: everyone's fills at their own pace, and whoever's is full gets a
/// turn. A full gauge stops filling until it's spent; a stagger knocks one back.
/// </summary>
public sealed class BattleClock
{
    sealed class Gauge(float fillTime, float value)
    {
        public float FillTime = fillTime;
        public float Value = value;
        public bool Held;
    }

    readonly Dictionary<string, Gauge> gauges = new();
    readonly List<string> order = [];

    public IEnumerable<string> Ids => order;

    /// <param name="fillTime">Seconds to fill from empty.</param>
    /// <param name="start">How full it starts, 0 to 1.</param>
    public void Add(string id, float fillTime, float start = 0)
    {
        if (gauges.ContainsKey(id)) return;
        gauges[id] = new Gauge(MathF.Max(0.1f, fillTime), Math.Clamp(start, 0, 1));
        order.Add(id);
    }

    public void Remove(string id)
    {
        gauges.Remove(id);
        order.Remove(id);
    }

    public bool Has(string id) => gauges.ContainsKey(id);

    /// <summary>How full a gauge is, 0 to 1.</summary>
    public float this[string id] => gauges.TryGetValue(id, out var g) ? g.Value : 0;

    public bool IsReady(string id) => gauges.TryGetValue(id, out var g) && g.Value >= 1;

    /// <summary>Whoever's gauge is full, in the order they joined.</summary>
    public IEnumerable<string> Ready => order.Where(IsReady);

    /// <summary>
    /// Fills every gauge that isn't held (someone knocked out, or busy taking their turn) and isn't
    /// already full.
    /// </summary>
    public void Tick(float delta, Func<string, bool>? holds = null)
    {
        foreach (var id in order)
        {
            var g = gauges[id];
            g.Held = holds?.Invoke(id) ?? false;
            if (g.Held || g.Value >= 1) continue;
            g.Value = MathF.Min(1, g.Value + delta / g.FillTime);
        }
    }

    /// <summary>Their turn is taken: back to empty.</summary>
    public void Spend(string id)
    {
        if (gauges.TryGetValue(id, out var g)) g.Value = 0;
    }

    /// <summary>Knocks a gauge back by a share of a full one (a stagger).</summary>
    public void Knock(string id, float share)
    {
        if (gauges.TryGetValue(id, out var g)) g.Value = MathF.Max(0, g.Value - share);
    }

    /// <summary>A turn straight away (a counter).</summary>
    public void Fill(string id)
    {
        if (gauges.TryGetValue(id, out var g)) g.Value = 1;
    }

    /// <summary>Whether all of them have a turn: a combo goes only when both its pair's gauges are full.</summary>
    public bool AllReady(params string[] ids) => ids.All(IsReady);
}

/// <summary>The rules of a battle on the map: who joins, how fast turns come, where everyone stands.</summary>
public static class BattleRules
{

    /// <summary>
    /// Enemies this close to the one that started it (or to the leader) join the battle; anything
    /// further off holds still and stays out of it.
    /// </summary>
    public const float JoinRadius = 72;

    /// <summary>
    /// How close an enemy that's spotted the party has to come before the battle starts: it comes
    /// at you first (you can still get away), and the battle starts when it's on you.
    /// </summary>
    public const float StartRange = 56;

    /// <summary>Seconds after running away (or a battle ending) before another can start.</summary>
    public const float Grace = 3;

    /// <summary>Seconds for a party member's gauge to fill.</summary>
    public const float PartyFillTime = 2.5f;

    /// <summary>
    /// Energy that trickles back each second: none in a battle, where what you start with is what you
    /// have (bar plain swings that land and what's in the pack), so techs have to be planned for.
    /// </summary>
    public static float EnergyPerSecond(bool inBattle) => inBattle ? 0 : Techs.TechRules.EnergyPerSecond;

    /// <summary>How much of a gauge a stagger knocks back: all of it, so it loses its turn.</summary>
    public const float StaggerKnock = 1f;

    /// <summary>
    /// How much harder a damaging tech hits in a battle than its power says. Techs were weighed
    /// against a real-time combo of quick swings; a battle's Attack is one swing of 16 for nothing,
    /// so a tech that costs energy has to be worth more than that.
    /// </summary>
    public const float TechPower = 1.6f;

    /// <summary>The least reach of a tech that goes off all round its user, in a battle: enough for the whole group it's among.</summary>
    public const float AroundReach = 48;

    /// <summary>How much of its turn an enemy loses to being yanked off its feet (a lasso, a line).</summary>
    public const float YankKnock = 0.35f;

    /// <summary>How far from its target a lunging tech bowls on into the next enemy, in a battle.</summary>
    public const float BowlReach = 44;

    /// <summary>A blinded enemy's chance to miss outright in a battle (a fog bank, a fold of fog).</summary>
    public const float BlindMiss = 0.45f;

    /// <summary>
    /// How far a tech reaches out in front in a battle: a lunging one (Log Roll, Pole Vault) carries
    /// on through the line, catching whatever's behind its target too.
    /// </summary>
    public static float FrontReach(Techs.TechDef tech) => tech.Reach + tech.Lunge * tech.Active;

    /// <summary>How much harder hits land on something broken (its poise gone until its next turn).</summary>
    public const float BrokenDamage = 1.5f;

    /// <summary>How far apart the party stands across the battle line.</summary>
    public const float Spacing = 36;

    /// <summary>How far the party's line stands from the middle of the enemies.</summary>
    public const float MinDistance = 70, MaxDistance = 100;

    /// <summary>How far from the middle of them the enemies stand.</summary>
    public const float FoeRadius = 40;

    /// <summary>How far either side of a target the two halves of a combo stand.</summary>
    public const float ComboSpread = 34;

    /// <summary>Seconds for an enemy's gauge to fill: quicker for fast ones, slower for heavy ones.</summary>
    public static float EnemyFillTime(EnemyDef def) =>
        Math.Clamp(2.8f + (100 - def.ChaseSpeed) / 40f + (def.Heavy || def.Boss ? 0.5f : 0), 2.6f, 5.5f);

    /// <summary>How much quicker than usual everyone moves about in a battle, so turns don't drag.</summary>
    public const float MoveScale = 1.5f;

    /// <summary>
    /// Whether fights are battles: with turns chosen, everywhere but a map with a lurker on it (the
    /// Hidebehind's trick, hiding at your back until you switch who you steer, needs real time).
    /// </summary>
    public static bool UsesTurns(FightStyle style, bool lurkerHere = false) => style == FightStyle.Turns && !lurkerHere;

    /// <summary>
    /// How a battle opens, from the leader's side of it. Going at it (attacking it in reach, or
    /// running at it) gets the party the first strike. Something that comes at the leader's back
    /// ambushes them, and so does anything that lies in wait by nature (a snake in the grass, a
    /// gator under the bank, a cat in the branches, a rustler behind a rock) coming at them from
    /// anywhere they weren't looking. Otherwise, two sides that saw each other coming start even.
    /// </summary>
    /// <param name="partyWentAtIt">The party went at it: attacked it in reach, or the leader was running at it.</param>
    /// <param name="cameFromBehind">It came at the leader's back.</param>
    /// <param name="leaderFacingIt">The leader was looking its way (more or less straight at it).</param>
    /// <param name="ambusher">It's the kind that lies in wait (see <see cref="EnemyDef.Ambush"/>).</param>
    public static Opening OpeningFor(bool partyWentAtIt, bool cameFromBehind, bool leaderFacingIt, bool ambusher) =>
        partyWentAtIt ? Opening.FirstStrike
        : cameFromBehind || (ambusher && !leaderFacingIt) ? Opening.Ambush
        : Opening.Even;

    /// <summary>
    /// Where a gauge starts: even, both sides part full, the party's a little less so the quickest
    /// enemies can still go first; an ambush leaves the party empty and the enemies most of the
    /// way; a first strike the other way round.
    /// </summary>
    public static float StartingGauge(Opening opening, bool isParty, Random random) => opening switch
    {
        Opening.Ambush => isParty ? 0 : 0.6f + random.NextSingle() * 0.25f,
        Opening.FirstStrike => isParty ? 0.6f + random.NextSingle() * 0.25f : random.NextSingle() * 0.1f,
        _ => (isParty ? 0.25f : 0.3f) + random.NextSingle() * 0.25f,
    };

    /// <summary>
    /// Where the party stands: a line across the way from the enemies to the leader, the leader in
    /// the middle, at a fair distance from the middle of the enemies.
    /// </summary>
    public static IReadOnlyList<Vector2> Formation(Vector2 leader, Vector2 enemies, int count)
    {
        var toward = leader - enemies;
        var distance = toward.Length();
        var way = distance < 1 ? Vector2.UnitY : toward / distance;
        var centre = enemies + way * Math.Clamp(distance, MinDistance, MaxDistance);
        var across = new Vector2(-way.Y, way.X);
        // The leader first, in the middle; the rest alternating either side.
        var spots = new List<Vector2>();
        for (var i = 0; i < count; i++)
        {
            var side = i == 0 ? 0 : (i + 1) / 2 * (i % 2 == 1 ? 1 : -1);
            spots.Add(centre + across * side * Spacing);
        }
        return spots;
    }

    /// <summary>
    /// Where the two halves of a combo stand to catch <paramref name="target"/> in the line between
    /// them: either side of it, across the way the party faces it.
    /// </summary>
    public static (Vector2 User, Vector2 Partner) ComboSpots(Vector2 target, Vector2 party, float spread = ComboSpread)
    {
        var toward = party - target;
        var way = toward.LengthSquared() < 1 ? Vector2.UnitY : Vector2.Normalize(toward);
        var across = new Vector2(-way.Y, way.X);
        return (target + across * spread, target - across * spread);
    }

    /// <summary>
    /// Pushes points apart until none are closer than <paramref name="min"/> (enemies bunched up
    /// when a battle starts), moving each as little as it can.
    /// </summary>
    public static List<Vector2> Spread(IReadOnlyList<Vector2> points, float min, int rounds = 8)
    {
        var p = points.ToList();
        for (var r = 0; r < rounds; r++)
        {
            var moved = false;
            for (var i = 0; i < p.Count; i++)
                for (var j = i + 1; j < p.Count; j++)
                {
                    var d = p[j] - p[i];
                    var len = d.Length();
                    if (len >= min) continue;
                    var push = (len < 0.01f ? new Vector2(1, 0) : d / len) * (min - len) / 2;
                    p[i] -= push;
                    p[j] += push;
                    moved = true;
                }
            if (!moved) break;
        }
        return p;
    }
}
