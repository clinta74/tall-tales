using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class BuildingTests
{
    static MapLayout Map(params string[] rows) => MapLayout.Parse($$"""
        { "id": "b", "rows": [{{string.Join(",", rows.Select(r => $"\"{r}\""))}}], "spawns": { "s": [0, 0] } }
        """);

    [Fact]
    public void Finds_a_tidy_building_with_its_roof_rows_and_doors()
    {
        var map = Map(
            "........",
            ".RRRR...",
            ".RRRR...",
            ".WWWW...",
            ".WDWD...",
            "........");

        var building = Assert.Single(Buildings.Find(map));
        Assert.Equal(new GridPoint(1, 1), building.At);
        Assert.Equal((4, 4, 2), (building.Width, building.Height, building.RoofRows));
        Assert.Equal([1, 3], building.Doors);
        Assert.Equal($"cabin_4x4_r2_d1-3_v{Buildings.VariantFor("b", new(1, 1))}", building.ArtName);
        Assert.True(building.Contains(new(4, 4)));
        Assert.False(building.Contains(new(5, 4)));
    }

    [Fact]
    public void Ragged_or_upside_down_blocks_are_left_to_the_tiles()
    {
        Assert.Empty(Buildings.Find(Map(".RRR.", ".WW..", ".WDW.", ".....")));  // not a rectangle
        Assert.Empty(Buildings.Find(Map(".WWW.", ".RRR.", ".....")));           // wall above roof
        Assert.Empty(Buildings.Find(Map(".RRR.", ".WDW.", ".WWW.", ".....")));  // door above the bottom row
    }

    [Fact]
    public void Shipped_maps_have_their_buildings_found()
    {
        var town = MapLayout.Parse(File.ReadAllText(Path.Combine(WorldTests.RepoRoot(), "game", "data", "maps", "tutorial_town.json")));
        Assert.Equal(2, Buildings.Find(town).Count);
    }
}
