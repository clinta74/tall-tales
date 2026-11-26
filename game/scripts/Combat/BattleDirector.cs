using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Techs;
using NVector2 = System.Numerics.Vector2;

namespace TallTales.Game;

/// <summary>What a party member was told to do on their turn.</summary>
public abstract record BattleCommand
{
    public sealed record Attack(Enemy Target) : BattleCommand;
    public sealed record Tech(TechDef Def, Enemy? Target) : BattleCommand;
    public sealed record Item(ItemDef Def, PartyMember Ally) : BattleCommand;
    public sealed record Legend(LegendDef Def) : BattleCommand;
    public sealed record Guard : BattleCommand;
    public sealed record Run : BattleCommand;
}

/// <summary>
/// A battle on the map (where <see cref="BattleRules.UsesTurns"/> says so). An enemy spotting the
/// party, or the party hitting one, starts it where they stand: enemies close by join, the rest
/// hold still, and the party fans out in a line facing them. Everyone's gauge fills (see
/// <see cref="BattleClock"/>); a full one is a turn. An enemy walks up, winds up and strikes. A
/// party member gets the command menu (<see cref="BattleMenu"/>): attack, a tech, an item, a
/// legend, or run. One thing happens at a time, and with "wait" battle time the battle stops while
/// a command is picked. It's over when every enemy in it is down, or the party runs.
/// </summary>
public partial class BattleDirector : Node
{
    public PartyController Party { get; set; } = null!;
    public PartyCamera Camera { get; set; } = null!;
    public BattleMenu Menu { get; set; } = null!;
    public Func<FieldMap?> Map { get; set; } = () => null;

    /// <summary>Calls on a legend's Great Feat. Set by the game.</summary>
    public Func<LegendDef, Task> Summon { get; set; } = _ => Task.CompletedTask;

    /// <summary>The legends the party has earned. Set by the game.</summary>
    public Func<IEnumerable<LegendDef>> Legends { get; set; } = () => [];

    /// <summary>A battle started (true) or ended (false).</summary>
    public event Action<bool>? Changed;

    public bool IsActive { get; private set; }

    /// <summary>Fights on the current map are battles, and none is on (so nobody strikes until one is).</summary>
    public static bool TurnsHere { get; private set; }

    static BattleDirector? current;

    /// <summary>Whether fights on a map are battles (see <see cref="BattleRules.UsesTurns"/>).</summary>
    public static bool TurnsOn(FieldMap field) =>
        BattleRules.UsesTurns(Settings.Fights, field.Enemies.Any(e => IsInstanceValid(e) && !e.IsDown && e.Def.Lurks));

    /// <summary>A boss is in the battle: nobody runs from that.</summary>
    public bool AgainstBoss => Foes.Any(f => f.Def.Boss);

    /// <summary>
    /// A party member went at an enemy where fights are battles: the nearest enemy within reach
    /// (with nothing in between) is taken on, and the party gets the head start.
    /// </summary>
    public static void Challenge(PartyMember member)
    {
        if (current is not { IsActive: false } battles || battles.Map() is not { } field) return;
        var reach = BattleRules.StartRange * 1.6f;
        var foe = field.Enemies.Where(e => IsInstanceValid(e) && !e.IsDown && e.GlobalPosition.DistanceTo(member.GlobalPosition) <= reach
                && ClearLine(field, member.GlobalPosition, e.GlobalPosition))
            .MinBy(e => e.GlobalPosition.DistanceSquaredTo(member.GlobalPosition));
        DevTools.Log($"battle: challenge by {member.State.Id}: {foe?.Def.Id ?? "nobody in reach"}");
        if (foe is not null) battles.Begin(foe, partyFirst: true);
    }

    BattleClock clock = new();
    readonly List<Enemy> foes = [];
    readonly List<Enemy> frozen = [];

    /// <summary>Where each enemy outside the battle was held, to check none of them wander.</summary>
    readonly Dictionary<Enemy, Vector2> heldAt = new();
    readonly Dictionary<Enemy, Vector2> foeSpots = new();
    readonly Dictionary<string, Vector2> spots = new();

    /// <summary>Who's finished walking to their place at the start (their spot is then wherever they ended up).</summary>
    readonly HashSet<object> placed = new();
    readonly Queue<(string Id, Func<Task> Act)> queue = new();
    readonly HashSet<string> queued = [];

    /// <summary>A combo picked by one of its pair, waiting for the other's gauge to fill too.</summary>
    sealed record WaitingCombo(PartyMember User, PartyMember Partner, TechDef Tech, Enemy? Target, Action? Done);

    readonly List<WaitingCombo> waiting = [];

    /// <summary>Whether they're half of a combo that's waiting on a gauge (theirs or their partner's).</summary>
    public bool InWaitingCombo(PartyMember member) => waiting.Any(w => w.User == member || w.Partner == member);
    readonly HashSet<Enemy> counters = [];
    readonly Random luck = new();
    Node2D anchor = null!;
    Vector2 foeCentre, partyCentre;
    PartyMember? choosing;
    PartyMember? packTarget;
    bool acting, ending, pausedForMenu;

    /// <summary>A scripted action is waiting its turn: nobody's menu opens until it's done.</summary>
    bool devPending;
    double grace;

    public override void _ExitTree()
    {
        if (current == this) current = null;
        TurnsHere = false;
    }

    public override void _Ready()
    {
        current = this;
        anchor = new Node2D { Name = "BattleView" };
        AddChild(anchor);
    }

    static string IdOf(Enemy enemy) => $"e{enemy.GetInstanceId()}";

    /// <summary>The gauge of a party member, 0 to 1, for the menu to show.</summary>
    public float GaugeOf(PartyMember member) => clock[member.State.Id];

    /// <summary>The enemies still up in this battle.</summary>
    public IEnumerable<Enemy> Foes => foes.Where(e => IsInstanceValid(e) && !e.IsDown);

    // ---- Starting and ending ---------------------------------------------------------------------

    /// <summary>An enemy spotted the party, or was hit by them: a battle starts if this map has them.</summary>
    public void Begin(Enemy trigger, bool partyFirst)
    {
        if (IsActive || grace > 0 || Controls.IsLocked || GetTree().Paused || Map() is not { } field) return;
        if (!TurnsOn(field) || !IsInstanceValid(trigger) || trigger.IsDown) return;
        var leader = Party.Leader;
        if (leader.IsDown || !leader.IsInsideTree()) return;
        // Spotted from a way off: it has to come to you first.
        // (And with nothing in between: a wolf the other side of a fence can't start one.)
        if (!partyFirst && !Party.OnField.Any(m => !m.IsDown && m.GlobalPosition.DistanceTo(trigger.GlobalPosition) <= BattleRules.StartRange
                && ClearLine(field, m.GlobalPosition, trigger.GlobalPosition))) return;

        // Who got the jump on whom, judged before anyone moves: whoever started it coming at the
        // other's back, a party reaching something that hadn't noticed them, or something that
        // lies in wait.
        // Judged from the leader, the one the player's steering: running at it counts as going at it.
        var toIt = (trigger.GlobalPosition - leader.GlobalPosition).Normalized();
        var running = leader.GetRealVelocity();
        var wentAtIt = partyFirst || (running.Length() > 20 && running.Normalized().Dot(toIt) > 0.5f);
        var fromBehind = !wentAtIt && leader.FacingWay.Dot(toIt) < -0.3f;
        var facingIt = leader.FacingWay.Dot(toIt) > 0.5f;
        var opening = BattleRules.OpeningFor(wentAtIt, fromBehind, facingIt, trigger.Def.Ambush);

        IsActive = true;
        ending = false;
        startedAt = Time.GetTicksMsec() / 1000.0;
        clock = new BattleClock();
        foes.Clear();
        frozen.Clear();
        foeSpots.Clear();
        spots.Clear();
        placed.Clear();
        counters.Clear();
        queue.Clear();
        queued.Clear();
        CallOffCombos();
        packTarget = null;
        foreach (var enemy in field.Enemies.Where(e => IsInstanceValid(e) && !e.IsDown))
        {
            var joins = enemy == trigger
                || enemy.GlobalPosition.DistanceTo(trigger.GlobalPosition) <= BattleRules.JoinRadius
                || enemy.GlobalPosition.DistanceTo(leader.GlobalPosition) <= BattleRules.JoinRadius * 0.8f;
            if (joins) foes.Add(enemy);
            else
            {
                enemy.Frozen = true;
                frozen.Add(enemy);
                heldAt[enemy] = enemy.GlobalPosition;
            }
        }

        Controls.Lock(this);
        Party.InBattle = true;
        var members = Party.OnField.Where(m => m.IsInsideTree()).OrderBy(m => m == leader ? 0 : 1).ToList();
        foeCentre = foes.Aggregate(Vector2.Zero, (sum, e) => sum + e.GlobalPosition) / foes.Count;
        // A boss fight is fought out in the middle of the map, where there's room for it.
        var boss = foes.FirstOrDefault(f => f.Def.Boss);
        Vector2? arena = boss is null ? null : Arena(field, boss.GlobalPosition);
        if (arena is { } middle)
        {
            foeCentre = middle;
            DevTools.Log($"battle: boss arena {middle.Round()}, {middle.DistanceTo(boss!.GlobalPosition):0} px from the boss; map middle {(field.Bounds.Size / 2)}");
        }
        var line = LineUp(field, leader.GlobalPosition, members.Count);
        partyCentre = line[0];
        for (var i = 0; i < members.Count; i++)
        {
            var member = members[i];
            var spot = line[i];
            spots[member.State.Id] = spot;
            member.JoinBattle();
            member.BattleGoal = spot;
            member.BattleLook = foeCentre;
            clock.Add(member.State.Id, BattleRules.PartyFillTime, BattleRules.StartingGauge(opening, isParty: true, luck));
        }
        // The enemies draw in round the middle of them, keeping roughly where they were.
        var drawn = foes.Select(e =>
        {
            if (e == boss && arena is { } middle) return ToCore(middle);
            var off = e.GlobalPosition - foeCentre;
            return ToCore(foeCentre + off.LimitLength(BattleRules.FoeRadius));
        }).ToList();
        var spread = BattleRules.Spread(drawn, 24);
        for (var i = 0; i < foes.Count; i++)
        {
            var foe = foes[i];
            var spot = ToGodot(spread[i]);
            if (!field.CanFightAt(spot)) spot = foe.GlobalPosition;
            foeSpots[foe] = spot;
            foe.JoinBattle();
            foe.BattleGoal = spot;
            foe.BattleLook = partyCentre;
            foe.Defeated += OnFoeDown;
            foe.Staggered += OnStaggered;
            clock.Add(IdOf(foe), BattleRules.EnemyFillTime(foe.Def), BattleRules.StartingGauge(opening, isParty: false, luck));
        }

        // The camera takes in the whole battle.
        anchor.GlobalPosition = Camera.Target?.GlobalPosition ?? leader.GlobalPosition;
        Camera.Target = anchor;
        CreateTween().TweenProperty(anchor, "global_position", (foeCentre + partyCentre) / 2, 0.45)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.Out);
        Sound.Play("notice");
        var (banner, colour) = opening switch
        {
            Opening.Ambush => ("AMBUSH!", new Color("e06850")),
            Opening.FirstStrike => ("FIRST STRIKE!", Ui.Accent),
            _ => ("BATTLE!", Ui.Accent),
        };
        DamageNumber.Spawn(leader.GetParent(), leader.GlobalPosition + new Vector2(0, -34), banner, colour);
        DevTools.Log($"battle: begins, {(partyFirst ? "party first" : trigger.Def.Id + " first")}, {opening}{(fromBehind ? " from behind" : wentAtIt && !partyFirst ? " (ran at it)" : "")}; foes {string.Join(", ", foes.Select(f => f.Def.Id))}; party {string.Join(", ", members.Select(m => $"{m.State.Id} {m.State.Hp}"))}");
        Menu.ShowStatus(this, members);
        Changed?.Invoke(true);
    }

    /// <summary>
    /// Where the party lines up: across the way from the enemies to the leader if there's room
    /// there, or turned a little further round each try until there is. Anyone who still can't
    /// fit stands where the leader is.
    /// </summary>
    List<Vector2> LineUp(FieldMap field, Vector2 leader, int count)
    {
        var way = leader - foeCentre;
        if (way.LengthSquared() < 1) way = Vector2.Down;
        var reach = way.Length();
        foreach (var turn in new[] { 0, 30, -30, 60, -60, 90, -90, 135, -135, 180 })
        {
            var from = foeCentre + way.Rotated(Mathf.DegToRad(turn)).Normalized() * reach;
            var line = BattleRules.Formation(ToCore(from), ToCore(foeCentre), count).Select(ToGodot).ToList();
            if (line.All(p => field.CanFightAt(p) && ClearLine(field, leader, p))) return line;
        }
        // Nowhere has room for the whole line: each takes the nearest free ground to their place in it.
        var first = BattleRules.Formation(ToCore(leader), ToCore(foeCentre), count).Select(ToGodot).ToList();
        var taken = new List<Vector2>();
        foreach (var p in first)
        {
            var spot = NearestFree(field, p, taken, leader) ?? leader;
            taken.Add(spot);
        }
        return taken;
    }

    /// <summary>The nearest spot to <paramref name="p"/>, within a few tiles, where someone can stand and nobody already is.</summary>
    /// <summary>How far a boss battle can move from where the boss was, towards the middle of the map.</summary>
    const float ArenaShift = 14 * FieldMap.Tile;

    /// <summary>
    /// Where a boss battle's fought: the middle of the map if the boss can get there and there's
    /// room round it for everyone, otherwise the roomiest spot between the boss and the middle
    /// (no further than <see cref="ArenaShift"/> from where the boss was); null if there's nowhere.
    /// </summary>
    static Vector2? Arena(FieldMap field, Vector2 from)
    {
        var middle = new Vector2(field.Bounds.Size.X / 2f, field.Bounds.Size.Y / 2f);
        var to = from.DistanceTo(middle) > ArenaShift ? from + (middle - from).Normalized() * ArenaShift : middle;
        bool Roomy(Vector2 at)
        {
            var open = 0;
            for (var i = 0; i < 16; i++)
                foreach (var r in new[] { 60f, 100f })
                    if (field.CanFightAt(at + Vector2.FromAngle(Mathf.Tau * i / 16) * r)) open++;
            return open >= 26;
        }
        // From the middle back towards the boss, the first spot with room that it can walk to.
        for (var t = 1f; t >= 0; t -= 0.2f)
        {
            var at = from.Lerp(to, t);
            if (NearestFree(field, at, [], at) is { } spot && Roomy(spot) && field.Path(from, spot).Count > 0) return spot;
        }
        return null;
    }

    static Vector2? NearestFree(FieldMap field, Vector2 p, List<Vector2> taken, Vector2 leader)
    {
        bool Free(Vector2 at) => field.CanFightAt(at) && taken.All(t => t.DistanceTo(at) >= 20) && ClearLine(field, leader, at);
        if (Free(p)) return p;
        for (var ring = 1; ring <= 4; ring++)
            for (var i = 0; i < 8 * ring; i++)
            {
                var at = p + Vector2.FromAngle(Mathf.Tau * i / (8 * ring)) * ring * 12;
                if (Free(at)) return at;
            }
        return null;
    }

    /// <summary>Whether someone can walk straight from one spot to the other without anything solid in the way.</summary>
    static bool ClearLine(FieldMap field, Vector2 from, Vector2 to)
    {
        var steps = Mathf.CeilToInt(from.DistanceTo(to) / 6);
        for (var i = 1; i <= steps; i++)
            if (!field.CanStand(from.Lerp(to, (float)i / steps))) return false;
        return true;
    }

    /// <summary>Over: everyone free again. <paramref name="ran"/>: the enemies left standing lose track of the party.</summary>
    void End(bool ran)
    {
        if (!IsActive) return;
        DevTools.Log($"battle: ends, {(ran ? "ran" : Party.OnField.All(m => m.IsDown) ? "party down" : "won")} after {Time.GetTicksMsec() / 1000.0 - startedAt:0.0} s; party {string.Join(", ", Party.OnField.Select(m => $"{m.State.Id} {m.State.Hp}/{m.State.MaxHp}"))}");
        IsActive = false;
        Menu.Close();
        Menu.HideStatus();
        choosing = null;
        Unpause();
        queue.Clear();
        queued.Clear();
        CallOffCombos();
        foreach (var foe in foes.Where(IsInstanceValid))
        {
            foe.Defeated -= OnFoeDown;
            foe.Staggered -= OnStaggered;
            if (!foe.IsDown) foe.LeaveBattle(lost: ran);
        }
        var drift = frozen.Where(e => IsInstanceValid(e) && heldAt.ContainsKey(e))
            .Select(e => $"{e.Def.Id} {e.GlobalPosition.DistanceTo(heldAt[e]):0}").ToList();
        if (drift.Count > 0) DevTools.Log($"battle: held outside it (px moved): {string.Join(", ", drift)}");
        heldAt.Clear();
        foreach (var enemy in frozen.Where(IsInstanceValid)) enemy.Frozen = false;
        foes.Clear();
        frozen.Clear();
        foreach (var member in Party.OnField) member.LeaveBattle();
        Party.InBattle = false;
        Party.ReformTrail();
        Camera.Target = Party.Leader;
        Controls.Unlock(this);
        grace = BattleRules.Grace;
        Changed?.Invoke(false);
    }

    /// <summary>The party was wiped out: the game-over screen takes it from here.</summary>
    public void Abort() => End(ran: false);

    void OnFoeDown(Enemy foe)
    {
        foe.Defeated -= OnFoeDown;
        foe.Staggered -= OnStaggered;
        clock.Remove(IdOf(foe));
        counters.Remove(foe);
    }

    void OnStaggered(Enemy foe)
    {
        DevTools.Log($"battle: {foe.Def.Id} broken");
        clock.Knock(IdOf(foe), BattleRules.StaggerKnock);
        // Cats and bears hit straight back once they get their feet.
        if (foe.Def.Counters) counters.Add(foe);
    }

    // ---- Each frame ------------------------------------------------------------------------------

    public override void _Process(double delta)
    {
        TurnsHere = !IsActive && Map() is { } here && TurnsOn(here);
        if (!IsActive)
        {
            grace = Math.Max(0, grace - delta);
            return;
        }
        if (Camera.Target != anchor) Camera.Target = anchor;
        TakePlaces();
        if (Menu.IsOpen && Settings.BattleTime == BattleTime.Wait)
        {
            // Back from the pause menu while picking: hold the battle again.
            Pause();
            return;
        }
        if (choosing is { IsDown: true })
        {
            Menu.Close();
            choosing = null;
        }

        if (!Foes.Any())
        {
            if (!acting && !ending) Run(Win());
            return;
        }
        if (Party.OnField.All(m => m.IsDown)) return;

        foreach (var foe in counters.ToList())
        {
            if (!IsInstanceValid(foe) || foe.IsDown) counters.Remove(foe);
            else if (!foe.IsReeling)
            {
                clock.Fill(IdOf(foe));
                counters.Remove(foe);
            }
        }

        clock.Tick((float)delta, Held);
        StartWaitingCombos();
        // Each enemy shows its own gauge under it.
        foreach (var foe in Foes) foe.BattleGauge = clock[IdOf(foe)];
        foreach (var foe in Foes.Where(f => clock.IsReady(IdOf(f)) && !queued.Contains(IdOf(f)) && !f.IsReeling).ToList())
            Enqueue(IdOf(foe), () => EnemyTurn(foe));

        if (choosing is null && !Menu.IsOpen && !devPending && (Settings.BattleTime == BattleTime.Active || !acting))
        {
            var ready = Party.OnField.FirstOrDefault(m => !m.IsDown && clock.IsReady(m.State.Id) && !queued.Contains(m.State.Id) && !InWaitingCombo(m));
            if (ready is not null) Choose(ready);
        }

        // Someone picking a command goes first (with "wait" battle time, the next turn waits for them).
        if (!acting && queue.Count > 0 && (Settings.BattleTime == BattleTime.Active || !Menu.IsOpen)) Run(Next());
    }

    bool Held(string id)
    {
        if (queued.Contains(id) || choosing?.State.Id == id) return true;
        if (Party.OnField.FirstOrDefault(m => m.State.Id == id) is { } member) return member.IsDown;
        return foes.FirstOrDefault(f => IsInstanceValid(f) && IdOf(f) == id) is { IsReeling: true };
    }

    void Choose(PartyMember member)
    {
        if (Autopilot)
        {
            foreach (var m in Party.OnField) m.State.ClearCooldowns();
            var foe = Foes.MinBy(f => f.GlobalPosition.DistanceSquaredTo(member.GlobalPosition));
            if (foe is not null) Enqueue(member.State.Id, () => Do(member, new BattleCommand.Attack(foe)));
            return;
        }
        choosing = member;
        member.Guarding = false;
        // Turns are what spaces techs out in a battle, not cooldowns.
        foreach (var m in Party.OnField) m.State.ClearCooldowns();
        member.Spotlight();
        Menu.Open(member, this, command =>
        {
            choosing = null;
            Unpause();
            Order(member, command);
        });
        if (Settings.BattleTime == BattleTime.Wait) Pause();
    }

    void Pause()
    {
        if (GetTree().Paused) return;
        GetTree().Paused = true;
        pausedForMenu = true;
    }

    void Unpause()
    {
        if (!pausedForMenu) return;
        pausedForMenu = false;
        GetTree().Paused = false;
    }

    /// <summary>
    /// What they picked, as their turn; a combo waits (holding their turn) until their partner's
    /// gauge is full too, and then takes both turns.
    /// </summary>
    void Order(PartyMember member, BattleCommand command, Action? done = null)
    {
        if (command is BattleCommand.Tech { Def.IsCombo: true } tech && Party.Partner(member, tech.Def) is { IsDown: false } partner)
        {
            // Their gauge (full, picked from the menu) stays so; it's kept out of the menu while it waits.
            waiting.Add(new WaitingCombo(member, partner, tech.Def, tech.Target, done));
            DevTools.Log($"battle: {tech.Def.Id} by {member.State.Id} waits for {partner.State.Id} (gauge {clock[partner.State.Id]:0.00}); energy {member.State.Energy}/{partner.State.Energy}");
            if (!clock.IsReady(partner.State.Id))
                DamageNumber.Spawn(member.GetParent(), member.GlobalPosition + new Vector2(0, -30), $"WAITING ON {partner.State.Def.Name.Split(' ')[0].ToUpperInvariant()}", new Color("f0b060"));
            return;
        }
        Enqueue(member.State.Id, async () =>
        {
            try { await Do(member, command); }
            finally { done?.Invoke(); }
        });
    }

    /// <summary>
    /// Combos whose partner has a turn now (gauge full, not picking or doing anything else) go on
    /// the queue as both of theirs; one whose pair has lost someone is called off (its user picks again).
    /// </summary>
    void StartWaitingCombos()
    {
        foreach (var w in waiting.ToList())
        {
            var (user, partner) = (w.User.State.Id, w.Partner.State.Id);
            if (w.User.IsDown || w.Partner.IsDown || !clock.Has(partner))
            {
                waiting.Remove(w);
                w.Done?.Invoke();
                continue;
            }
            if (!clock.AllReady(user, partner) || queued.Contains(user) || queued.Contains(partner) || choosing == w.Partner) continue;
            waiting.Remove(w);
            DevTools.Log($"battle: {w.Tech.Id} goes, both gauges full; energy {w.User.State.Energy}/{w.Partner.State.Energy}");
            Enqueue(user, async () =>
            {
                try { await Do(w.User, new BattleCommand.Tech(w.Tech, w.Target)); }
                finally
                {
                    queued.Remove(partner);
                    w.Done?.Invoke();
                }
            });
            // The partner's turn is the combo's too: it doesn't fill or come up while it waits its go.
            queued.Add(partner);
        }
    }

    /// <summary>Every waiting combo called off (the battle's begun afresh or over).</summary>
    void CallOffCombos()
    {
        foreach (var w in waiting.ToList()) w.Done?.Invoke();
        waiting.Clear();
    }

    void Enqueue(string id, Func<Task> act)
    {
        queued.Add(id);
        queue.Enqueue((id, act));
    }

    async Task Next()
    {
        var (id, act) = queue.Dequeue();
        DevTools.Log($"battle: turn {id}");
        var began = Time.GetTicksMsec();
        acting = true;
        try
        {
            await act();
        }
        catch (Exception e)
        {
            GD.PushError($"[battle] {e}");
        }
        finally
        {
            queued.Remove(id);
            clock.Spend(id);
            acting = false;
            BackToSpots();
            DevTools.Log($"battle: turn {id} done in {(Time.GetTicksMsec() - began) / 1000.0:0.0} s");
        }
    }

    async Task Win()
    {
        ending = true;
        await Seconds(0.9);
        End(ran: false);
    }

    /// <summary>
    /// For scripted runs: uses a combo (by its first user on the field, at the nearest enemy) or
    /// calls a legend, as if it had been picked from the menu, closing the menu if it's open.
    /// </summary>
    /// <summary>For scripted runs: every party turn is an attack on the nearest enemy, with no menu.</summary>
    public static bool Autopilot { get; set; }

    double startedAt;

    public void DevAct(string kind, string id)
    {
        if (kind == "auto")
        {
            Autopilot = id != "off";
            return;
        }
        if (!IsActive)
        {
            DevTools.Log($"battle: no battle for {kind} {id}");
            return;
        }
        if (Menu.IsOpen)
        {
            Menu.Close();
            choosing = null;
            Unpause();
        }
        var nearest = Foes.MinBy(f => f.GlobalPosition.DistanceSquaredTo(partyCentre));
        switch (kind)
        {
            case "combo" when GameData.Techs.Contains(id):
                var tech = GameData.Techs[id];
                if (Party.OnField.FirstOrDefault(m => tech.Users.Contains(m.State.Id) && !m.IsDown) is not { } user)
                {
                    DevTools.Log($"battle: nobody on the field for {id}");
                    return;
                }
                devPending = true;
                Order(user, new BattleCommand.Tech(tech, nearest), () => devPending = false);
                break;
            case "legend" when GameData.Legends.All.FirstOrDefault(l => l.Id == id) is { } legend:
                Party.Gauge.Value = LegendGauge.Max;
                devPending = true;
                Enqueue(Party.Leader.State.Id, async () =>
                {
                    try { await Do(Party.Leader, new BattleCommand.Legend(legend)); }
                    finally { devPending = false; }
                });
                break;
            default:
                DevTools.Log($"battle: can't {kind} {id}");
                break;
        }
    }

    // ---- The party's turns ----------------------------------------------------------------------

    async Task Do(PartyMember member, BattleCommand command)
    {
        if (member.IsDown || !IsActive) return;
        switch (command)
        {
            case BattleCommand.Attack attack:
                await Attack(member, Alive(attack.Target));
                break;
            case BattleCommand.Tech tech when tech.Def.IsCombo:
                await Combo(member, tech.Def, Alive(tech.Target));
                break;
            case BattleCommand.Tech tech:
                await Tech(member, tech.Def, Alive(tech.Target));
                break;
            case BattleCommand.Item item:
                Party.UseItem(item.Def, item.Ally.State);
                member.BattleLook = item.Ally.GlobalPosition;
                await Seconds(0.5);
                member.BattleLook = foeCentre;
                break;
            case BattleCommand.Legend legend:
                DevTools.Log($"battle: calling {legend.Def.Id}; foes {string.Join(", ", Foes.Select(f => $"{f.Def.Id} {f.Hp}"))}");
                await Summon(legend.Def);
                DevTools.Log($"battle: after {legend.Def.Id}; foes {string.Join(", ", Foes.Select(f => $"{f.Def.Id} {f.Hp}"))}; party {string.Join(", ", Party.OnField.Select(m => $"{m.State.Id} {m.State.Hp}"))}; outside the battle {string.Join(", ", frozen.Where(e => IsInstanceValid(e) && !e.IsDown).Select(e => $"{e.Def.Id} {e.Hp}"))}");
                break;
            case BattleCommand.Guard:
                member.Guarding = true;
                DamageNumber.Spawn(member.GetParent(), member.GlobalPosition + new Vector2(0, -30), "GUARD", new Color("b8c4d0"));
                Sound.Play("block", -4);
                await Seconds(0.3);
                break;
            case BattleCommand.Run when AgainstBoss:
                break;
            case BattleCommand.Run:
                Sound.Play("cancel");
                DamageNumber.Spawn(member.GetParent(), member.GlobalPosition + new Vector2(0, -30), "GOT AWAY", Ui.Text);
                await Seconds(0.3);
                End(ran: true);
                break;
        }
    }

    /// <summary>The target if it's still up, or the nearest enemy that is.</summary>
    Enemy? Alive(Enemy? target) =>
        target is not null && IsInstanceValid(target) && !target.IsDown ? target : Foes.MinBy(f => f.GlobalPosition.DistanceSquaredTo(partyCentre));

    async Task Attack(PartyMember member, Enemy? target)
    {
        if (target is null) return;
        var way = (member.GlobalPosition - target.GlobalPosition).Normalized();
        member.BattleGoal = target.GlobalPosition + way * (12 + 6 * target.Def.Scale);
        await Until(() => member.AtGoal || target.IsDown || member.IsDown, 1.8);
        if (!target.IsDown && !member.IsDown)
        {
            member.BattleGoal = null;
            member.BattleAttack(target.GlobalPosition + new Vector2(0, -6));
            // The blow lands as the swing does; how it lands was down to the roll.
            await Until(() => member.Striking || !member.Busy || member.IsDown, 1);
            var swing = AttackCombo.Single[0];
            if (!member.IsDown && IsInstanceValid(target) && !target.IsDown)
                Resolve(member, target, new Hit(swing.Power, member.Attack, swing.Knockback, member.GlobalPosition), tech: false);
            await Until(() => !member.Busy, 3);
        }
        await GoBack(member);
    }

    async Task Tech(PartyMember member, TechDef tech, Enemy? target)
    {
        Vector2 aim;
        if (tech.Effect == TechEffect.Heal || target is null)
        {
            // Into the middle of the party, so a heal reaches everyone.
            member.BattleGoal = partyCentre;
            aim = foeCentre;
        }
        else
        {
            var way = (member.GlobalPosition - target.GlobalPosition).Normalized();
            var stand = tech.Area == TechArea.Around ? 10 : Math.Clamp(tech.Reach * 0.5f, 14, 34);
            member.BattleGoal = target.GlobalPosition + way * stand;
            aim = target.GlobalPosition;
        }
        await Until(() => member.AtGoal || member.IsDown, 1.8);
        if (member.IsDown) return;
        member.BattleGoal = null;
        member.Aim(aim);
        if (member.TryTech(tech, aim) == TechReadiness.Ready)
        {
            await Until(() => member.TechLive || !member.Busy, 2);
            // Gran's techs come out as whichever tale she tells.
            if (member.TechLive && member.Casting is { } told && told.Effect != TechEffect.Heal)
                foreach (var (foe, from) in Caught(member, told, target, partner: null))
                    Resolve(member, foe, Blow(member, told, from), tech: true);
            await Until(() => !member.Busy, 4);
        }
        await GoBack(member);
    }

    /// <summary>The two halves of a combo go either side of the target, so it's in the line between them.</summary>
    async Task Combo(PartyMember member, TechDef tech, Enemy? target)
    {
        if (Party.Partner(member, tech) is not { IsDown: false } partner || target is null) return;
        var (mine, theirs) = ComboPlaces(member, partner, target);
        member.BattleGoal = mine;
        partner.BattleGoal = theirs;
        await Until(() => (member.AtGoal && partner.AtGoal) || member.IsDown || partner.IsDown || target.IsDown, 2.2);
        member.BattleGoal = partner.BattleGoal = null;
        var readiness = member.IsDown || partner.IsDown ? TechReadiness.Down : Party.UseTech(member, tech);
        DevTools.Log($"battle: {tech.Id} by {member.State.Id} and {partner.State.Id}: {readiness}, {member.GlobalPosition.DistanceTo(partner.GlobalPosition):0} apart");
        if (readiness == TechReadiness.Ready)
        {
            // It takes the partner's turn too (the user's goes when this turn's done).
            clock.Spend(partner.State.Id);
            await Until(() => member.TechLive || !member.Busy, 2);
            if (member.TechLive)
                foreach (var (foe, from) in Caught(member, tech, target, partner))
                    Resolve(member, foe, Blow(member, tech, from), tech: true);
            await Until(() => !member.Busy && !partner.Busy, 4);
        }
        await Task.WhenAll(GoBack(member), GoBack(partner));
    }

    /// <summary>
    /// Where a combo's pair stand: either side of the target, across the way the party faces it if
    /// there's clear ground there that each can walk straight to, or turned further round the
    /// target (and closer in) until there is. Each takes whichever side is nearer them.
    /// </summary>
    (Vector2 Mine, Vector2 Theirs) ComboPlaces(PartyMember member, PartyMember partner, Enemy target)
    {
        var field = Map();
        var t = target.GlobalPosition;
        foreach (var spread in new[] { BattleRules.ComboSpread, BattleRules.ComboSpread * 0.75f })
            foreach (var turn in new[] { 0, 30, -30, 60, -60, 90, -90, 120, -120, 150 })
            {
                var from = t + (partyCentre - t).Rotated(Mathf.DegToRad(turn));
                var (a, b) = BattleRules.ComboSpots(ToCore(t), ToCore(from), spread);
                var (one, two) = (ToGodot(a), ToGodot(b));
                // Whoever's nearer a side takes it.
                if (member.GlobalPosition.DistanceTo(two) + partner.GlobalPosition.DistanceTo(one)
                    < member.GlobalPosition.DistanceTo(one) + partner.GlobalPosition.DistanceTo(two)) (one, two) = (two, one);
                if (field is null) return (one, two);
                if (field.CanFightAt(one) && field.CanFightAt(two)
                    && ClearLine(field, member.GlobalPosition, one) && ClearLine(field, partner.GlobalPosition, two))
                    return (one, two);
            }
        var (x, y) = BattleRules.ComboSpots(ToCore(t), ToCore(partyCentre));
        return (ToGodot(x), ToGodot(y));
    }

    /// <summary>
    /// Who a tech catches: the enemy it was aimed at, and any other in its area (round the user, out
    /// in front of them, or on the line between a combo's pair), each with where the blow comes from.
    /// </summary>
    List<(Enemy Foe, Vector2 From)> Caught(PartyMember user, TechDef tech, Enemy? aimed, PartyMember? partner)
    {
        var at = user.GlobalPosition;
        var caught = new List<(Enemy, Vector2)>();
        foreach (var foe in Foes)
        {
            var r = foe.GlobalPosition - at;
            var slack = 6 * foe.Def.Scale;
            var inside = false;
            var from = at;
            switch (tech.Area)
            {
                case TechArea.Around:
                    // Everything in the group round its user, in a battle.
                    inside = r.Length() <= Math.Max(tech.Reach, BattleRules.AroundReach) + slack;
                    break;
                case TechArea.Front:
                    // A lunge carries on through: anything behind its target, or bowled into beside it.
                    var along = r.Dot(user.FacingWay);
                    inside = along >= 0 && along <= BattleRules.FrontReach(tech) + slack && Mathf.Abs(r.Cross(user.FacingWay)) <= tech.Width / 2 + slack
                        || tech.Lunge > 0 && aimed is not null && foe != aimed && foe.GlobalPosition.DistanceTo(aimed.GlobalPosition) <= BattleRules.BowlReach + slack;
                    break;
                case TechArea.Between when partner is not null:
                    inside = DistanceToLine(foe.GlobalPosition, at, partner.GlobalPosition) <= tech.Width / 2 + slack;
                    from = (at + partner.GlobalPosition) / 2;
                    break;
            }
            if (inside || foe == aimed) caught.Add((foe, from));
        }
        return caught;
    }

    static float DistanceToLine(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = ab.LengthSquared() < 1 ? 0 : Mathf.Clamp((p - a).Dot(ab) / ab.LengthSquared(), 0, 1);
        return p.DistanceTo(a + ab * t);
    }

    /// <summary>A tech's blow in a battle: harder than its power says (see <see cref="BattleRules.TechPower"/>).</summary>
    static Hit Blow(PartyMember user, TechDef tech, Vector2 from) =>
        new((int)MathF.Round(tech.Power * BattleRules.TechPower), user.Attack, tech.Knockback, from, tech.Breaks, tech.Pulls, tech.Stuns, tech.Blinds);

    /// <summary>
    /// A party member's blow on an enemy: the roll says whether it lands, misses or is dodged, and
    /// the enemy shows it (anything reeling can't dodge).
    /// </summary>
    void Resolve(PartyMember member, Enemy foe, Hit hit, bool tech)
    {
        // Anything reeling or broken can't get out of the way, or guard.
        var open = foe.IsReeling || foe.IsBroken;
        var evasion = open ? 0 : BattleOdds.EnemyEvasion(foe.Def, member.State.Level);
        var block = foe.Def.Guards && !open ? BattleOdds.BlockChance : 0;
        var rolled = BattleOdds.Roll(evasion, luck.NextDouble(), tech, block);
        DevTools.Log($"battle: {member.State.Id} -> {foe.Def.Id}: {rolled} (hp {foe.Hp})");
        switch (rolled)
        {
            case Outcome.Hit or Outcome.Block:
                // A block still lands, but only a quarter of it gets through (the enemy shows GUARD).
                foe.BattleBlock = rolled == Outcome.Block;
                if (foe.TakeHit(hit)) member.CreditHit(foe, swing: !tech);
                foe.BattleBlock = false;
                // A lasso or a line yanks it off its feet: it loses part of its turn.
                if (hit.Pulls && !foe.IsDown)
                {
                    clock.Knock(IdOf(foe), BattleRules.YankKnock);
                    Say(foe, "YANKED");
                }
                break;
            case Outcome.Dodge:
                foe.Hop(member.GlobalPosition);
                Say(foe, "DODGE");
                break;
            default:
                Say(foe, "MISS");
                break;
        }
    }

    void Say(Node2D over, string what)
    {
        Sound.Play("swing", -6);
        var scale = over is Enemy e ? e.Def.Scale : 1;
        DamageNumber.Spawn(over.GetParent(), over.GlobalPosition + new Vector2(0, -26 * scale), what, new Color("c8d0dc"));
    }

    async Task GoBack(PartyMember member)
    {
        if (member.IsDown) return;
        member.BattleGoal = spots.GetValueOrDefault(member.State.Id, partyCentre);
        member.BattleLook = foeCentre;
        // Off they go; the next turn needn't wait for them to get all the way back.
        await Seconds(0.25);
    }

    /// <summary>
    /// Once someone's done walking to their place at the start, their spot is where they stand: a
    /// body that can't quite fit the spot planned for it (a tree's branches, a fence post) comes
    /// back to where it really stood, not to the same few pixels short each time.
    /// </summary>
    void TakePlaces()
    {
        foreach (var member in Party.OnField)
            if (!placed.Contains(member) && spots.TryGetValue(member.State.Id, out var spot)
                && member.BattleGoal is { } goal && goal == spot && member.AtGoal)
            {
                placed.Add(member);
                spots[member.State.Id] = member.GlobalPosition;
            }
        foreach (var foe in Foes)
            if (!placed.Contains(foe) && foeSpots.TryGetValue(foe, out var spot)
                && foe.BattleGoal is { } goal && goal == spot && foe.AtGoal)
            {
                placed.Add(foe);
                foeSpots[foe] = foe.GlobalPosition;
            }
    }

    /// <summary>How far off their spot someone can be before they walk back to it.</summary>
    const float OffSpot = 4;

    /// <summary>
    /// After each turn, everyone still up who's been knocked back, dodged, hopped or lunged off the
    /// spot they took when the battle began walks back to it, so the lines hold their shape.
    /// </summary>
    void BackToSpots()
    {
        if (!IsActive) return;
        var sent = new List<string>();
        foreach (var member in Party.OnField)
            if (!member.IsDown && spots.TryGetValue(member.State.Id, out var spot) && member.GlobalPosition.DistanceTo(spot) > OffSpot)
            {
                sent.Add($"{member.State.Id} {member.GlobalPosition.DistanceTo(spot):0}");
                member.BattleGoal = spot;
                member.BattleLook = foeCentre;
            }
        foreach (var foe in Foes)
            if (foeSpots.TryGetValue(foe, out var spot) && foe.GlobalPosition.DistanceTo(spot) > OffSpot)
            {
                sent.Add($"{foe.Def.Id} {foe.GlobalPosition.DistanceTo(spot):0}");
                foe.BattleGoal = spot;
                foe.BattleLook = partyCentre;
            }
        if (sent.Count > 0) DevTools.Log($"battle: back to spots: {string.Join(", ", sent)}");
    }

    // ---- The enemies' turns ---------------------------------------------------------------------

    async Task EnemyTurn(Enemy foe)
    {
        if (!IsInstanceValid(foe) || foe.IsDown || !IsActive) return;
        await Until(() => !foe.IsReeling, 2);
        // Its turn: it gathers itself, and a break's over.
        foe.TakesTurn();
        var targets = Party.OnField.Where(m => !m.IsDown).ToList();
        if (targets.Count == 0 || foe.IsDown) return;

        // A pack goes for the same one; anything else for one of the two nearest.
        PartyMember target;
        if (foe.Def.Pack && packTarget is { IsDown: false } prey && targets.Contains(prey)) target = prey;
        else target = targets.OrderBy(m => m.GlobalPosition.DistanceSquaredTo(foe.GlobalPosition)).Take(2).ElementAt(luck.Next(Math.Min(2, targets.Count)));
        if (foe.Def.Pack) packTarget = target;

        // How it turns out is decided now; the lunge or the throw only shows it. Anyone caught in a
        // net, or busy, can't dodge.
        var evasion = target.Busy ? 0 : BattleOdds.PartyEvasion(target.State.Level, foe.Def.Level);
        var outcome = BattleOdds.Roll(evasion, luck.NextDouble(), miss: foe.IsBlind ? BattleRules.BlindMiss : null);
        var side = (target.GlobalPosition - foe.GlobalPosition).Normalized().Orthogonal() * (luck.Next(2) == 0 ? 1 : -1);

        // Something big with a sweep uses it when it can catch more than one, and now and then anyway.
        if (foe.Def.SweepRange > 0 && (targets.Count(m => m.GlobalPosition.DistanceTo(target.GlobalPosition) <= foe.Def.SweepRange * 1.6f) >= 2 || luck.NextDouble() < 0.3))
        {
            await Sweep(foe, target, targets);
            return;
        }

        if (foe.Def.Throw is { } thrown)
        {
            foe.BattleLook = target.GlobalPosition;
            foe.WindUp();
            await Seconds(foe.Def.WindUp + 0.2);
            if (!foe.IsDown && !foe.IsReeling)
            {
                // A miss goes wide; anything else comes right at them.
                var at = outcome == Outcome.Miss ? target.GlobalPosition + side * 22 : target.GlobalPosition;
                var flight = foe.Strike(at);
                if (outcome == Outcome.Dodge)
                {
                    await Seconds(flight * 0.6);
                    target.Sidestep(side);
                    await Seconds(flight * 0.4);
                }
                else await Seconds(flight);
                Land(foe, target, outcome, new Hit(thrown.Power, foe.Def.Attack, thrown.Holds > 0 ? 30 : 110, foe.GlobalPosition, Stuns: thrown.Holds));
                await Seconds(0.3);
            }
            foe.EndStrike();
            return;
        }

        var way = (foe.GlobalPosition - target.GlobalPosition).Normalized();
        foe.BattleGoal = target.GlobalPosition + way * (foe.Def.AttackRange * 0.6f + 6 * foe.Def.Scale);
        await Until(() => foe.AtGoal || foe.IsDown || foe.IsReeling, 2.5);
        foe.BattleGoal = null;
        if (!foe.IsDown && !foe.IsReeling && !target.IsDown)
        {
            foe.BattleLook = target.GlobalPosition;
            // The shudder is the warning, with a beat to see it.
            foe.WindUp();
            await Seconds(foe.Def.WindUp + 0.15);
            if (!foe.IsDown && !foe.IsReeling)
            {
                var arrives = foe.Strike(target.GlobalPosition);
                // A dodge gets out of the way as it comes.
                if (outcome == Outcome.Dodge) target.Sidestep(side);
                await Seconds(arrives);
                Land(foe, target, outcome, new Hit(foe.Def.Power, foe.Def.Attack, 170, foe.GlobalPosition));
                await Seconds(Math.Max(0, foe.Def.AttackTime - arrives) + 0.1);
            }
            foe.EndStrike();
            await Seconds(0.2);
        }
        if (IsInstanceValid(foe) && !foe.IsDown)
        {
            foe.BattleGoal = foeSpots.GetValueOrDefault(foe, foe.GlobalPosition);
            foe.BattleLook = partyCentre;
        }
        await Seconds(0.2);
    }

    /// <summary>
    /// A sweep all round: it walks in among the party, winds up, and everyone within its reach is
    /// rolled for on their own (each can be missed or dodge it).
    /// </summary>
    async Task Sweep(Enemy foe, PartyMember target, List<PartyMember> party)
    {
        // Into the middle of whoever's nearest the target.
        var near = party.Where(m => m.GlobalPosition.DistanceTo(target.GlobalPosition) <= foe.Def.SweepRange * 1.6f).ToList();
        var middle = near.Aggregate(Vector2.Zero, (sum, m) => sum + m.GlobalPosition) / near.Count;
        var way = (foe.GlobalPosition - middle).Normalized();
        foe.BattleGoal = middle + way * (foe.Def.SweepRange * 0.5f);
        await Until(() => foe.AtGoal || foe.IsDown || foe.IsReeling, 2.5);
        foe.BattleGoal = null;
        if (!foe.IsDown && !foe.IsReeling)
        {
            foe.BattleLook = middle;
            foe.WindUp();
            await Seconds(foe.Def.WindUp + 0.2);
            if (!foe.IsDown && !foe.IsReeling)
            {
                foe.SweepShow();
                await Seconds(foe.Def.AttackTime * 0.5);
                foreach (var m in party.Where(m => !m.IsDown && m.GlobalPosition.DistanceTo(foe.GlobalPosition) <= foe.Def.SweepRange + 10))
                {
                    var evasion = m.Busy ? 0 : BattleOdds.PartyEvasion(m.State.Level, foe.Def.Level);
                    var outcome = BattleOdds.Roll(evasion, luck.NextDouble(), miss: foe.IsBlind ? BattleRules.BlindMiss : null);
                    if (outcome == Outcome.Dodge) m.Sidestep(m.GlobalPosition - foe.GlobalPosition);
                    Land(foe, m, outcome, new Hit(foe.Def.SweepPower, foe.Def.Attack, 220, foe.GlobalPosition));
                }
                await Seconds(foe.Def.AttackTime * 0.5 + 0.1);
            }
            foe.EndStrike();
            await Seconds(0.2);
        }
        if (IsInstanceValid(foe) && !foe.IsDown)
        {
            foe.BattleGoal = foeSpots.GetValueOrDefault(foe, foe.GlobalPosition);
            foe.BattleLook = partyCentre;
        }
        await Seconds(0.2);
    }

    /// <summary>An enemy's blow arriving: it hurts if the roll said so, and otherwise says why not.</summary>
    void Land(Enemy foe, PartyMember target, Outcome outcome, Hit hit)
    {
        if (!IsInstanceValid(foe) || foe.IsDown || target.IsDown) return;
        DevTools.Log($"battle: {foe.Def.Id} -> {target.State.Id}: {outcome}");
        if (outcome == Outcome.Hit) target.TakeHit(hit);
        else Say(target, outcome == Outcome.Dodge ? "DODGE" : "MISS");
    }

    // ---- Waiting --------------------------------------------------------------------------------

    /// <summary>Waits (in battle time, so not while it's paused) until <paramref name="done"/> or the time runs out.</summary>
    async Task Until(Func<bool> done, double limit)
    {
        double waited = 0;
        while (!done() && waited < limit)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
            if (!GetTree().Paused) waited += GetPhysicsProcessDeltaTime();
        }
    }

    Task Seconds(double seconds) => Until(() => false, seconds);

    static async void Run(Task task)
    {
        try
        {
            await task;
        }
        catch (Exception e)
        {
            GD.PushError($"[battle] {e}");
        }
    }

    static NVector2 ToCore(Vector2 v) => new(v.X, v.Y);
    static Vector2 ToGodot(NVector2 v) => new(v.X, v.Y);
}
