using System.Numerics;
using TallTales.Core.Combat;
using TallTales.Core.Options;
using TallTales.Core.Party;

namespace TallTales.Core.Tests;

/// <summary>Poise, guarding, packs, counters, difficulty and XP fall-off: what keeps a fight from being a matter of mashing.</summary>
public class ChallengeTests
{
    static EnemyBook Book()
    {
        var book = new EnemyBook();
        book.Load("""
            {
              "wolf": { "name": "Wolf", "look": "wolf", "pack": true, "hp": 60, "attack": 10, "defense": 4, "power": 8,
                        "speed": 40, "chaseSpeed": 90, "sight": 150, "attackRange": 30, "attackSpeed": 200, "windUp": 0.5 },
              "wrangler": { "name": "Wrangler", "look": "wrangler", "guards": true, "hp": 60, "attack": 11, "defense": 6, "power": 10,
                            "speed": 40, "chaseSpeed": 80, "sight": 150, "attackRange": 30, "attackSpeed": 200 },
              "bobcat": { "name": "Bobcat", "look": "bobcat", "counters": true, "hp": 40, "attack": 22, "defense": 4, "power": 9,
                          "speed": 40, "chaseSpeed": 90, "sight": 150, "attackRange": 30, "attackSpeed": 200, "windUp": 0.6 },
              "hodag": { "name": "Hodag", "look": "hodag", "boss": true, "poise": 50, "level": 4, "hp": 300, "attack": 14, "defense": 10, "power": 14,
                         "speed": 30, "chaseSpeed": 60, "sight": 150, "attackRange": 60, "attackSpeed": 200 }
            }
            """, "enemies.json");
        return book;
    }

    static readonly Vector2 Home = Vector2.Zero;

    static EnemyIntent Run(EnemyBrain brain, Vector2 target, float seconds)
    {
        EnemyIntent last = default;
        for (var t = 0f; t < seconds - 0.001f; t += 0.02f) last = brain.Think(new Senses(Home, Home, target), 0.02f);
        return last;
    }

    [Fact]
    public void Poise_and_level_default_from_its_stats_unless_set()
    {
        var book = Book();
        Assert.Equal(18, book["wolf"].Poise);   // a third of 60 HP
        Assert.Equal(1, book["wolf"].Level);    // attack 10
        Assert.Equal(7, book["bobcat"].Level);  // attack 22
        Assert.Equal((50, 4), (book["hodag"].Poise, book["hodag"].Level));
        Assert.True(book["wolf"].Pack && book["wrangler"].Guards && book["bobcat"].Counters);
        Assert.False(book["wolf"].Guards || book["wolf"].Counters);
    }

    [Fact]
    public void Light_hits_dont_stop_a_wind_up_until_its_poise_breaks()
    {
        var brain = new EnemyBrain(Book()["wolf"], new Random(1));
        var target = new Vector2(20, 0); // in reach
        Run(brain, target, 0.6f);        // noticed, and winding up
        Assert.Equal(EnemyMood.WindUp, brain.Mood);

        Assert.False(brain.Hurt(0.35f, 6));
        Assert.False(brain.Hurt(0.35f, 6));
        Assert.Equal(EnemyMood.WindUp, brain.Mood);
        // The heavy third swing (10 × 1.5) breaks 18 poise.
        Assert.True(brain.Hurt(0.35f, 15));
        Assert.Equal(EnemyMood.Hurt, brain.Mood);
    }

    [Fact]
    public void After_a_stagger_it_cant_be_staggered_again_for_a_while_so_it_gets_its_turn()
    {
        var brain = new EnemyBrain(Book()["wolf"], new Random(1));
        var target = new Vector2(20, 0);
        Run(brain, target, 0.1f);
        Assert.True(brain.Hurt(0.35f, 999));
        Run(brain, target, EnemyBrain.StaggerTime + 0.05f);
        // Hit as hard as you like: it winds up and attacks anyway.
        for (var i = 0; i < 20 && brain.Mood != EnemyMood.Attack; i++)
        {
            Assert.False(brain.Hurt(0.35f, 999));
            Run(brain, target, 0.1f);
        }
        Assert.Equal(EnemyMood.Attack, brain.Mood);
    }

    [Fact]
    public void A_boss_stays_steady_longer_and_a_forced_stun_gets_through_regardless()
    {
        var brain = new EnemyBrain(Book()["hodag"], new Random(1));
        Assert.True(brain.Hurt(0.35f, 999));
        Assert.Equal(EnemyBrain.BossStaggerGuard, brain.Steady);
        Run(brain, new Vector2(40, 0), 1);
        Assert.False(brain.Hurt(0.35f, 999));
        Assert.True(brain.Hurt(1.5f, 0, forced: true));
        Assert.Equal(EnemyMood.Hurt, brain.Mood);
    }

    [Fact]
    public void Poise_comes_back_if_you_stop_hitting()
    {
        var brain = new EnemyBrain(Book()["wolf"], new Random(1));
        var target = new Vector2(300, 0); // out of sight: it just stands about
        brain.Hurt(0.35f, 12);
        Assert.Equal(6, brain.Poise);
        Run(brain, target, EnemyBrain.PoiseRecovers + 0.1f);
        Assert.Equal(18, brain.Poise);
    }

    [Fact]
    public void Difficulty_scales_poise()
    {
        var brain = new EnemyBrain(Book()["wolf"], new Random(1)) { PoiseScale = DifficultyRules.For(Difficulty.Hard).Poise };
        Assert.False(brain.Hurt(0.35f, 18));
        Assert.True(DifficultyRules.For(Difficulty.Story).EnemyDamage < DifficultyRules.For(Difficulty.Normal).EnemyDamage);
        Assert.True(DifficultyRules.For(Difficulty.Normal).EnemyDamage < DifficultyRules.For(Difficulty.Hard).EnemyDamage);
    }

    [Fact]
    public void A_guard_blocks_from_in_front_but_not_from_behind_or_while_it_swings()
    {
        var brain = new EnemyBrain(Book()["wrangler"], new Random(1));
        var facingRight = new Vector2(1, 0);
        Assert.True(brain.Blocks(facingRight, new Vector2(10, 2)));
        Assert.False(brain.Blocks(facingRight, new Vector2(-10, 0)));
        Assert.False(brain.Blocks(facingRight, new Vector2(0, 10)));

        Run(brain, new Vector2(20, 0), 1.0f);
        Assert.Equal(EnemyMood.Attack, brain.Mood);
        Assert.False(brain.Blocks(facingRight, new Vector2(10, 0)));

        Assert.False(new EnemyBrain(Book()["wolf"], new Random(1)).Blocks(facingRight, new Vector2(10, 0)));
    }

    [Fact]
    public void A_pack_hunter_circles_round_before_it_goes_in()
    {
        var brain = new EnemyBrain(Book()["wolf"], new Random(1));
        var target = new Vector2(80, 0); // seen, not yet in reach
        var intent = Run(brain, target, 0.6f);
        Assert.Equal(EnemyMood.Chase, intent.Mood);
        // Going round more than going in.
        var v = Vector2.Normalize(intent.Velocity);
        Assert.True(MathF.Abs(v.Y) > MathF.Abs(v.X), $"{v}");

        // A lone hunter just comes straight in.
        var bobcat = new EnemyBrain(Book()["bobcat"], new Random(1));
        var straight = Vector2.Normalize(Run(bobcat, target, 0.6f).Velocity);
        Assert.True(straight.X > 0.99f);
    }

    [Fact]
    public void A_counter_comes_straight_back_after_a_stagger_with_a_short_wind_up()
    {
        var def = Book()["bobcat"];
        var brain = new EnemyBrain(def, new Random(1));
        var target = new Vector2(20, 0);
        Run(brain, target, 0.1f);
        Assert.True(brain.Hurt(0.35f, 999));
        Run(brain, target, EnemyBrain.StaggerTime + 0.03f);
        Assert.Equal(EnemyMood.WindUp, brain.Mood);
        Assert.True(brain.Countering);
        // Quicker than its usual wind-up.
        Run(brain, target, def.WindUp * EnemyBrain.CounterWindUp + 0.03f);
        Assert.Equal(EnemyMood.Attack, brain.Mood);

        // Something that doesn't counter just comes back to chasing.
        var wolf = new EnemyBrain(Book()["wolf"], new Random(1));
        Run(wolf, target, 0.1f);
        wolf.Hurt(0.35f, 999);
        Run(wolf, target, EnemyBrain.StaggerTime + 0.03f);
        Assert.False(wolf.Countering);
    }

    [Fact]
    public void Enemies_well_below_you_are_worth_less_xp()
    {
        Assert.Equal(20, Leveling.XpFrom(20, level: 3, enemyLevel: 1));  // within the grace
        Assert.Equal(16, Leveling.XpFrom(20, level: 4, enemyLevel: 1));  // one past it: a fifth off
        Assert.Equal(2, Leveling.XpFrom(20, level: 20, enemyLevel: 1));  // never under a tenth
        Assert.Equal(1, Leveling.XpFrom(3, level: 20, enemyLevel: 1));   // nor nothing
        Assert.Equal(0, Leveling.XpFrom(0, level: 1, enemyLevel: 1));
        Assert.Equal(26, Leveling.XpToNext(1));
        Assert.True(Leveling.XpToNext(10) - Leveling.XpToNext(9) > Leveling.XpToNext(2) - Leveling.XpToNext(1));
    }
}
