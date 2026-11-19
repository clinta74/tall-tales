using System.Numerics;
using TallTales.Core.Combat;
using TallTales.Core.Party;

namespace TallTales.Core.Tests;

public class CombatTests
{
    [Fact]
    public void Even_attack_and_defense_deal_the_power_with_a_little_spread()
    {
        Assert.Equal(9, Damage.Calculate(10, 8, 8, roll: 0));
        Assert.Equal(10, Damage.Calculate(10, 8, 8, roll: 0.5));
        Assert.Equal(11, Damage.Calculate(10, 8, 8, roll: 1));
    }

    [Fact]
    public void Stronger_attackers_hit_harder_and_every_hit_does_something()
    {
        var even = Damage.Calculate(10, 10, 10, 0.5);
        Assert.True(Damage.Calculate(10, 20, 10, 0.5) > even);
        Assert.True(Damage.Calculate(10, 5, 10, 0.5) < even);
        Assert.Equal(1, Damage.Calculate(1, 1, 999, 0));
        Assert.Equal(0, Damage.Calculate(0, 10, 10, 0.5));
    }

    static readonly AttackStep Quick = new(Power: 5, WindUp: 0.1f, Active: 0.1f, Recover: 0.2f, Knockback: 50, Lunge: 0);

    [Fact]
    public void One_press_swings_once_through_every_phase()
    {
        var combo = new AttackCombo([Quick, Quick, Quick]);

        Assert.Equal(ComboEvent.SwingStarted, combo.Press());
        Assert.Equal(1, combo.Step);
        Assert.Equal(SwingPhase.WindUp, combo.Phase);

        Assert.Equal(ComboEvent.HitStarted, combo.Tick(0.15f));
        Assert.Equal(ComboEvent.HitEnded, combo.Tick(0.1f));
        Assert.Equal(SwingPhase.Recover, combo.Phase);
        Assert.Equal(ComboEvent.Ended, combo.Tick(0.2f));
        Assert.False(combo.IsAttacking);
        Assert.Equal(0, combo.Step);
    }

    [Fact]
    public void A_press_during_a_swing_chains_the_next_as_soon_as_it_stops_hitting()
    {
        var combo = new AttackCombo([Quick, Quick, Quick]);
        combo.Press();
        Assert.Equal(ComboEvent.None, combo.Press()); // queued during the wind-up

        var events = combo.Tick(0.25f);

        Assert.True(events.HasFlag(ComboEvent.HitStarted));
        Assert.True(events.HasFlag(ComboEvent.HitEnded));
        Assert.True(events.HasFlag(ComboEvent.SwingStarted));
        Assert.Equal(2, combo.Step);
        Assert.Equal(SwingPhase.WindUp, combo.Phase);
    }

    [Fact]
    public void A_press_during_recovery_chains_at_once_but_not_past_the_last_swing()
    {
        var combo = new AttackCombo([Quick, Quick]);
        combo.Press();
        combo.Tick(0.25f);
        Assert.Equal(SwingPhase.Recover, combo.Phase);

        Assert.Equal(ComboEvent.SwingStarted, combo.Press());
        Assert.Equal(2, combo.Step);

        combo.Tick(0.25f);
        Assert.Equal(ComboEvent.None, combo.Press());
        Assert.Equal(2, combo.Step);
        Assert.Equal(ComboEvent.Ended, combo.Tick(0.2f));
    }

    [Fact]
    public void Cancelling_mid_swing_ends_the_hit()
    {
        var combo = new AttackCombo([Quick]);
        combo.Press();
        combo.Tick(0.15f);

        Assert.Equal(ComboEvent.HitEnded | ComboEvent.Ended, combo.Cancel());
        Assert.False(combo.IsAttacking);
        Assert.Equal(ComboEvent.None, combo.Cancel());
    }

    [Fact]
    public void The_basic_combo_ends_on_a_heavy_hit()
    {
        var steps = AttackCombo.Basic;
        Assert.Equal(3, steps.Count);
        Assert.True(steps[2].Power > steps[0].Power);
        Assert.True(steps[2].Knockback > steps[0].Knockback);
    }

    static EnemyDef Critter() => new("critter", "Critter", "jackalope", MaxHp: 30, Attack: 8, Defense: 4, Power: 6,
        Speed: 40, ChaseSpeed: 70, Sight: 80, AttackRange: 30, AttackSpeed: 200, WindUp: 0.5f, AttackTime: 0.3f, Recover: 0.8f);

    static readonly Vector2 Home = new(100, 100);

    static EnemyIntent Run(EnemyBrain brain, Vector2 self, Vector2? target, float seconds, float step = 1 / 60f)
    {
        EnemyIntent intent = default;
        for (var t = 0f; t < seconds; t += step) intent = brain.Think(new Senses(self, Home, target), step);
        return intent;
    }

    [Fact]
    public void Ignores_the_party_out_of_sight_and_wanders_near_home()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        var far = Home + new Vector2(200, 0);

        var wandered = false;
        for (var i = 0; i < 600; i++)
        {
            var intent = brain.Think(new Senses(Home, Home, far), 1 / 60f);
            Assert.NotEqual(EnemyMood.Notice, intent.Mood);
            wandered |= intent.Mood == EnemyMood.Wander && intent.Velocity != Vector2.Zero;
        }
        Assert.True(wandered);
    }

    [Fact]
    public void Notices_then_chases_then_winds_up_then_lunges_then_recovers()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        var target = Home + new Vector2(60, 0);

        Assert.Equal(EnemyMood.Notice, brain.Think(new Senses(Home, Home, target), 0.01f).Mood);
        var chase = Run(brain, Home, target, 0.5f);
        Assert.Equal(EnemyMood.Chase, chase.Mood);
        Assert.True(chase.Velocity.X > 0 && MathF.Abs(chase.Velocity.Length() - 70) < 0.01f);

        var close = target - new Vector2(20, 0);
        Assert.Equal(EnemyMood.WindUp, brain.Think(new Senses(close, Home, target), 0.01f).Mood);
        Assert.Equal(Vector2.Zero, Run(brain, close, target, 0.45f).Velocity);

        var lunge = Run(brain, close, target, 0.1f);
        Assert.Equal(EnemyMood.Attack, lunge.Mood);
        Assert.True(lunge.Hitting);
        Assert.Equal(200, lunge.Velocity.X, 0.01f);

        Assert.Equal(EnemyMood.Recover, Run(brain, close, target, 0.3f).Mood);
        Assert.Equal(EnemyMood.Chase, Run(brain, close, target + new Vector2(40, 0), 0.85f).Mood);
    }

    [Fact]
    public void A_lunge_that_connects_stops_there()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        var target = Home + new Vector2(20, 0);
        Run(brain, Home, target, 1.1f);
        Assert.Equal(EnemyMood.Attack, brain.Mood);

        brain.Landed();

        Assert.Equal(EnemyMood.Recover, brain.Mood);
        Assert.Equal(Vector2.Zero, brain.Think(new Senses(Home, Home, target), 0.01f).Velocity);
    }

    [Fact]
    public void A_hit_that_breaks_its_poise_staggers_it_and_brings_it_after_the_party()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        var target = Home + new Vector2(100, 0); // out of sight

        Assert.True(brain.Hurt(0.3f, 999));
        Assert.Equal(EnemyMood.Hurt, Run(brain, Home, target, 0.2f).Mood);
        Assert.Equal(EnemyMood.Chase, Run(brain, Home, target, 0.5f).Mood);
    }

    [Fact]
    public void Gives_up_a_chase_too_far_from_home_and_goes_back_without_turning_round()
    {
        var def = Critter();
        var brain = new EnemyBrain(def, new Random(1));
        Run(brain, Home, Home + new Vector2(50, 0), 0.6f);
        Assert.Equal(EnemyMood.Chase, brain.Mood);

        var strayed = Home + new Vector2(def.Leash + 5, 0);
        var target = strayed + new Vector2(50, 0);
        var back = brain.Think(new Senses(strayed, Home, target), 0.01f);
        Assert.Equal(EnemyMood.Wander, back.Mood);
        Assert.True(back.Velocity.X < 0);

        // Still within sight on the way back, but it keeps going home.
        Assert.Equal(EnemyMood.Wander, Run(brain, strayed, target, 0.5f).Mood);
    }

    [Fact]
    public void Once_its_in_a_fight_it_stays_in_it_however_far_from_home()
    {
        var def = Critter();
        var brain = new EnemyBrain(def, new Random(1));
        Run(brain, Home, Home + new Vector2(50, 0), 0.6f);
        brain.Hurt(0.35f, 1);
        Assert.True(brain.Fighting);

        // Well past where it would usually give up and go home, it keeps after them.
        var strayed = Home + new Vector2(def.Leash + 40, 0);
        var target = strayed + new Vector2(def.LoseSight + 10, 0);
        Assert.Equal(EnemyMood.Chase, Run(brain, strayed, target, 0.5f).Mood);

        // Only once they're well and truly gone does it give up.
        var gone = strayed + new Vector2(def.LoseSight * EnemyBrain.FightingSight + 10, 0);
        Assert.Equal(EnemyMood.Wander, brain.Think(new Senses(strayed, Home, gone), 0.01f).Mood);
        Assert.False(brain.Fighting);
    }

    [Fact]
    public void Nobody_standing_means_nobody_to_chase()
    {
        var brain = new EnemyBrain(Critter(), new Random(1));
        Run(brain, Home, Home + new Vector2(50, 0), 0.6f);

        Assert.Equal(EnemyMood.Wander, brain.Think(new Senses(Home + new Vector2(10, 0), Home, null), 0.01f).Mood);
    }

    [Fact]
    public void Enemy_book_reads_enemies_with_default_timings()
    {
        var book = new EnemyBook();
        book.Load("""
            { "jackalope": { "name": "Jackalope", "look": "jackalope", "hp": 40, "attack": 9, "defense": 4, "power": 8,
                             "speed": 45, "chaseSpeed": 70, "sight": 88, "attackRange": 40, "attackSpeed": 210, "windUp": 0.6 } }
            """, "test");

        var j = book["jackalope"];
        Assert.Equal(40, j.MaxHp);
        Assert.Equal(0.6f, j.WindUp, 0.001f);
        Assert.Equal(0.3f, j.AttackTime, 0.001f);
        Assert.Throws<FormatException>(() => new EnemyBook().Load("""{ "x": { "name": "X", "look": "x" } }""", "test"));
        Assert.Throws<FormatException>(() => new EnemyBook().Load("""{ "x": { "name": "X", "look": "x", "hp": -1 } }""", "test"));
    }

    [Fact]
    public void Leadership_passes_on_when_the_leader_drops_and_the_party_is_wiped_when_all_are_down()
    {
        var party = new PartyRoster(new CharacterDef("lead", "W", "lead", 100, 20));
        party.Join(new CharacterDef("pete", "P", "lumberjack", 100, 20));

        Assert.False(party.PassLeadIfDown());
        party["lead"].Hp = 0;
        Assert.True(party.PassLeadIfDown());
        Assert.Equal("pete", party.Leader.Id);
        Assert.False(party.IsWiped);

        party["pete"].Hp = 0;
        Assert.False(party.PassLeadIfDown());
        Assert.True(party.IsWiped);
    }

    [Fact]
    public void Revive_brings_back_part_of_their_hp_and_restore_brings_back_all()
    {
        var member = new PartyMemberState(new CharacterDef("lead", "W", "lead", 100, 20));
        Assert.False(member.Revive(0.25f));

        member.Hp = 0;
        member.Energy = 0;
        Assert.True(member.Revive(0.25f));
        Assert.Equal(25, member.Hp);

        member.Restore();
        Assert.Equal(100, member.Hp);
        Assert.Equal(20, member.Energy);
    }
}
