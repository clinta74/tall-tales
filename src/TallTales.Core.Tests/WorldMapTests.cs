using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Quests;
using TallTales.Core.World;

namespace TallTales.Core.Tests;

public class WorldMapTests
{
    const string Atlas = """
        {
          "regions": {
            "town": { "name": "Town", "text": "t", "at": [0.5, 0.4], "entry": ["town", "s"], "maps": ["town"] },
            "north": { "name": "North", "text": "t", "at": [0.5, 0.2], "entry": ["north", "s"], "opensWith": "road_cleared", "maps": ["north", "den"] },
            "south": { "name": "South", "text": "t", "at": [0.5, 0.8], "coming": true },
          },
          "roads": [ ["town", "north"], ["town", "south"] ]
        }
        """;

    static WorldAtlas Load()
    {
        var atlas = new WorldAtlas();
        atlas.Load(Atlas, "test");
        return atlas;
    }

    static MapLayout Map(string id, string exits = "[]") => MapLayout.Parse($$"""
        { "id": "{{id}}", "rows": ["...."], "spawns": { "s": [0, 0] }, "exits": {{exits}} }
        """);

    [Fact]
    public void Regions_open_by_flag_and_unbuilt_ones_stay_shut()
    {
        var atlas = Load();
        var flags = new WorldFlags();

        Assert.True(WorldAtlas.IsOpen(atlas["town"], flags));
        Assert.False(WorldAtlas.IsOpen(atlas["north"], flags));
        flags.Set("road_cleared");
        Assert.True(WorldAtlas.IsOpen(atlas["north"], flags));
        Assert.False(WorldAtlas.IsOpen(atlas["south"], flags));
        Assert.Equal(2, atlas.Roads.Count);
    }

    [Fact]
    public void Knows_which_region_a_map_is_in()
    {
        var atlas = Load();
        Assert.Equal("north", atlas.RegionOf("den")!.Id);
        Assert.Null(atlas.RegionOf("nowhere"));
    }

    [Theory]
    [InlineData("""{ "regions": { "x": { "name": "X", "text": "t", "at": [2, 0], "entry": ["m", "s"] } } }""", "\"at\"")]
    [InlineData("""{ "regions": { "x": { "name": "X", "text": "t", "at": [0, 0] } } }""", "entry")]
    [InlineData("""{ "regions": { "x": { "name": "X", "at": [0, 0], "coming": true } } }""", "text")]
    [InlineData("""{ "roads": [] }""", "regions")]
    public void Rejects_broken_atlases(string json, string reason)
    {
        var e = Assert.Throws<FormatException>(() => new WorldAtlas().Load(json, "test"));
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public void An_exit_to_the_world_map_needs_no_spawn()
    {
        var map = Map("town", """[ { "at": [3, 0], "to": "world" } ]""");
        Assert.True(map.Exits[0].ToWorld);
        Assert.Throws<MapFormatException>(() => Map("town", """[ { "at": [3, 0], "to": "elsewhere" } ]"""));
    }

    [Fact]
    public void World_check_follows_entries_maps_and_roads()
    {
        var atlas = new WorldAtlas();
        atlas.Load("""
            { "regions": { "a": { "name": "A", "text": "t", "at": [0, 0], "entry": ["town", "nope"], "maps": ["ghost"] },
                           "b": { "name": "B", "text": "t", "at": [0, 0], "entry": ["missing", "s"] } },
              "roads": [ ["a", "z"] ] }
            """, "test");
        var town = Map("town", """[ { "at": [3, 0], "to": "world" } ]""");

        var problems = WorldCheck.Problems(new GameContent { Maps = [town], World = atlas });

        Assert.Contains(problems, p => p.Contains("'town' spawn 'nope'"));
        Assert.Contains(problems, p => p.Contains("map 'missing'"));
        Assert.Contains(problems, p => p.Contains("map 'ghost'"));
        Assert.Contains(problems, p => p.Contains("'z', which isn't a region"));
        Assert.DoesNotContain(problems, p => p.Contains("'world'"));
    }

    [Fact]
    public void Tunnels_have_rails_stone_and_cliffs()
    {
        var map = MapLayout.Parse("""{ "id": "t", "rows": ["^+:O"], "spawns": { "s": [1, 0] } }""");
        Assert.False(map.IsWalkable(new GridPoint(0, 0)));
        Assert.True(map.IsWalkable(new GridPoint(1, 0)));
        Assert.True(map.IsWalkable(new GridPoint(2, 0)));
        Assert.Equal(TileKind.Stone, map.CellAt(new GridPoint(3, 0)).Ground);
        Assert.False(map.IsWalkable(new GridPoint(3, 0)));
    }

    [Fact]
    public void Legends_have_a_feat_style()
    {
        var legends = new LegendBook();
        legends.Load("""
            { "a": { "name": "A", "feat": "F", "featText": "t", "quest": "q", "attack": 1, "power": 1, "look": "x" },
              "b": { "name": "B", "feat": "F", "featText": "t", "quest": "q", "attack": 1, "power": 1, "look": "x", "style": "quake" } }
            """, "test");
        Assert.Equal(("timber", "quake"), (legends["a"].Style, legends["b"].Style));
        Assert.Throws<FormatException>(() => new LegendBook().Load(
            """{ "c": { "name": "C", "feat": "F", "featText": "t", "quest": "q", "attack": 1, "power": 1, "look": "x", "style": "fireworks" } }""", "test"));
    }
}
