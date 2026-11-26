using System.Numerics;
using TallTales.Core.Combat;

namespace TallTales.Core.Tests;

public class BattleTests
{
    static EnemyDef Wolf()
    {
        var book = new EnemyBook();
        book.Load("""
            { "wolf": { "name": "Wolf", "look": "wolf", "hp": 60, "attack": 10, "defense": 4, "power": 8,
                        "speed": 40, "chaseSpeed": 96, "sight": 150, "attackRange": 30, "attackSpeed": 200 },
              "bear": { "name": "Bear", "look": "bear", "heavy": true, "hp": 200, "attack": 14, "defense": 8, "power": 14,
                        "speed": 26, "chaseSpeed": 60, "sight": 90, "attackRange": 30, "attackSpeed": 150 } }
            """, "enemies.json");
        return book["wolf"];
    }

    [Fact]
    public void Gauges_fill_at_their_own_pace_and_stop_when_full()
    {
        var clock = new BattleClock();
        clock.Add("wren", 3);
        clock.Add("wolf", 2);
        clock.Tick(1);
        Assert.Equal(1 / 3f, clock["wren"], 3);
        Assert.Equal(0.5f, clock["wolf"], 3);
        clock.Tick(1.5f);
        Assert.Equal(["wolf"], clock.Ready);
        clock.Tick(5);
        Assert.Equal(["wren", "wolf"], clock.Ready);
        Assert.Equal(1f, clock["wolf"]);

        clock.Spend("wolf");
        Assert.Equal(0f, clock["wolf"]);
    }

    static EnemyBrain Battling(EnemyDef def)
    {
        var brain = new EnemyBrain(def, new Random(1)) { TurnBased = true };
        brain.Wait(0.01f);
        return brain;
    }

    [Fact]
    public void In_a_battle_poise_only_comes_back_with_its_turn()
    {
        var brain = Battling(Wolf());
        var poise = brain.Poise;
        Assert.False(brain.Hurt(0.1f, poise / 2));
        // Seconds go by between turns; in a battle that doesn't steady it.
        brain.Wait(10);
        Assert.Equal(poise / 2, brain.Poise, 3);
        Assert.Equal(0.5f, brain.PoiseShare, 3);
        brain.TakesTurn();
        Assert.Equal(poise, brain.Poise);
        Assert.Equal(1, brain.PoiseShare);
    }

    [Fact]
    public void Broken_it_stays_broken_till_its_turn_and_cant_break_again()
    {
        var brain = Battling(Wolf());
        Assert.False(brain.Hurt(0.1f, brain.Poise * 0.6f));
        Assert.True(brain.Hurt(0.1f, brain.Poise));
        Assert.True(brain.Broken);
        Assert.Equal(0, brain.PoiseShare);
        // The reel wears off, but it's still broken.
        brain.Wait(EnemyBrain.StaggerTime + 0.1f);
        Assert.False(brain.IsReeling);
        Assert.True(brain.Broken);
        Assert.False(brain.Hurt(0.1f, 1000));
        brain.TakesTurn();
        Assert.False(brain.Broken);
        // Out of a battle it's the old way: a stagger, then steady for a while, poise back after a pause.
        var field = new EnemyBrain(Wolf(), new Random(1));
        field.Wait(0.01f);
        Assert.True(field.Hurt(0.1f, 1000));
        Assert.False(field.Broken);
        Assert.Equal(1, field.PoiseShare);
    }

    [Fact]
    public void In_a_battle_techs_outweigh_a_plain_swing_and_lunges_carry_through_the_line()
    {
        var techs = new Techs.TechBook();
        techs.Load("""
            { "log_roll": { "name": "Log Roll", "text": "x", "users": ["pete"], "cost": 6, "cooldown": 3, "effect": "damage", "area": "front",
                            "power": 9, "knockback": 180, "reach": 16, "width": 20, "windUp": 0.08, "active": 0.25, "recover": 0.25, "lunge": 260 } }
            """, "techs.json");
        var roll = techs["log_roll"];
        Assert.True(roll.Power * BattleRules.TechPower > 14);
        Assert.Equal(16 + 260 * 0.25f, BattleRules.FrontReach(roll), 3);
        // A blinded enemy misses much more often.
        Assert.Equal(Outcome.Miss, BattleOdds.Roll(0, 0.3, miss: BattleRules.BlindMiss));
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0, 0.3));
    }

    [Fact]
    public void A_combo_needs_both_gauges_full_and_energy_doesnt_come_back_in_a_battle()
    {
        var clock = new BattleClock();
        clock.Add("pete", 2);
        clock.Add("gran", 4);
        clock.Tick(2);
        Assert.True(clock.IsReady("pete"));
        Assert.False(clock.AllReady("pete", "gran"));
        clock.Tick(2);
        Assert.True(clock.AllReady("pete", "gran"));
        clock.Spend("pete");
        clock.Spend("gran");
        Assert.Equal((0f, 0f), (clock["pete"], clock["gran"]));

        Assert.Equal(0, BattleRules.EnergyPerSecond(inBattle: true));
        Assert.True(BattleRules.EnergyPerSecond(inBattle: false) > 0);
    }

    [Fact]
    public void Heals_grow_with_whoevers_healing()
    {
        Assert.Equal(30, Techs.TechRules.ScaledHeal(30, 1));
        Assert.Equal(64, Techs.TechRules.ScaledHeal(30, 10));
        Assert.True(Techs.TechRules.ScaledHeal(30, 20) > 100);
    }

    [Fact]
    public void A_blinded_enemy_gets_its_sight_back_while_it_waits_its_turn()
    {
        var brain = new EnemyBrain(Wolf(), new Random(1)) { TurnBased = true };
        brain.Blind(2);
        brain.Wait(1);
        Assert.True(brain.IsBlind);
        brain.Wait(1.1f);
        Assert.False(brain.IsBlind);
    }

    [Fact]
    public void A_held_gauge_doesnt_fill_and_a_stagger_knocks_one_back()
    {
        var clock = new BattleClock();
        clock.Add("wren", 2, start: 0.5f);
        clock.Add("pete", 2, start: 0.5f);
        clock.Tick(0.5f, holds: id => id == "pete");
        Assert.Equal((0.75f, 0.5f), (clock["wren"], clock["pete"]));
        clock.Knock("wren", 0.5f);
        Assert.Equal(0.25f, clock["wren"], 3);
        clock.Knock("wren", 0.5f);
        Assert.Equal(0f, clock["wren"]);
        clock.Fill("pete");
        Assert.True(clock.IsReady("pete"));
        clock.Remove("pete");
        Assert.False(clock.Has("pete"));
        Assert.Equal(["wren"], clock.Ids);
    }

    [Fact]
    public void Fights_are_battles_with_turns_chosen_except_where_something_lurks()
    {
        Assert.True(BattleRules.UsesTurns(FightStyle.Turns));
        Assert.False(BattleRules.UsesTurns(FightStyle.Action));
        Assert.False(BattleRules.UsesTurns(FightStyle.Turns, lurkerHere: true));
    }

    [Fact]
    public void Quick_enemies_get_turns_sooner_than_heavy_ones()
    {
        var book = new EnemyBook();
        book.Load("""
            { "bear": { "name": "Bear", "look": "bear", "heavy": true, "hp": 200, "attack": 14, "defense": 8, "power": 14,
                        "speed": 26, "chaseSpeed": 60, "sight": 90, "attackRange": 30, "attackSpeed": 150 } }
            """, "enemies.json");
        Assert.True(BattleRules.EnemyFillTime(Wolf()) < BattleRules.EnemyFillTime(book["bear"]));
        Assert.InRange(BattleRules.EnemyFillTime(Wolf()), 2.6f, 5.5f);
    }

    [Theory]
    // Going at it gets the first strike, ambusher or not.
    [InlineData(true, false, true, false, Opening.FirstStrike)]
    [InlineData(true, false, true, true, Opening.FirstStrike)]
    // It comes at the leader: from behind is an ambush.
    [InlineData(false, true, false, false, Opening.Ambush)]
    // Seen coming: even, even for a snake.
    [InlineData(false, false, true, false, Opening.Even)]
    [InlineData(false, false, true, true, Opening.Even)]
    // From the side: even for a wolf, an ambush for a snake.
    [InlineData(false, false, false, false, Opening.Even)]
    [InlineData(false, false, false, true, Opening.Ambush)]
    public void How_a_battle_opens(bool wentAtIt, bool fromBehind, bool facingIt, bool ambusher, Opening expected) =>
        Assert.Equal(expected, BattleRules.OpeningFor(wentAtIt, fromBehind, facingIt, ambusher));

    [Fact]
    public void An_even_start_gives_nobody_much_of_a_head_start_and_a_surprise_gives_one_side_all_of_it()
    {
        var random = new Random(3);
        for (var i = 0; i < 50; i++)
        {
            Assert.InRange(BattleRules.StartingGauge(Opening.Even, isParty: true, random), 0.25f, 0.5f);
            Assert.InRange(BattleRules.StartingGauge(Opening.Even, isParty: false, random), 0.3f, 0.55f);
            Assert.Equal(0, BattleRules.StartingGauge(Opening.Ambush, isParty: true, random));
            Assert.InRange(BattleRules.StartingGauge(Opening.Ambush, isParty: false, random), 0.6f, 0.85f);
            Assert.InRange(BattleRules.StartingGauge(Opening.FirstStrike, isParty: true, random), 0.6f, 0.85f);
            Assert.InRange(BattleRules.StartingGauge(Opening.FirstStrike, isParty: false, random), 0, 0.1f);
        }
    }

    [Fact]
    public void Lying_in_wait_is_read_from_the_enemy_file()
    {
        var book = new EnemyBook();
        book.Load("""
            { "snake": { "name": "Snake", "look": "snake", "ambush": true, "hp": 30, "attack": 10, "defense": 3, "power": 8,
                         "speed": 30, "chaseSpeed": 70, "sight": 60, "attackRange": 30, "attackSpeed": 200 } }
            """, "enemies.json");
        Assert.True(book["snake"].Ambush);
        Assert.False(Wolf().Ambush);
    }

    [Fact]
    public void The_party_lines_up_across_the_way_to_the_enemies_with_room_between_them()
    {
        var spots = BattleRules.Formation(leader: new Vector2(0, 40), enemies: Vector2.Zero, count: 3);
        // Pushed back to a fair distance, the leader in the middle and the others either side.
        Assert.Equal(new Vector2(0, BattleRules.MinDistance), spots[0]);
        Assert.Equal(BattleRules.MinDistance, spots[1].Y, 3);
        Assert.Equal(BattleRules.MinDistance, spots[2].Y, 3);
        Assert.Equal(BattleRules.Spacing, MathF.Abs(spots[1].X), 3);
        Assert.Equal(-spots[1].X, spots[2].X, 3);

        var far = BattleRules.Formation(new Vector2(300, 0), Vector2.Zero, 1);
        Assert.Equal(new Vector2(BattleRules.MaxDistance, 0), far[0]);
    }

    [Fact]
    public void A_combo_pair_stands_either_side_of_its_target()
    {
        var target = new Vector2(100, 100);
        var (user, partner) = BattleRules.ComboSpots(target, party: new Vector2(100, 200));
        Assert.Equal(target, (user + partner) / 2);
        Assert.Equal(2 * BattleRules.ComboSpread, Vector2.Distance(user, partner), 3);
        // Across the way the party faces it, so the line runs through it side to side.
        Assert.Equal(user.Y, partner.Y, 3);
    }

    [Fact]
    public void Bunched_up_points_are_pushed_apart()
    {
        var spread = BattleRules.Spread([Vector2.Zero, new Vector2(2, 0), new Vector2(0, 3)], 20);
        for (var i = 0; i < spread.Count; i++)
            for (var j = i + 1; j < spread.Count; j++)
                Assert.True(Vector2.Distance(spread[i], spread[j]) >= 19.5f);
    }

    [Fact]
    public void A_blow_is_decided_by_the_roll_miss_then_dodge_then_hit()
    {
        Assert.Equal(Outcome.Miss, BattleOdds.Roll(0.1f, 0.01));
        Assert.Equal(Outcome.Dodge, BattleOdds.Roll(0.1f, 0.1));
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0.1f, 0.2));
        // Nothing reeling dodges, but a swing can still miss.
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0, 0.06));
        // A tech never misses, and is half as easy to dodge.
        Assert.Equal(Outcome.Dodge, BattleOdds.Roll(0.2f, 0.01, tech: true));
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0.2f, 0.11, tech: true));
    }

    [Fact]
    public void Something_that_guards_blocks_some_of_what_it_doesnt_dodge()
    {
        Assert.Equal(Outcome.Block, BattleOdds.Roll(0.1f, 0.2, block: 0.4f));
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0.1f, 0.6, block: 0.4f));
        // A tech is blocked half as often.
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0, 0.25, tech: true, block: 0.4f));
        Assert.Equal(Outcome.Block, BattleOdds.Roll(0, 0.15, tech: true, block: 0.4f));
        Assert.Equal(Outcome.Hit, BattleOdds.Roll(0.1f, 0.2));
    }

    [Fact]
    public void Over_many_rolls_the_outcomes_come_out_at_their_odds()
    {
        var random = new Random(7);
        var counts = new Dictionary<Outcome, int> { [Outcome.Hit] = 0, [Outcome.Miss] = 0, [Outcome.Dodge] = 0 };
        for (var i = 0; i < 20000; i++) counts[BattleOdds.Roll(0.15f, random.NextDouble())]++;
        Assert.InRange(counts[Outcome.Miss] / 20000.0, 0.04, 0.06);
        Assert.InRange(counts[Outcome.Dodge] / 20000.0, 0.13, 0.17);
    }

    [Fact]
    public void Being_above_the_other_side_makes_you_harder_to_hit()
    {
        Assert.True(BattleOdds.PartyEvasion(5, 1) > BattleOdds.PartyEvasion(1, 1));
        Assert.True(BattleOdds.PartyEvasion(1, 9) >= 0.03f);
        Assert.True(BattleOdds.PartyEvasion(40, 1) <= 0.3f);
        var wolf = Wolf();
        Assert.True(BattleOdds.EnemyEvasion(wolf, 1) > BattleOdds.EnemyEvasion(wolf, 5));
        Assert.InRange(BattleOdds.EnemyEvasion(wolf, 1), 0f, 0.25f);
    }

    [Fact]
    public void Waiting_its_turn_it_stands_but_gets_over_a_stagger()
    {
        var brain = new EnemyBrain(Wolf(), new Random(1));
        Assert.True(brain.Hurt(0.35f, 999));
        Assert.True(brain.IsReeling);
        brain.Wait(EnemyBrain.StaggerTime + 0.05f);
        Assert.False(brain.IsReeling);
        Assert.Equal(EnemyMood.Chase, brain.Mood);

        brain.Battling(EnemyMood.WindUp, 0.5f);
        Assert.Equal(EnemyMood.WindUp, brain.Mood);
        brain.Wait(0.2f);
        Assert.Equal(EnemyMood.WindUp, brain.Mood);
    }
}
