using TallTales.Core.Combat;
using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class ActOneTravelTests
{
    static MapLayout Map(string enemies) => MapLayout.Parse($$"""
        { "id": "road", "rows": [ "......", "......" ], "spawns": { "in": [0, 0] }, "enemies": [ {{enemies}} ] }
        """);

    [Fact]
    public void A_pool_turns_up_each_kind_about_as_often_as_its_weight()
    {
        var spot = Map("""{ "pool": { "wolf": 6, "rattlesnake": 3, "splinter_cat": 1 }, "at": [2, 1] }""").Enemies.Single();
        Assert.Equal(["wolf", "rattlesnake", "splinter_cat"], spot.Kinds);
        var random = new Random(3);
        var counts = Enumerable.Range(0, 10000).Select(_ => spot.Roll(random)!).GroupBy(k => k).ToDictionary(g => g.Key, g => g.Count());
        Assert.InRange(counts["wolf"], 5600, 6400);
        Assert.InRange(counts["rattlesnake"], 2600, 3400);
        Assert.InRange(counts["splinter_cat"], 800, 1200);
    }

    [Fact]
    public void A_chance_leaves_a_spot_empty_some_visits()
    {
        var spot = Map("""{ "kind": "wolf", "at": [2, 1], "chance": 0.25 }""").Enemies.Single();
        var random = new Random(5);
        var turned = Enumerable.Range(0, 4000).Count(_ => spot.Roll(random) is not null);
        Assert.InRange(turned, 850, 1150);
        Assert.Equal("wolf", Map("""{ "kind": "wolf", "at": [2, 1] }""").Enemies.Single().Roll(random));
    }

    [Fact]
    public void A_pool_is_one_or_the_other_and_never_one_off()
    {
        Assert.Throws<MapFormatException>(() => Map("""{ "kind": "wolf", "pool": { "bear": 1 }, "at": [1, 1] }"""));
        Assert.Throws<MapFormatException>(() => Map("""{ "pool": { "bear": 0 }, "at": [1, 1] }"""));
        Assert.Throws<MapFormatException>(() => Map("""{ "pool": { "bear": 1 }, "at": [1, 1], "flag": "beaten:bear" }"""));
        Assert.Throws<MapFormatException>(() => Map("""{ "kind": "wolf", "at": [1, 1], "chance": 0 }"""));
    }

    [Fact]
    public void Every_kind_in_a_pool_has_to_exist()
    {
        var problems = WorldCheck.Problems(new GameContent { Maps = [Map("""{ "pool": { "wolf": 1, "unicorn": 1 }, "at": [1, 1] }""")] });
        Assert.Contains(problems, p => p.Contains("unicorn"));
        Assert.Contains(problems, p => p.Contains("wolf"));
    }

    [Fact]
    public void Heavy_enemies_hardly_budge()
    {
        var book = new EnemyBook();
        book.Load("""
            { "black_bear": { "name": "Black Bear", "look": "black_bear", "hp": 140, "attack": 15, "defense": 8, "power": 14,
                              "speed": 30, "chaseSpeed": 70, "sight": 90, "attackRange": 30, "attackSpeed": 160, "heavy": true },
              "wolf": { "name": "Wolf", "look": "wolf", "hp": 50, "attack": 11, "defense": 5, "power": 9,
                        "speed": 40, "chaseSpeed": 96, "sight": 110, "attackRange": 36, "attackSpeed": 240 } }
            """, "enemies.json");
        Assert.True(book["black_bear"].Heavy);
        Assert.True(book["black_bear"].KnockbackTaken < 0.5f);
        Assert.Equal(1, book["wolf"].KnockbackTaken);
    }
}
