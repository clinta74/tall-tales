using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class PresentationTests
{
    [Fact]
    public void Buildings_are_cabins_unless_the_map_says()
    {
        const string Rows = "\"RRRR\", \"WWDW\", \"....\"";
        var cabin = MapLayout.Parse($$"""{ "id": "a", "rows": [ {{Rows}} ], "spawns": { "in": [0, 2] } }""");
        Assert.Equal($"cabin_4x2_r1_d2_v{Buildings.VariantFor("a", new(0, 0))}", Buildings.Find(cabin).Single().ArtName);
        var sod = MapLayout.Parse($$"""{ "id": "b", "buildings": "sod", "rows": [ {{Rows}} ], "spawns": { "in": [0, 2] } }""");
        Assert.Equal($"sod_4x2_r1_d2_v{Buildings.VariantFor("b", new(0, 0))}", Buildings.Find(sod).Single().ArtName);
    }

    [Fact]
    public void A_building_style_has_to_be_one_there_is()
    {
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""{ "id": "c", "buildings": "igloo", "rows": [ "RR", "WD" ], "spawns": { "in": [0, 0] } }"""));
    }

    [Fact]
    public void A_door_with_a_way_in_is_drawn_ajar()
    {
        var map = MapLayout.Parse("""
            { "id": "d", "rows": [ "RRRRRR", "WDWWDW", "......" ], "spawns": { "in": [0, 2] },
              "exits": [ { "at": [1, 2], "to": "inside", "spawn": "door" } ] }
            """);
        var house = Buildings.Find(map).Single();
        Assert.Equal([1], house.OpenDoors);
        Assert.Equal($"cabin_6x2_r1_d1o-4_v{Buildings.VariantFor("d", new(0, 0))}", house.ArtName);
        Assert.True(Buildings.LeadsInside(map, new GridPoint(1, 1)));
        Assert.False(Buildings.LeadsInside(map, new GridPoint(4, 1)));
    }

    [Fact]
    public void A_shop_hangs_its_sign_by_the_door()
    {
        var map = MapLayout.Parse("""
            { "id": "d", "rows": [ "RRRRRR", "WDWWWW", "......" ], "spawns": { "in": [0, 2] },
              "exits": [ { "at": [1, 2], "to": "store", "spawn": "door", "sign": "shop" } ] }
            """);
        Assert.Equal($"cabin_6x2_r1_d1o_v{Buildings.VariantFor("d", new(0, 0))}_shop", Buildings.Find(map).Single().ArtName);
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""
            { "id": "e", "rows": [ "RR", "WD", ".." ], "spawns": { "in": [0, 2] },
              "exits": [ { "at": [1, 2], "to": "store", "spawn": "door", "sign": "saloon" } ] }
            """));
    }

    [Fact]
    public void Houses_along_a_street_are_built_different_ways()
    {
        // Evenly spaced, as streets are: they still shouldn't all come out the same.
        var variants = Enumerable.Range(0, 6).Select(i => Buildings.VariantFor("harbour", new(3 + 16 * i, 3))).ToList();
        Assert.True(variants.Distinct().Count() >= 3);
        Assert.All(variants, v => Assert.InRange(v, 0, Buildings.Variants - 1));
        // The art tool works these out the same way (buildings.variant_for); these are its answers.
        Assert.Equal([3, 0, 0, 3, 2, 1], variants);
    }
}
