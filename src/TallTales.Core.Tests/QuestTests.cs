using System.Numerics;
using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;

namespace TallTales.Core.Tests;

public class QuestTests
{
    const string QuestJson = """
        {
          // a quest in three steps
          "paul": {
            "name": "The Quiet Camp", "start": "joined:pete",
            "stages": [
              { "id": "road", "goal": "Clear the road.", "done": "road_cleared" },
              { "id": "camp", "goal": "Find the camp.", "done": "talked:north/paul" },
              { "id": "axe", "goal": "Get the axe back.", "done": "axe_returned" },
            ],
            "rewards": { "techs": { "lead": ["axe_sweep"] } }
          }
        }
        """;

    static QuestBook Book()
    {
        var book = new QuestBook();
        book.Load(QuestJson, "test");
        return book;
    }

    static WorldFlags Flags(params string[] set)
    {
        var flags = new WorldFlags();
        foreach (var f in set) flags.Set(f);
        return flags;
    }

    [Fact]
    public void Reads_stages_and_rewards()
    {
        var quest = Book()["paul"];
        Assert.Equal("The Quiet Camp", quest.Name);
        Assert.Equal(["road", "camp", "axe"], quest.Stages.Select(s => s.Id));
        Assert.Equal(["axe_sweep"], quest.Rewards.Techs["lead"]);
    }

    [Theory]
    [InlineData("""{ "q": { "name": "Q", "start": "s", "stages": [] } }""", "stages")]
    [InlineData("""{ "q": { "name": "Q", "stages": [ { "id": "a", "goal": "g", "done": "d" } ] } }""", "start")]
    [InlineData("""{ "q": { "name": "Q", "start": "s", "stages": [ { "id": "a", "goal": "g" } ] } }""", "done")]
    [InlineData("""{ "q": { "name": "Q", "start": "s", "stages": [ { "id": "a", "goal": "g", "done": "d" }, { "id": "a", "goal": "g", "done": "e" } ] } }""", "same id")]
    public void Rejects_broken_quests(string json, string reason)
    {
        var e = Assert.Throws<FormatException>(() => new QuestBook().Load(json, "test"));
        Assert.Contains(reason, e.Message);
    }

    [Fact]
    public void Progress_comes_from_flags_and_stages_count_in_order()
    {
        var quest = Book()["paul"];

        Assert.Equal(new QuestProgress(QuestStatus.NotStarted, 0), QuestLog.ProgressOf(quest, Flags("road_cleared")));
        Assert.Equal(new QuestProgress(QuestStatus.Active, 0), QuestLog.ProgressOf(quest, Flags("joined:pete")));
        Assert.Equal("camp", QuestLog.CurrentStage(quest, Flags("joined:pete", "road_cleared"))!.Id);
        // The axe came back before the camp was found: it doesn't count until the camp is.
        Assert.Equal(1, QuestLog.ProgressOf(quest, Flags("joined:pete", "road_cleared", "axe_returned")).Stage);
        Assert.Equal(QuestStatus.Complete,
            QuestLog.ProgressOf(quest, Flags("joined:pete", "road_cleared", "talked:north/paul", "axe_returned")).Status);
    }

    [Fact]
    public void The_log_reports_each_change_once()
    {
        var log = new QuestLog(Book());
        var flags = new WorldFlags();
        Assert.Empty(log.Update(flags));

        flags.Set("joined:pete");
        var started = Assert.Single(log.Update(flags));
        Assert.Equal(QuestEventKind.Started, started.Kind);
        Assert.Equal("road", started.Stage!.Id);
        Assert.Empty(log.Update(flags));

        flags.Set("road_cleared");
        var advanced = Assert.Single(log.Update(flags));
        Assert.Equal((QuestEventKind.Advanced, "camp"), (advanced.Kind, advanced.Stage!.Id));

        flags.Set("talked:north/paul");
        flags.Set("axe_returned");
        Assert.Equal(QuestEventKind.Completed, Assert.Single(log.Update(flags)).Kind);
        Assert.True(log.IsComplete("paul", flags));
    }

    [Fact]
    public void A_quest_starting_part_done_is_announced_at_its_real_stage()
    {
        var log = new QuestLog(Book());
        var flags = Flags("road_cleared");
        log.Update(flags);

        flags.Set("joined:pete");
        var started = Assert.Single(log.Update(flags));
        Assert.Equal((QuestEventKind.Started, "camp"), (started.Kind, started.Stage!.Id));
    }

    [Fact]
    public void A_quiet_update_takes_the_current_state_without_announcing_it()
    {
        var log = new QuestLog(Book());
        var flags = Flags("joined:pete", "road_cleared");
        Assert.Empty(log.Update(flags, quietly: true));
        flags.Set("talked:north/paul");
        Assert.Equal(QuestEventKind.Advanced, Assert.Single(log.Update(flags)).Kind);
    }

    [Fact]
    public void Legends_load_and_the_gauge_fills_to_a_cap_and_empties_on_a_feat()
    {
        var legends = new LegendBook();
        legends.Load("""
            { "paul": { "name": "Paul Bunyan", "feat": "Timber!", "featText": "t", "quest": "paul", "attack": 30, "power": 45, "followUp": 25, "look": "paul" } }
            """, "test");
        Assert.Equal(25, legends["paul"].FollowUp);
        Assert.Throws<FormatException>(() => new LegendBook().Load("""{ "x": { "name": "X" } }""", "test"));

        var gauge = new LegendGauge();
        Assert.False(gauge.Spend());
        gauge.Value += 250;
        Assert.Equal(LegendGauge.Max, gauge.Value);
        Assert.True(gauge.IsFull);
        Assert.True(gauge.Spend());
        Assert.Equal(0, gauge.Value);
    }

    [Fact]
    public void World_check_follows_quest_rewards_and_legends()
    {
        var characters = new CharacterBook();
        characters.Load("""{ "lead": { "name": "W", "look": "lead", "hp": 1, "energy": 1, "attack": 1, "defense": 1 } }""", "test");
        var quests = new QuestBook();
        quests.Load("""
            { "q": { "name": "Q", "start": "s", "stages": [ { "id": "a", "goal": "g", "done": "d" } ],
                     "rewards": { "techs": { "lead": ["nothing"], "ghost": ["x"] } } } }
            """, "test");
        var legends = new LegendBook();
        legends.Load("""{ "l": { "name": "L", "feat": "F", "featText": "t", "quest": "missing", "attack": 1, "power": 1, "look": "x" } }""", "test");

        var problems = WorldCheck.Problems(new GameContent { Characters = characters, Quests = quests, Legends = legends });

        Assert.Contains(problems, p => p.Contains("teaches 'lead' tech 'nothing', which doesn't exist"));
        Assert.Contains(problems, p => p.Contains("'ghost', which isn't a character"));
        Assert.Contains(problems, p => p.Contains("quest 'missing', which doesn't exist"));
    }

    [Fact]
    public void Members_learn_new_techs_once()
    {
        var wren = new PartyMemberState(new CharacterDef("lead", "W", "lead", 10, 10, Techs: ["whirlwind"]));
        Assert.True(wren.Learn("axe_sweep"));
        Assert.False(wren.Learn("axe_sweep"));
        Assert.False(wren.Learn("whirlwind"));
        Assert.Equal(["whirlwind", "axe_sweep"], wren.Techs);
    }

    // ---- Map entities that change with flags ----------------------------------------------------

    static MapLayout Map(string entities, string enemies = "[]") => MapLayout.Parse($$"""
        { "id": "m", "rows": ["....."], "spawns": { "s": [0, 0] }, "entities": {{entities}}, "enemies": {{enemies}} }
        """);

    [Fact]
    public void Flags_switch_an_entitys_conversation_and_can_take_it_off_the_map()
    {
        var map = Map("""
            [ { "kind": "obstacle", "id": "rocks", "at": [1, 0], "dialogue": "stuck", "hiddenIf": "cleared",
                "when": [ { "flag": "joined:pete", "dialogue": "heave", "sets": "cleared" } ] } ]
            """);
        var rocks = map.Entities[0];
        var party = new PartyRoster(new CharacterDef("lead", "W", "lead", 1, 1));
        var flags = new WorldFlags();

        Assert.Equal(EntityKind.Obstacle, rocks.Kind);
        Assert.Equal(("stuck", (string?)null), (EntityInteraction.Resolve("m", rocks, flags, party).Dialogue, EntityInteraction.Resolve("m", rocks, flags, party).Sets));

        flags.Set("joined:pete");
        var result = EntityInteraction.Resolve("m", rocks, flags, party);
        Assert.Equal(("heave", "cleared"), (result.Dialogue, result.Sets));

        Assert.True(EntityInteraction.IsPresent(rocks, party, flags));
        flags.Set("cleared");
        Assert.False(EntityInteraction.IsPresent(rocks, party, flags));
    }

    [Fact]
    public void A_beaten_boss_stays_beaten_and_giants_are_npcs_only()
    {
        var map = Map("""[ { "kind": "npc", "id": "paul", "at": [1, 0], "dialogue": "d", "scale": 2 } ]""",
            """[ { "kind": "hodag", "at": [3, 0], "flag": "defeated:hodag" } ]""");
        Assert.Equal(2, map.Entities[0].Scale);

        var hodag = map.Enemies[0];
        Assert.True(EntityInteraction.IsPresent(hodag, new WorldFlags()));
        Assert.False(EntityInteraction.IsPresent(hodag, Flags("defeated:hodag")));

        Assert.Throws<MapFormatException>(() => Map("""[ { "kind": "sign", "id": "x", "at": [1, 0], "dialogue": "d", "scale": 2 } ]"""));
        Assert.Throws<MapFormatException>(() => Map("""[ { "kind": "npc", "id": "x", "at": [1, 0], "dialogue": "d", "when": [ { "flag": "f" } ] } ]"""));
    }

    [Fact]
    public void World_check_finds_missing_branch_dialogue()
    {
        var map = Map("""[ { "kind": "npc", "id": "x", "at": [1, 0], "dialogue": "d", "when": [ { "flag": "f", "dialogue": "gone" } ] } ]""");
        var dialogue = new DialogueBook();
        dialogue.Load("""{ "d": ["hi"] }""", "test");

        Assert.Contains(WorldCheck.Problems(new GameContent { Maps = [map], Dialogue = dialogue }), p => p.Contains("'gone'"));
    }

    // ---- The hodag's sweep ------------------------------------------------------------------------

    [Fact]
    public void A_big_enemy_sweeps_all_round_when_someone_is_close_and_lunges_when_further()
    {
        var hodag = new EnemyDef("hodag", "Hodag", "hodag", 200, 14, 10, 14, Speed: 30, ChaseSpeed: 60, Sight: 140,
            AttackRange: 70, AttackSpeed: 240, WindUp: 0.5f, AttackTime: 0.3f, Recover: 1, SweepRange: 30, SweepPower: 12, Scale: 2, Boss: true);
        var home = new Vector2(100, 100);

        EnemyIntent Attack(Vector2 target)
        {
            var brain = new EnemyBrain(hodag, new Random(1));
            EnemyIntent last = default;
            for (var t = 0f; t < 1.2f && last.Mood != EnemyMood.Attack; t += 1 / 60f) last = brain.Think(new Senses(home, home, target), 1 / 60f);
            return last;
        }

        var close = Attack(home + new Vector2(20, 0));
        Assert.True(close.Sweeping);
        Assert.Equal(Vector2.Zero, close.Velocity);

        var far = Attack(home + new Vector2(60, 0));
        Assert.False(far.Sweeping);
        Assert.True(far.Velocity.X > 0);
    }
}
