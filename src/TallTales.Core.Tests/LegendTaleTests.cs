using System.Numerics;
using TallTales.Core.Maps;
using TallTales.Core.Movement;
using TallTales.Core.Quests;
using TallTales.Core.Save;
using TallTales.Core.Story;

namespace TallTales.Core.Tests;

/// <summary>The deeds that tell a legend's tale on their own ground (docs/legend-tales.md): Paul's first.</summary>
public class LegendTaleTests
{
    [Fact]
    public void A_herded_animal_shies_away_from_whoever_comes_close_and_quicker_the_closer_they_get()
    {
        var babe = new Vector2(100, 100);
        Assert.Equal(Vector2.Zero, Herding.Step(babe, babe + new Vector2(Herding.ShyRadius + 1, 0)));
        var near = Herding.Step(babe, babe + new Vector2(20, 0));
        var far = Herding.Step(babe, babe + new Vector2(55, 0));
        Assert.True(near.X < 0 && MathF.Abs(near.Y) < 0.01f, "it goes away from them");
        Assert.True(near.Length() > far.Length());
        Assert.InRange(near.Length(), 0, Herding.Speed);
        Assert.True(Herding.Arrived(babe, babe + new Vector2(10, 0), 16));
    }

    [Fact]
    public void Babe_can_be_herded_on_a_map()
    {
        var map = MapLayout.Parse("""
            { "id": "snow", "rows": [ "NNNNNN", "NIINEN", "NNNNNN" ], "spawns": { "in": [0, 0] },
              "entities": [ { "kind": "npc", "id": "babe", "at": [1, 0], "look": "babe", "dialogue": "babe_moody",
                              "herd": { "to": [5, 2], "radius": 2, "sets": "babe_home" } } ] }
            """);
        var herd = map.Entities[0].Herd!;
        Assert.Equal(new GridPoint(5, 2), herd.To);
        Assert.Equal("babe_home", herd.Sets);
        Assert.Equal(TileKind.Snow, map.CellAt(new GridPoint(0, 0)).Ground);
        Assert.Equal(TileKind.Ice, map.CellAt(new GridPoint(1, 1)).Ground);
        Assert.True(TileKinds.IsWalkable(TileKind.Ice));
        Assert.Equal(TileKind.Tree, map.CellAt(new GridPoint(4, 1)).Object);
        Assert.Equal(TileKind.Snow, map.CellAt(new GridPoint(4, 1)).Ground);
        // Only an animal (an NPC) can be herded, and only onto open ground.
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""
            { "id": "snow", "rows": [ "NNNNNN" ], "spawns": { "in": [0, 0] },
              "entities": [ { "kind": "sign", "id": "babe", "at": [1, 0], "dialogue": "x", "herd": { "to": [5, 0], "sets": "y" } } ] }
            """));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse("""
            { "id": "snow", "rows": [ "NNNNNE" ], "spawns": { "in": [0, 0] },
              "entities": [ { "kind": "npc", "id": "babe", "at": [1, 0], "dialogue": "x", "herd": { "to": [5, 0], "sets": "y" } } ] }
            """));
    }

    [Fact]
    public void Snow_is_a_weather()
    {
        Assert.True(Weather.TryParse("snow", out var kind));
        Assert.Equal(WeatherKind.Snow, kind);
        Assert.True(new Weather(WeatherKind.Snow).SightScale < 1);
    }

    [Fact]
    public void The_griddle_can_be_greased_ahead_of_the_batter()
    {
        var run = new GriddleRun();
        for (var t = 0; t < 60 * 60 && !run.IsOver; t++) run.Tick(1 / 60f, run.AutoPush());
        Assert.True(run.IsOver);
        Assert.True(run.Won, $"stuck {run.Stuck} of {GriddleRun.Columns * GriddleRun.Rows}");
        Assert.Equal(GriddleRun.Columns * GriddleRun.Rows, run.Flapjacks + run.Stuck);
    }

    [Fact]
    public void Standing_about_on_the_griddle_ruins_breakfast()
    {
        var run = new GriddleRun();
        Assert.Equal(0, run.Batter);
        for (var t = 0; t < 60 * 60 && !run.IsOver; t++) run.Tick(1 / 60f, Vector2.Zero);
        Assert.True(run.IsOver);
        Assert.False(run.Won);
        Assert.True(run.Stuck > run.Flapjacks);
    }

    [Fact]
    public void Skating_slides_on_after_you_stop_pushing_and_bounces_off_the_rim()
    {
        var run = new GriddleRun();
        for (var i = 0; i < 30; i++) run.Tick(1 / 60f, new Vector2(1, 0));
        var pushed = run.Velocity.X;
        for (var i = 0; i < 10; i++) run.Tick(1 / 60f, Vector2.Zero);
        Assert.InRange(run.Velocity.X, 0.01f, pushed);
        for (var i = 0; i < 300; i++) run.Tick(1 / 60f, new Vector2(1, 0));
        Assert.InRange(run.Position.X, 0, GriddleRun.Columns);
    }

    [Fact]
    public void The_griddle_and_scenes_are_set_pieces()
    {
        var book = new SetPieceBook();
        book.Load("""
            { "griddle": { "kind": "griddle", "on": "griddle_go", "won": "griddle_greased", "lost": "griddle_burnt" },
              "swing": { "kind": "show", "on": "paul_axe_returned", "done": "swing_seen", "steps": [
                  { "look": [30, 10] }, { "walk": "paul", "to": [30, 10] }, { "face": "paul", "to": [38, 10] },
                  { "act": "paul" }, { "sweep": [36, 10], "radius": 80 }, { "shake": 0.5 }, { "sound": "timber" },
                  { "set": "forty_cleared" }, { "wait": 0.4 }, { "say": "paul_forty" }, { "look": "party" } ] } }
            """, "setpieces.json");
        var griddle = Assert.IsType<GriddleDef>(book.StartedBy("griddle_go"));
        Assert.Equal("griddle_greased", griddle.Won);
        var show = Assert.IsType<ShowDef>(book.StartedBy("paul_axe_returned"));
        Assert.Equal("swing_seen", show.Done);
        Assert.Equal(
            [ShowStepKind.Look, ShowStepKind.Walk, ShowStepKind.Face, ShowStepKind.Act, ShowStepKind.Sweep, ShowStepKind.Shake,
             ShowStepKind.Sound, ShowStepKind.Set, ShowStepKind.Wait, ShowStepKind.Say, ShowStepKind.Look],
            show.Steps.Select(s => s.Kind));
        Assert.Equal(new GridPoint(30, 10), show.Steps[1].At);
        Assert.Equal("paul", show.Steps[1].Actor);
        Assert.Equal(80, show.Steps[4].Radius);
        Assert.Null(show.Steps[^1].At);

        var bad = new SetPieceBook();
        Assert.Throws<FormatException>(() => bad.Load("""{ "s": { "kind": "show", "on": "x", "steps": [ { "dance": "paul" } ] } }""", "setpieces.json"));
        Assert.Throws<FormatException>(() => bad.Load("""{ "s": { "kind": "show", "on": "y", "steps": [ { "walk": "paul" } ] } }""", "setpieces.json"));
    }

    [Fact]
    public void A_scene_that_says_something_missing_is_a_problem()
    {
        var pieces = new SetPieceBook();
        pieces.Load("""{ "s": { "kind": "show", "on": "x", "steps": [ { "say": "nobody_wrote_this" } ] } }""", "setpieces.json");
        var problems = WorldCheck.Problems(new GameContent { SetPieces = pieces });
        Assert.Contains(problems, p => p.Contains("nobody_wrote_this"));
    }

    static SteelDrive Drive(bool race, Func<SteelDrive, bool> press, int limit = 60 * 120)
    {
        var drive = new SteelDrive(race);
        for (var t = 0; t < limit && !drive.IsOver; t++)
        {
            if (press(drive)) drive.Press();
            drive.Tick(1 / 60f);
        }
        return drive;
    }

    [Fact]
    public void A_steady_shaker_beats_the_steam_drill_fourteen_feet_to_nine_or_so()
    {
        var drive = Drive(race: true, d => d.AutoPress());
        Assert.True(drive.IsOver);
        Assert.True(drive.Won);
        Assert.Equal(SteelDrive.RaceBlows, drive.Good);
        Assert.InRange(drive.Depth, 14, 16);
        Assert.InRange(drive.DrillDepth, 8, 11);
    }

    [Fact]
    public void Only_fair_turns_lose_the_race_and_a_missed_one_binds_the_steel()
    {
        // Pressing a little late every blow: fair, never good.
        var fair = Drive(race: true, d => d.Clock >= d.NextBlow + 0.15f);
        Assert.True(fair.IsOver);
        Assert.Equal(SteelDrive.RaceBlows, fair.Fair);
        Assert.False(fair.Won);

        var drive = new SteelDrive(race: true);
        while (drive.Blows == 0) drive.Tick(1 / 60f);
        Assert.Equal(SteelTurn.Missed, drive.Last);
        Assert.True(drive.Bound);
        Assert.Equal(0, drive.Depth);
        // While it's bound, a press does nothing.
        drive.Press();
        while (drive.Bound) drive.Tick(1 / 60f);
        Assert.Equal(1, drive.Blows);
    }

    [Fact]
    public void Practice_ends_once_the_steel_is_driven_deep_enough_and_a_press_far_too_soon_is_ignored()
    {
        var drive = new SteelDrive(race: false);
        drive.Press();   // a beat and a half early: nothing happens
        while (drive.Blows == 0) drive.Tick(1 / 60f);
        Assert.Equal(SteelTurn.Missed, drive.Last);

        var practice = Drive(race: false, d => d.AutoPress());
        Assert.True(practice.Won);
        Assert.Equal((int)(SteelDrive.PracticeDepth / SteelDrive.GoodDepth), practice.Good);
        Assert.Equal(0, practice.DrillDepth);
    }

    [Fact]
    public void Shaking_steel_is_a_set_piece()
    {
        var book = new SetPieceBook();
        book.Load("""
            { "practice": { "kind": "steel", "on": "steel_go", "won": "steel_shaken" },
              "race": { "kind": "steel", "on": "race_go", "race": true, "won": "john_henry_raced", "lost": "race_lost" } }
            """, "setpieces.json");
        var practice = Assert.IsType<SteelDef>(book.StartedBy("steel_go"));
        Assert.False(practice.Race);
        Assert.Null(practice.Lost);
        var race = Assert.IsType<SteelDef>(book.StartedBy("race_go"));
        Assert.True(race.Race);
        Assert.Equal("race_lost", race.Lost);
        Assert.Throws<FormatException>(() => new SetPieceBook().Load("""{ "r": { "kind": "steel", "on": "x", "race": true, "won": "y" } }""", "setpieces.json"));
    }

    [Fact]
    public void Timing_games_come_in_skins_flags_can_wait_for_all_of_several_and_a_race_can_be_ridden_on_a_catfish()
    {
        var book = new SetPieceBook();
        book.Load("""
            { "levee": { "kind": "steel", "on": "levee_go", "race": true, "skin": "bags", "won": "levee_held", "lost": "levee_broke" },
              "seeds": { "kind": "all", "of": ["planted_1", "planted_2", "planted_3"], "sets": "seeds_planted" },
              "catfish": { "kind": "race", "on": "ride_go", "rival": "catfish", "rivalName": "Sluefoot Sue", "mine": "catfish",
                           "length": 4000, "won": "catfish_won", "lost": "catfish_lost", "to": ["rio_grande_camp", "from_world"] } }
            """, "setpieces.json");
        Assert.Equal("bags", Assert.IsType<SteelDef>(book.StartedBy("levee_go")).Skin);
        var all = Assert.Single(book.All.OfType<AllOfDef>());
        Assert.Equal(3, all.Of.Count);
        Assert.Equal("seeds_planted", all.Sets);
        Assert.Equal("catfish", Assert.IsType<RaceDef>(book.StartedBy("ride_go")).Mine);
        Assert.Throws<FormatException>(() => new SetPieceBook().Load("""{ "x": { "kind": "steel", "on": "x", "skin": "juggle", "won": "y" } }""", "setpieces.json"));
        Assert.Throws<FormatException>(() => new SetPieceBook().Load("""{ "x": { "kind": "all", "of": ["a"], "sets": "y" } }""", "setpieces.json"));
    }

    [Fact]
    public void A_save_from_past_Pauls_axe_has_his_tale_done_too()
    {
        var save = new SaveData { Version = 1, Flags = ["paul_axe_returned", "defeated:hodag"] };
        var flags = SaveGame.RestoreFlags(save);
        Assert.True(flags.Has("babe_home"));
        Assert.True(flags.Has("griddle_greased"));
        Assert.True(flags.Has("forty_cleared"));
        var fresh = SaveGame.RestoreFlags(new SaveData { Flags = ["road_cleared"] });
        Assert.False(fresh.Has("babe_home"));
        // Likewise John Henry's: a save that had already met him at the old rail camp skips the cut and the night.
        var met = SaveGame.RestoreFlags(new SaveData { Version = 1, Flags = ["talked:rail_camp/john_henry"] });
        // A save made since walked past the deeds on purpose (or hasn't done them yet): nothing's marked done.
        var now = SaveGame.RestoreFlags(new SaveData { Flags = ["seen:orchard", "defeated:steam_drill"] });
        Assert.False(now.Has("seeds_planted"));
        Assert.False(now.Has("john_to_camp"));
        Assert.True(met.Has("talked:big_bend_cut/john_henry"));
        Assert.True(met.Has("john_held_roof"));
        Assert.False(met.Has("john_henry_raced"));
    }
}
