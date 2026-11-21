using System.Text.Json;
using TallTales.Core.Maps;
using TallTales.Core.Quests;

namespace TallTales.Core.Tests;

public class DecorTests
{
    static DecorBook Book(string rules)
    {
        var book = new DecorBook();
        book.Load($$"""{ "defaults": [ {{rules}} ] }""", "decor.json");
        return book;
    }

    const string Meadow = """
        { "id": "meadow", "rows": [ "........", "........", "....~~..", "........", "T......." ], "spawns": { "in": [0, 0] },
          "entities": [ { "kind": "sign", "id": "s", "at": [1, 1], "dialogue": "x" } ],
          "exits": [ { "at": [7, 0], "to": "elsewhere", "spawn": "in" } ] }
        """;

    [Fact]
    public void Sprinkles_land_in_the_same_spots_every_time_and_never_on_people_exits_or_things_that_stand()
    {
        var map = MapLayout.Parse(Meadow);
        var book = Book("""{ "on": ["Grass"], "density": 1, "looks": ["tuft"] }""");
        var first = book.Place(map, new WorldFlags());
        Assert.Equal(first, book.Place(map, new WorldFlags()));
        bool At(int x, int y) => first.Any(s => (int)s.X == x && (int)s.Y == y);
        Assert.False(At(0, 0));   // the spawn
        Assert.False(At(1, 1));   // the sign
        Assert.False(At(7, 0));   // the exit
        Assert.False(At(0, 4));   // the tree
        Assert.False(At(4, 2));   // water isn't grass
        Assert.True(At(3, 3));
        // Each lands somewhere of its own inside its cell.
        Assert.All(first, s => Assert.InRange(s.X - MathF.Floor(s.X), 0.1f, 0.9f));
    }

    [Fact]
    public void Near_keeps_a_sprinkle_beside_water_or_trees_and_the_first_rule_that_lands_wins()
    {
        var map = MapLayout.Parse(Meadow);
        var book = Book("""
            { "on": ["Grass"], "near": ["Water"], "density": 1, "looks": ["reeds"] },
            { "on": ["Grass"], "near": ["Tree"], "density": 1, "looks": ["fern"] },
            { "on": ["Grass"], "density": 1, "looks": ["tuft"] }
            """);
        var spots = book.Place(map, new WorldFlags());
        string Look(int x, int y) => spots.Single(s => (int)s.X == x && (int)s.Y == y).Look;
        Assert.Equal("reeds", Look(4, 1));
        Assert.Equal("reeds", Look(6, 2));
        Assert.Equal("fern", Look(1, 4));
        Assert.Equal("fern", Look(0, 3));
        Assert.Equal("tuft", Look(2, 0));
    }

    [Fact]
    public void A_maps_own_decorations_and_sprinkles_follow_the_story_and_a_plain_map_skips_the_defaults()
    {
        var map = MapLayout.Parse(Meadow.Replace("\"spawns\"", """
            "decor": [ { "look": "log", "at": [3.5, 1.25] }, { "look": "popcorn", "at": [5, 3], "until": "herd_in" } ],
            "scatter": [ { "on": ["Grass"], "density": 1, "looks": ["popcorn"], "until": "herd_in" } ],
            "spawns"
            """));
        var book = Book("""{ "on": ["Grass"], "density": 1, "looks": ["tuft"] }""");
        var hot = book.Place(map, new WorldFlags());
        Assert.Contains(new DecorSpot("log", 3.5f, 1.25f), hot);
        Assert.Contains(hot, s => s.Look == "popcorn" && s.X > 2 && s.X < 3);
        Assert.DoesNotContain(hot, s => s.Look == "tuft");
        var flags = new WorldFlags();
        flags.Set("herd_in");
        var cool = book.Place(map, flags);
        Assert.DoesNotContain(cool, s => s.Look == "popcorn");
        Assert.Contains(cool, s => s.Look == "tuft");

        var plain = MapLayout.Parse(Meadow.Replace("\"spawns\"", "\"plain\": true, \"spawns\""));
        Assert.Empty(book.Place(plain, new WorldFlags()));
        Assert.Throws<MapFormatException>(() => Book("""{ "on": ["Lava"], "density": 0.5, "looks": ["tuft"] }"""));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Meadow.Replace("\"spawns\"", """ "scatter": [ { "on": ["Grass"], "density": 2, "looks": ["x"] } ], "spawns" """)));
    }

    [Fact]
    public void Every_decoration_the_game_names_is_on_the_decorations_sheet()
    {
        var root = WorldTests.RepoRoot();
        var sheet = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(
            File.ReadAllText(Path.Combine(root, "game", "assets", "sprites", "decor", "decor.json")))!;
        var book = new DecorBook();
        book.Load(File.ReadAllText(Path.Combine(root, "game", "data", "decor.json")), "decor.json");
        var named = book.Defaults.SelectMany(r => r.Looks).ToList();
        foreach (var file in Directory.GetFiles(Path.Combine(root, "game", "data", "maps"), "*.json"))
        {
            var map = MapLayout.Parse(File.ReadAllText(file));
            named.AddRange(map.Decor.Select(d => d.Look));
            named.AddRange(map.Scatter.SelectMany(r => r.Looks));
        }
        Assert.Empty(named.Distinct().Where(n => !sheet.ContainsKey(n)));
    }
}
