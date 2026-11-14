using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Story;

namespace TallTales.Core.Tests;

public class ActThreeTests
{
    const string Stream = """
        {
          "id": "orchard", "rows": [ "..~~..", "..~~..", "..>>..", "xxaxx." ],
          "spawns": { "in": [0, 0] },
          "changes": [ { "flag": "grown:bridge", "at": [2, 0], "rows": [ "==", "==" ] },
                       { "flag": "blight_lifted", "at": [0, 3], "rows": [ ".. .." ] } ],
          "entities": [ { "kind": "thing", "id": "tree", "at": [5, 3], "look": "apple_tree", "dialogue": "eat", "heals": 4 } ]
        }
        """;

    [Fact]
    public void A_map_changes_where_the_story_says_and_nowhere_else()
    {
        var map = MapLayout.Parse(Stream);
        var flags = new WorldFlags();

        Assert.Same(map, map.Patched(flags));
        Assert.False(map.IsWalkable(new(2, 0)));

        flags.Set("grown:bridge");
        var bridged = map.Patched(flags);
        Assert.Equal(TileKind.Bridge, bridged.CellAt(new(3, 1)).Ground);
        Assert.True(bridged.IsWalkable(new(2, 0)));
        Assert.Equal(TileKind.Blight, bridged.CellAt(new(0, 3)).Ground);
        Assert.False(map.IsWalkable(new(2, 0)));

        flags.Set("blight_lifted");
        var lifted = map.Patched(flags);
        Assert.Equal(TileKind.Grass, lifted.CellAt(new(0, 3)).Ground);
        Assert.Equal(TileKind.AppleTree, lifted.CellAt(new(2, 3)).Object);
        Assert.Equal(4, lifted.Entities[0].Heals);
    }

    [Fact]
    public void Changes_must_fit_the_map_and_use_real_tiles()
    {
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Stream.Replace("\"at\": [2, 0]", "\"at\": [5, 0]")));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Stream.Replace("[ \"==\", \"==\" ]", "[ \"=?\" ]")));
    }

    [Fact]
    public void Current_tiles_push_one_way_and_can_be_waded()
    {
        var map = MapLayout.Parse(Stream);
        var current = map.CellAt(new(2, 2));

        Assert.True(current.IsWalkable);
        Assert.Equal((1, 0), TileKinds.Current(current.Ground));
        Assert.Equal((0, -1), TileKinds.Current(TileKind.CurrentNorth));
        Assert.Null(TileKinds.Current(TileKind.Grass));
    }

    [Fact]
    public void A_stand_in_can_lead_a_flashback_party()
    {
        var ada = new CharacterDef("young_ada", "Ada", "young_ada", 80, 20) { StandIn = true };
        var party = new PartyRoster(ada);
        party.Join(new CharacterDef("young_silas", "Silas", "young_silas", 70, 20));

        Assert.Equal("young_ada", party.Leader.Id);
        Assert.Throws<InvalidOperationException>(() => party.Swap("young_ada", "nobody"));
        Assert.Throws<ArgumentException>(() => new PartyRoster(new CharacterDef("young_silas", "Silas", "young_silas", 70, 20)));

        var book = new CharacterBook();
        book.Load("""
            { "lead": { "name": "W", "look": "lead", "hp": 1, "energy": 1, "attack": 1, "defense": 1 },
              "young_ada": { "name": "Ada", "look": "young_ada", "hp": 1, "energy": 1, "attack": 1, "defense": 1, "standIn": true } }
            """, "t");
        Assert.True(book["young_ada"].CanLead);
        Assert.False(book["young_ada"].IsLead);
    }

    [Fact]
    public void Set_pieces_start_on_flags()
    {
        var book = new SetPieceBook();
        book.Load("""
            {
              "orchard": { "kind": "flashback", "on": "ate_apple", "party": ["young_ada", "young_silas"],
                           "to": ["long_ago", "start"], "ends": "fire_told", "back": ["orchard", "tree"] },
              "race": { "kind": "race", "on": "race_mike", "rival": "mike_fink", "rivalName": "Mike Fink", "length": 2400,
                        "won": "beat_mike", "lost": "lost_to_mike", "to": ["marvelous", "gangway"], "seed": 7 }
            }
            """, "test");

        var flashback = Assert.IsType<FlashbackDef>(book.StartedBy("ate_apple"));
        Assert.Equal(["young_ada", "young_silas"], flashback.Party);
        Assert.Equal(new MapSpot("orchard", "tree"), flashback.Back);
        Assert.Same(flashback, book.EndedBy("fire_told"));
        var race = Assert.IsType<RaceDef>(book.StartedBy("race_mike"));
        Assert.Equal((2400f, "beat_mike", 7), (race.Length, race.Won, race.Seed));
        Assert.Null(book.StartedBy("anything"));
        Assert.Throws<FormatException>(() => new SetPieceBook().Load("""{ "x": { "kind": "dance", "on": "a" } }""", "t"));
    }

    static KeelboatRace Run(Func<int, bool> poleThisTick, bool dodge, int seed = 3)
    {
        var race = new KeelboatRace(2400, seed);
        for (var tick = 0; tick < 10000 && !race.IsOver; tick++)
        {
            if (dodge)
            {
                // Look a little way ahead and slip into a clear lane.
                var ahead = race.Snags.FirstOrDefault(s => s.At > race.Distance && s.At - race.Distance < 60 && s.Lane == race.Lane);
                if (ahead != default) race.Steer(race.Lane == 0 ? 1 : -1);
            }
            if (poleThisTick(tick)) race.Pole();
            race.Tick(1 / 60f);
        }
        return race;
    }

    [Fact]
    public void Poling_hard_and_steering_clear_wins_the_race()
    {
        var race = Run(tick => tick % 12 == 0, dodge: true);
        Assert.True(race.IsOver);
        Assert.True(race.Won);
        Assert.Equal(0, race.SnagsHit);
    }

    [Fact]
    public void Drifting_loses_the_race()
    {
        var race = Run(_ => false, dodge: true);
        Assert.True(race.IsOver);
        Assert.False(race.Won);
    }

    [Fact]
    public void A_snag_stops_the_boat_for_a_moment()
    {
        var race = new KeelboatRace(2400, 3);
        var snag = race.Snags[0];
        while (race.Lane != snag.Lane) race.Steer(snag.Lane - race.Lane);
        while (race.SnagsHit == 0) race.Tick(1 / 60f);

        Assert.True(race.Stuck > 0);
        var stuckAt = race.Distance;
        race.Pole();
        race.Tick(0.2f);
        Assert.Equal(stuckAt, race.Distance);
        Assert.Equal(KeelboatRace.CruiseSpeed, race.Speed);
    }

    [Fact]
    public void Poling_adds_speed_up_to_a_limit_and_it_drains_away()
    {
        var race = new KeelboatRace(2400, 1);
        for (var i = 0; i < 20; i++) race.Pole();
        Assert.Equal(KeelboatRace.MaxSpeed, race.Speed);
        for (var i = 0; i < 600; i++) race.Tick(1 / 60f);
        Assert.Equal(KeelboatRace.CruiseSpeed, race.Speed);
    }

    [Fact]
    public void Legends_can_heal_and_shield_in_new_styles()
    {
        var book = new LegendBook();
        book.Load("""
            { "johnny": { "name": "Johnny Appleseed", "feat": "Orchard Bloom", "featText": "t", "quest": "q", "attack": 1, "power": 0,
                          "look": "johnny", "style": "orchard", "heal": 120, "shield": 4.5 } }
            """, "test");

        var johnny = book["johnny"];
        Assert.Equal(("orchard", 120, 4.5f), (johnny.Style, johnny.Heal, johnny.Shield));
        Assert.Throws<FormatException>(() => new LegendBook().Load(
            """{ "x": { "name": "X", "feat": "F", "featText": "t", "quest": "q", "attack": 1, "power": 1, "look": "x", "style": "jig" } }""", "t"));
    }

    [Fact]
    public void A_flag_can_be_cleared_to_happen_again()
    {
        var flags = new WorldFlags();
        flags.Set("race_mike");
        Assert.True(flags.Clear("race_mike"));
        Assert.True(flags.Set("race_mike"));
    }
}
