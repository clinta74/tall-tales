using System.Numerics;
using TallTales.Core.Combat;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Quests;
using TallTales.Core.Story;
using TallTales.Core.Techs;

namespace TallTales.Core.Tests;

public class ActFiveTests
{
    // ---- The Hidebehind ----------------------------------------------------------------------

    [Fact]
    public void Something_at_your_back_is_behind_you()
    {
        var down = new Vector2(0, 1);
        Assert.True(Lurker.IsBehind(Vector2.Zero, down, new Vector2(0, -20)));
        Assert.False(Lurker.IsBehind(Vector2.Zero, down, new Vector2(0, 20)));
        Assert.Equal(new Vector2(0, -Lurker.Distance), Lurker.SpotBehind(Vector2.Zero, down));
    }

    [Fact]
    public void The_hidebehind_stays_hidden_at_your_back()
    {
        var lurker = new Lurker();
        var step = lurker.Tick("wren", Vector2.Zero, new Vector2(1, 0), new Vector2(-30, 0), 0.1f);
        Assert.True(step.Hidden);
        Assert.False(step.Slip);
        Assert.Equal(new Vector2(-Lurker.Distance, 0), step.Spot);
    }

    [Fact]
    public void Turning_to_face_it_makes_it_slip_round_behind_you()
    {
        var lurker = new Lurker();
        // Wren turns round: it's in front of them now, and close.
        var step = lurker.Tick("wren", Vector2.Zero, new Vector2(-1, 0), new Vector2(-30, 0), 0.1f);
        Assert.True(step.Slip);
        Assert.Equal(new Vector2(Lurker.Distance, 0), step.Spot);
        // Far off, it doesn't bother.
        Assert.False(lurker.Tick("wren", Vector2.Zero, new Vector2(-1, 0), new Vector2(-400, 0), 0.1f).Slip);
    }

    [Fact]
    public void Switching_who_you_steer_catches_it_in_the_open()
    {
        var lurker = new Lurker();
        lurker.Tick("wren", Vector2.Zero, new Vector2(1, 0), new Vector2(-30, 0), 0.1f);
        var step = lurker.Tick("pete", new Vector2(50, 0), new Vector2(-1, 0), new Vector2(-30, 0), 0.1f);
        Assert.False(step.Hidden);
        Assert.False(step.Slip);
        // It stays caught out a while, then hides again.
        Assert.False(lurker.Tick("pete", new Vector2(50, 0), new Vector2(-1, 0), new Vector2(-30, 0), Lurker.ExposedTime - 0.5f).Hidden);
        Assert.True(lurker.Tick("pete", new Vector2(50, 0), new Vector2(-1, 0), new Vector2(80, 0), 1f).Hidden);
    }

    [Fact]
    public void The_first_leader_it_sees_isnt_a_switch()
    {
        var lurker = new Lurker();
        Assert.True(lurker.Tick("wren", Vector2.Zero, new Vector2(1, 0), new Vector2(-30, 0), 0).Hidden);
    }

    [Fact]
    public void Lurking_is_read_from_the_enemy_data()
    {
        var book = new EnemyBook();
        book.Load("""
            { "hidebehind": { "name": "The Hidebehind", "look": "hidebehind", "hp": 900, "attack": 30, "defense": 20, "power": 26,
                              "speed": 40, "chaseSpeed": 90, "sight": 300, "attackRange": 40, "attackSpeed": 200, "lurks": true, "boss": true },
              "usher": { "name": "Usher", "look": "usher", "hp": 100, "attack": 20, "defense": 10, "power": 14,
                         "speed": 40, "chaseSpeed": 80, "sight": 100, "attackRange": 30, "attackSpeed": 200 } }
            """, "enemies.json");
        Assert.True(book["hidebehind"].Lurks);
        Assert.False(book["usher"].Lurks);
    }

    // ---- The flying canoe --------------------------------------------------------------------

    [Fact]
    public void Gliding_alone_doesnt_get_there_before_dawn()
    {
        var flight = Fly(new CanoeFlight(3000, 30, 5), paddle: false);
        Assert.Equal(FlightEnd.Dawn, flight.End);
        Assert.False(flight.Won);
    }

    [Fact]
    public void Paddling_round_the_steeples_gets_there_before_dawn()
    {
        var flight = Fly(new CanoeFlight(3000, 30, 5), paddle: true);
        Assert.Equal(FlightEnd.Arrived, flight.End);
        Assert.True(flight.Night < 1);
    }

    /// <summary>Flies it to the end, always into whichever lane is clear of the next steeples.</summary>
    static CanoeFlight Fly(CanoeFlight flight, bool paddle)
    {
        while (!flight.IsOver)
        {
            var ahead = flight.Steeples.Where(s => s.At > flight.Distance && s.At - flight.Distance < 60).ToList();
            var clear = Enumerable.Range(0, CanoeFlight.Lanes).OrderBy(l => Math.Abs(l - flight.Lane)).First(l => ahead.All(s => s.Lane != l));
            if (clear != flight.Lane) flight.Steer(clear - flight.Lane);
            if (paddle) flight.Paddle();
            flight.Tick(0.05f);
        }
        return flight;
    }

    [Fact]
    public void Touching_a_steeple_breaks_the_bargain()
    {
        var flight = new CanoeFlight(4000, 120, 3);
        var steeple = flight.Steeples[0];
        while (flight.Lane != steeple.Lane) flight.Steer(steeple.Lane - flight.Lane);
        while (!flight.IsOver) flight.Tick(0.05f);
        Assert.Equal(FlightEnd.Steeple, flight.End);
        Assert.InRange(flight.Distance, steeple.At - CanoeFlight.SteepleReach - 10, steeple.At + CanoeFlight.SteepleReach);
    }

    [Fact]
    public void Steeples_never_fill_every_lane_at_once()
    {
        var flight = new CanoeFlight(20000, 999, 7);
        Assert.NotEmpty(flight.Steeples);
        Assert.All(flight.Steeples.GroupBy(s => s.At), g => Assert.True(g.Select(s => s.Lane).Distinct().Count() < CanoeFlight.Lanes));
        Assert.All(flight.Steeples, s => Assert.InRange(s.Lane, 0, CanoeFlight.Lanes - 1));
    }

    [Fact]
    public void Flights_and_travel_are_set_pieces()
    {
        var book = new SetPieceBook();
        book.Load("""
            { "canoe": { "kind": "flight", "on": "canoe_bargain", "length": 6000, "dawn": 70, "seed": 4,
                         "won": "canoe_landed", "lost": "canoe_fell", "to": ["harbour", "canoe"] },
              "home": { "kind": "travel", "on": "hidebehind_gone", "to": ["tutorial_town", "telling"] } }
            """, "setpieces.json");
        var flight = Assert.IsType<FlightDef>(book.StartedBy("canoe_bargain"));
        Assert.Equal(6000, flight.Length);
        Assert.Equal(70, flight.Dawn);
        Assert.Equal(new MapSpot("harbour", "canoe"), flight.To);
        var home = Assert.IsType<TravelDef>(book.StartedBy("hidebehind_gone"));
        Assert.Equal(new MapSpot("tutorial_town", "telling"), home.To);
    }

    // ---- Gran's techs --------------------------------------------------------------------------

    const string GranTechs = """
        {
          "big_one": { "name": "The Big One", "text": "Gran tells it big.", "users": ["gran"], "cost": 10, "cooldown": 4,
                       "effect": "damage", "area": "around", "power": 20, "reach": 60, "windUp": 0.3, "active": 0.1, "recover": 0.3,
                       "versions": ["big_fish", "big_bear", "big_wind"] },
          "big_fish": { "name": "The Big Fish", "text": "A fish so big.", "users": ["gran"], "cost": 10, "cooldown": 4,
                        "effect": "damage", "area": "front", "power": 30, "reach": 40, "width": 30, "windUp": 0.3, "active": 0.1, "recover": 0.3 },
          "big_bear": { "name": "The Big Bear", "text": "A bear so big.", "users": ["gran"], "cost": 10, "cooldown": 4,
                        "effect": "damage", "area": "around", "power": 24, "reach": 50, "windUp": 0.3, "active": 0.1, "recover": 0.3, "stuns": 2 },
          "big_wind": { "name": "The Big Wind", "text": "A wind so big.", "users": ["gran"], "cost": 10, "cooldown": 4,
                        "effect": "heal", "area": "around", "power": 30, "reach": 80, "windUp": 0.3, "active": 0.1, "recover": 0.3 }
        }
        """;

    [Fact]
    public void Gran_never_tells_it_the_same_way_twice()
    {
        var techs = new TechBook();
        techs.Load(GranTechs, "techs.json");
        var tech = techs["big_one"];
        Assert.Equal(["big_fish", "big_bear", "big_wind"], tech.Versions);
        var random = new Random(1);
        string? last = null;
        var told = new HashSet<string>();
        for (var i = 0; i < 60; i++)
        {
            var next = TechRules.Retell(tech, last, random);
            Assert.NotEqual(last, next);
            Assert.Contains(next, tech.Versions);
            told.Add(next);
            last = next;
        }
        Assert.Equal(3, told.Count);
        // An ordinary tech is just itself.
        Assert.Equal("big_fish", TechRules.Retell(techs["big_fish"], null, random));
    }

    [Fact]
    public void Versions_must_be_real_techs_of_the_same_user()
    {
        var techs = new TechBook();
        techs.Load(GranTechs.Replace("\"big_wind\"] }", "\"big_moose\"] }"), "techs.json");
        var problems = WorldCheck.Problems(new GameContent { Techs = techs, Characters = Characters("gran") });
        Assert.Contains(problems, p => p.Contains("big_moose"));

        Assert.Throws<FormatException>(() => new TechBook().Load("""
            { "one": { "name": "One", "text": "x", "users": ["gran"], "cost": 1, "cooldown": 1, "effect": "damage", "area": "around",
                       "power": 1, "reach": 1, "windUp": 0, "active": 0.1, "recover": 0, "versions": ["two"] } }
            """, "techs.json"));
    }

    static Party.CharacterBook Characters(params string[] ids)
    {
        var book = new Party.CharacterBook();
        book.Load("{" + string.Join(",", new[] { "lead" }.Concat(ids).Select(id =>
            $"\"{id}\": {{ \"name\": \"{id}\", \"look\": \"{id}\", \"hp\": 100, \"energy\": 20, \"attack\": 10, \"defense\": 5, \"techs\": [], \"growth\": {{ \"hp\": 1, \"energy\": 1, \"attack\": 1, \"defense\": 1 }} }}")) + "}", "characters.json");
        return book;
    }

    // ---- The Telling and Wren's Tall Tale ------------------------------------------------------

    const string Deeds = """
        {
          "wagon": { "name": "The Critter Wagon", "look": "critter_wagon", "plain": "We beat some wranglers.", "tall": "It was the size of a barn.", "taller": "I lifted it over my head." },
          "drill": { "name": "The Steam Drill", "look": "steam_drill", "plain": "We stopped a drill.", "tall": "It was the size of a church.", "taller": "I drove it back into the mountain." },
          "storm": { "name": "The Printed Storm", "look": "printed_storm", "plain": "We stopped a press.", "tall": "It rained ink.", "taller": "I wrung it out like a dishrag." },
          "press": { "name": "The Press", "look": "the_press", "plain": "We broke a machine.", "tall": "It printed a mountain.", "taller": "I stamped it flat." },
          "hall": { "name": "The Hall", "look": "hidebehind", "plain": "We got Gran back.", "tall": "Every story in it walked out.", "taller": "I told it so tall the roof came off." }
        }
        """;

    static TellingBook Book()
    {
        var book = new TellingBook();
        book.Load(Deeds, "tellings.json");
        return book;
    }

    [Fact]
    public void How_a_deed_was_told_is_a_flag()
    {
        var book = Book();
        var wagon = book.All[0];
        var flags = new WorldFlags();
        Assert.Null(TellingBook.Told(wagon, flags));
        flags.Set("told:wagon/tall");
        Assert.Equal(TellingLevel.Tall, TellingBook.Told(wagon, flags));
        Assert.Equal("told:wagon/taller", wagon.Flag(TellingLevel.Taller));
        Assert.Equal("It was the size of a barn.", wagon.As(TellingLevel.Tall));
    }

    [Fact]
    public void The_tall_tale_is_made_of_the_deeds_told_tallest()
    {
        var book = Book();
        var flags = new WorldFlags();
        flags.Set("told:wagon/plain");
        flags.Set("told:drill/taller");
        flags.Set("told:storm/tall");
        flags.Set("told:press/taller");
        flags.Set("told:hall/plain");
        var tale = TallTale.Compose(book, flags);
        Assert.Equal(["drill", "press", "storm", "wagon"], tale.Select(d => d.Deed.Id));
        Assert.Equal(TellingLevel.Taller, tale[0].Level);
        Assert.Equal(TallTale.MaxDeeds, tale.Count);
    }

    [Fact]
    public void Untold_deeds_arent_in_the_tale()
    {
        var flags = new WorldFlags();
        flags.Set("told:storm/plain");
        Assert.Equal(["storm"], TallTale.Compose(Book(), flags).Select(d => d.Deed.Id));
        Assert.Empty(TallTale.Compose(Book(), new WorldFlags()));
    }

    [Fact]
    public void Taller_tellings_hit_harder()
    {
        Assert.Equal(20, TallTale.Power(TellingLevel.Plain, 20));
        Assert.Equal(30, TallTale.Power(TellingLevel.Tall, 20));
        Assert.Equal(40, TallTale.Power(TellingLevel.Taller, 20));
    }

    [Fact]
    public void Every_deed_needs_its_telling()
    {
        var problems = WorldCheck.Problems(new GameContent { Tellings = Book() });
        Assert.Contains(problems, p => p.Contains("telling_drill"));
    }

    [Fact]
    public void A_deed_needs_every_way_of_telling_it()
    {
        Assert.Throws<FormatException>(() => new TellingBook().Load("""{ "x": { "name": "X", "look": "x", "plain": "a", "tall": "b" } }""", "tellings.json"));
    }

    // ---- Legends, tiles and the epilogue --------------------------------------------------------

    [Fact]
    public void The_last_legends_have_styles_of_their_own()
    {
        var book = new LegendBook();
        book.Load("""
            { "joe": { "name": "Joe Magarac", "feat": "Molten Pour", "featText": "x", "quest": "joe", "attack": 40, "power": 50, "look": "joe_magarac", "style": "pour", "shield": 4 },
              "stormalong": { "name": "Old Stormalong", "feat": "Tidal Wave", "featText": "x", "quest": "stormalong", "attack": 42, "power": 55, "followUp": 30, "look": "stormalong", "style": "wave" },
              "wren": { "name": "Wren", "feat": "Wren's Tall Tale", "featText": "x", "quest": "great_telling", "attack": 44, "power": 30, "look": "lead", "style": "tale" } }
            """, "legends.json");
        Assert.Equal("pour", book["joe"].Style);
        Assert.Equal("wave", book["stormalong"].Style);
        Assert.Equal("tale", book["wren"].Style);
    }

    [Fact]
    public void Steel_valley_and_the_coast_have_tiles_of_their_own()
    {
        var map = MapLayout.Parse("""
            { "id": "works", "rows": [ "iiimmmiii", "zzzzlrjjj" ], "spawns": { "in": [0, 0] },
              "changes": [ { "flag": "bar_bent", "at": [3, 0], "rows": [ "iii" ] } ] }
            """);
        Assert.Equal(TileKind.Molten, map.CellAt(new GridPoint(4, 0)).Ground);
        Assert.False(TileKinds.IsWalkable(TileKind.Molten));
        Assert.True(TileKinds.IsWalkable(TileKind.Iron));
        Assert.Equal(TileKind.Cobble, map.CellAt(new GridPoint(0, 1)).Ground);
        Assert.Equal(TileKind.Fence, map.CellAt(new GridPoint(4, 1)).Object);
        Assert.Equal(TileKind.Rock, map.CellAt(new GridPoint(5, 1)).Object);
        Assert.Equal(TileKind.Marble, map.CellAt(new GridPoint(6, 1)).Ground);
        var flags = new WorldFlags();
        flags.Set("bar_bent");
        Assert.Equal(TileKind.Iron, map.Patched(flags).CellAt(new GridPoint(4, 0)).Ground);
    }

    [Fact]
    public void The_epilogue_has_no_number()
    {
        var acts = new ActBook();
        acts.Load("""
            [ { "id": "act1", "number": "I", "title": "Gran's Trail", "dialogue": "act1_card" },
              { "id": "epilogue", "title": "Every Word", "start": "the_end", "dialogue": "epilogue_card" } ]
            """, "acts.json");
        Assert.Equal("", acts.OpenedBy("the_end")!.Number);
    }
}
