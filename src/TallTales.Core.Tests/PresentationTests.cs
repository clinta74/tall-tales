using TallTales.Core.Maps;

namespace TallTales.Core.Tests;

public class PresentationTests
{
    [Fact]
    public void Buildings_are_cabins_unless_the_map_says()
    {
        const string Rows = "\"RRRR\", \"WWDW\", \"....\"";
        var cabin = MapLayout.Parse($$"""{ "id": "a", "rows": [ {{Rows}} ], "spawns": { "in": [0, 2] } }""");
        Assert.Equal("cabin_4x2_r1_d2", Buildings.Find(cabin).Single().ArtName);
        var sod = MapLayout.Parse($$"""{ "id": "b", "buildings": "sod", "rows": [ {{Rows}} ], "spawns": { "in": [0, 2] } }""");
        Assert.Equal("sod_4x2_r1_d2", Buildings.Find(sod).Single().ArtName);
    }

    [Fact]
    public void A_building_style_has_to_be_one_there_is()
    {
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""{ "id": "c", "buildings": "igloo", "rows": [ "RR", "WD" ], "spawns": { "in": [0, 0] } }"""));
    }
}
