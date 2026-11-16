using System.Numerics;
using TallTales.Core.Combat;

namespace TallTales.Core.Tests;

public class ThrowTests
{
    static EnemyDef Netter()
    {
        var book = new EnemyBook();
        book.Load("""
            { "netter": { "name": "Netter", "look": "wrangler", "hp": 60, "attack": 11, "defense": 5, "power": 8,
                          "speed": 40, "chaseSpeed": 70, "sight": 160, "attackRange": 30, "attackSpeed": 200,
                          "windUp": 0.4, "attackTime": 0.3, "recover": 0.6,
                          "throws": { "kind": "net", "range": 120, "speed": 160, "power": 4, "holds": 1.5, "cooldown": 3 } } }
            """, "enemies.json");
        return book["netter"];
    }

    /// <summary>Runs the brain with a target standing still at a distance, collecting what it does.</summary>
    static List<EnemyIntent> Watch(EnemyDef def, float distance, float seconds)
    {
        var brain = new EnemyBrain(def, new Random(1));
        var intents = new List<EnemyIntent>();
        for (var t = 0f; t < seconds; t += 0.05f)
            intents.Add(brain.Think(new Senses(Vector2.Zero, Vector2.Zero, new Vector2(distance, 0)), 0.05f));
        return intents;
    }

    [Fact]
    public void Throwing_is_read_from_the_enemy_data()
    {
        var net = Netter().Throw!;
        Assert.Equal(("net", 120f, 1.5f, 3f), (net.Kind, net.Range, net.Holds, net.Cooldown));
        Assert.Throws<FormatException>(() => new EnemyBook().Load("""
            { "x": { "name": "X", "look": "x", "hp": 1, "attack": 1, "defense": 1, "power": 1, "speed": 1, "chaseSpeed": 1,
                     "sight": 1, "attackRange": 1, "attackSpeed": 1, "throws": { "kind": "anvil", "range": 9, "speed": 9, "power": 1 } } }
            """, "enemies.json"));
    }

    [Fact]
    public void Within_range_but_out_of_reach_it_winds_up_and_throws_at_you()
    {
        var intents = Watch(Netter(), 100, 2);
        var thrown = intents.Where(i => i.Throw is not null).ToList();
        Assert.Single(thrown);
        Assert.True(thrown[0].Throw!.Value.X > 0.99f);
        // It wound up first, standing still, as a warning.
        var first = intents.FindIndex(i => i.Throw is not null);
        Assert.Contains(intents.Take(first), i => i.Mood == EnemyMood.WindUp);
        Assert.All(intents.Take(first).Where(i => i.Mood == EnemyMood.WindUp), i => Assert.Equal(Vector2.Zero, i.Velocity));
    }

    [Fact]
    public void It_waits_out_its_cooldown_before_throwing_again()
    {
        var thrown = Watch(Netter(), 100, 8).Select((i, n) => (i, n)).Where(x => x.i.Throw is not null).Select(x => x.n * 0.05f).ToList();
        Assert.True(thrown.Count >= 2);
        Assert.All(thrown.Zip(thrown.Skip(1)), p => Assert.True(p.Second - p.First >= 3 - 0.01f));
    }

    [Fact]
    public void Up_close_it_fights_hand_to_hand()
    {
        var intents = Watch(Netter(), 20, 2);
        Assert.DoesNotContain(intents, i => i.Throw is not null);
        Assert.Contains(intents, i => i.Hitting);
    }

    [Fact]
    public void Out_of_range_it_comes_closer()
    {
        var intents = Watch(Netter(), 150, 0.8f);
        Assert.Contains(intents, i => i.Mood == EnemyMood.Chase && i.Velocity.X > 0);
    }
}
