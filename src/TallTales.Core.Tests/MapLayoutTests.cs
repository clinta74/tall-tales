using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class MapLayoutTests
{
    const string Valid = """
        {
          // comments are allowed in map files
          "id": "test",
          "name": "Test Field",
          "rows": [
            "TTTTT",
            "T.,.T",
            "T.~.T",
            "T...T",
            "TTTTT",
          ],
          "spawns": { "start": [1, 1], "back": [3, 3] },
          "entities": [ { "kind": "npc", "id": "hollis", "at": [3, 1], "dialogue": "hi", "repeat": "hi_again", "look": "elder" } ],
          "exits": [ { "at": [2, 3], "to": "elsewhere", "spawn": "start" } ]
        }
        """;

    [Fact]
    public void Reads_size_tiles_spawns_entities_and_exits()
    {
        var map = MapLayout.Parse(Valid);

        Assert.Equal("test", map.Id);
        Assert.Equal("Test Field", map.Name);
        Assert.Equal((5, 5), (map.Width, map.Height));
        Assert.Equal(new TileLegend.Cell(TileKind.Grass, TileKind.Tree), map.CellAt(new(0, 0)));
        Assert.Equal(TileKind.Path, map.CellAt(new(2, 1)).Ground);
        Assert.Equal(new GridPoint(3, 3), map.Spawns["back"]);

        var npc = Assert.Single(map.Entities);
        Assert.Equal(new MapEntity(EntityKind.Npc, "hollis", new(3, 1), "hi", "hi_again", "elder"), npc);

        var exit = Assert.Single(map.Exits);
        Assert.Equal(("elsewhere", "start", 1, 1), (exit.ToMap, exit.ToSpawn, exit.Width, exit.Height));
    }

    [Fact]
    public void Neighbour_mask_sets_a_bit_per_side_and_treats_the_edge_as_matching()
    {
        var map = MapLayout.Parse(Valid);
        bool Grassy(TileLegend.Cell c) => c.Ground == TileKind.Grass;

        // The path at (2, 1): trees' ground is grass above, grass either side, water below.
        Assert.Equal(1 | 2 | 8, map.NeighbourMask(new(2, 1), Grassy));
        // A corner tree: the two sides off the map count, and its neighbours are grass.
        Assert.Equal(15, map.NeighbourMask(new(0, 0), Grassy));
        Assert.Equal(0, map.NeighbourMask(new(2, 2), c => c.Ground == TileKind.Stone));
    }

    [Fact]
    public void Ambient_light_is_optional_and_must_be_a_colour()
    {
        Assert.Null(MapLayout.Parse(Valid).Ambient);
        Assert.Equal("#203040", MapLayout.Parse(Valid.Replace("\"name\"", "\"ambient\": \"#203040\", \"name\"")).Ambient);
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Valid.Replace("\"name\"", "\"ambient\": \"dark\", \"name\"")));
    }

    [Fact]
    public void Trees_water_and_bounds_block_walking()
    {
        var map = MapLayout.Parse(Valid);

        Assert.False(map.IsWalkable(new(0, 0)));
        Assert.False(map.IsWalkable(new(2, 2)));
        Assert.False(map.IsWalkable(new(-1, 2)));
        Assert.False(map.IsWalkable(new(5, 2)));
        Assert.True(map.IsWalkable(new(2, 1)));
    }

    [Fact]
    public void Name_defaults_to_id()
    {
        var map = MapLayout.Parse("""{ "id": "bare", "rows": ["..."], "spawns": { "start": [0, 0] } }""");
        Assert.Equal("bare", map.Name);
    }

    [Fact]
    public void Exit_contains_its_whole_strip()
    {
        var exit = new MapExit(new(10, 4), 1, 3, "woods", "from_town");

        Assert.True(exit.Contains(new(10, 4)));
        Assert.True(exit.Contains(new(10, 6)));
        Assert.False(exit.Contains(new(10, 7)));
        Assert.False(exit.Contains(new(11, 5)));
    }

    [Theory]
    [InlineData("""{ "id": "m", "rows": ["...", ".."], "spawns": { "s": [0, 0] } }""", "row 1 is 2 wide")]
    [InlineData("""{ "id": "m", "rows": [".?."], "spawns": { "s": [0, 0] } }""", "unknown tile '?'")]
    [InlineData("""{ "id": "m", "rows": ["..."] }""", "no spawn points")]
    [InlineData("""{ "id": "m", "rows": ["T.."], "spawns": { "s": [0, 0] } }""", "spawn 's' at (0, 0) isn't on walkable ground")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [7, 0] } }""", "spawn 's' at (7, 0)")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0] } }""", "needs a position of [x, y]")]
    [InlineData("""{ "id": "m", "rows": ["..T"], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "sign", "id": "x", "at": [2, 0], "dialogue": "d" } ] }""", "entity 'x' at (2, 0)")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "dragon", "id": "x", "at": [1, 0], "dialogue": "d" } ] }""", "unknown kind 'dragon'")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "npc", "id": "x", "at": [1, 0] } ] }""", "Missing dialogue")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "npc", "id": "x", "at": [1, 0], "dialogue": "d" }, { "kind": "npc", "id": "x", "at": [2, 0], "dialogue": "d" } ] }""", "two entities called 'x'")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "exits": [ { "at": [2, 0], "size": [2, 1], "to": "n", "spawn": "s" } ] }""", "isn't inside the map")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "exits": [ { "at": [0, 0], "to": "n", "spawn": "s" } ] }""", "spawn point inside its exit")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "chest", "id": "x", "at": [1, 0], "dialogue": "d", "joins": "pete" } ] }""", "only NPCs can")]
    [InlineData("""{ "id": "m", "rows": ["..T"], "spawns": { "s": [0, 0] }, "enemies": [ { "kind": "j", "at": [2, 0] } ] }""", "enemy 'j' at (2, 0)")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "enemies": [ { "at": [1, 0] } ] }""", "Missing enemies[].kind")]
    [InlineData("""{ "id": "m", "rows": ["..."], "spawns": { "s": [0, 0] }, "entities": [ { "kind": "npc", "id": "x", "at": [1, 0], "dialogue": "d", "afterJoin": "e" } ] }""", "doesn't join")]
    [InlineData("""{ "rows": ["..."], "spawns": { "s": [0, 0] } }""", "Missing id")]
    [InlineData("""{ "id": "m", "rows": [] }""", "has no rows")]
    [InlineData("not json", "isn't valid JSON")]
    public void Rejects_broken_maps_with_a_reason(string json, string reason)
    {
        var e = Assert.Throws<MapFormatException>(() => MapLayout.Parse(json));
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public void Every_legend_symbol_is_a_real_tile()
    {
        foreach (var symbol in TileLegend.Symbols)
        {
            Assert.True(TileLegend.TryGet(symbol, out var cell));
            Assert.False(TileKinds.IsObject(cell.Ground), $"'{symbol}' has an object tile as its ground.");
            if (cell.Object is { } obj) Assert.True(TileKinds.IsObject(obj), $"'{symbol}' puts a ground tile on the object layer.");
        }
    }
}
