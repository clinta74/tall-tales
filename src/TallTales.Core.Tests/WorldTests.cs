using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Techs;
using TallTales.Core.World;

namespace TallTales.Core.Tests;

public class WorldTests
{
    static MapLayout Map(string id, string exits = "[]", string entities = "[]") => MapLayout.Parse($$"""
        { "id": "{{id}}", "rows": ["....", "...."], "spawns": { "start": [1, 1] }, "exits": {{exits}}, "entities": {{entities}} }
        """);

    static CharacterBook Characters()
    {
        var book = new CharacterBook();
        book.Load("""
            { "lead": { "name": "W", "look": "lead", "hp": 1, "energy": 1, "attack": 1, "defense": 1 }, "pete": { "name": "P", "look": "lumberjack", "hp": 1, "energy": 1, "attack": 1, "defense": 1 } }
            """, "test");
        return book;
    }

    static EnemyBook Enemies()
    {
        var book = new EnemyBook();
        book.Load("""
            { "jackalope": { "name": "J", "look": "jackalope", "hp": 1, "attack": 1, "defense": 1, "power": 1, "speed": 1,
                             "chaseSpeed": 1, "sight": 1, "attackRange": 1, "attackSpeed": 1 } }
            """, "test");
        return book;
    }

    static PartyRoster NewParty() => new(Characters().Lead);

    static DialogueBook Book(params string[] ids)
    {
        var book = new DialogueBook();
        book.Load("{" + string.Join(",", ids.Select(id => $"\"{id}\": [\"...\"]")) + "}", "test");
        return book;
    }

    [Fact]
    public void Connected_maps_with_known_dialogue_have_no_problems()
    {
        var a = Map("a", """[ { "at": [3, 0], "to": "b", "spawn": "start" } ]""", """[ { "kind": "sign", "id": "s", "at": [0, 0], "dialogue": "read", "repeat": "reread" } ]""");
        var b = Map("b", """[ { "at": [0, 0], "to": "a", "spawn": "start" } ]""");

        Assert.Empty(WorldCheck.Problems(new GameContent { Maps = [a, b], Dialogue = Book("read", "reread"), Characters = Characters(), Enemies = Enemies(), Techs = new TechBook() }));
    }

    [Fact]
    public void Reports_missing_maps_spawns_dialogue_and_duplicate_ids()
    {
        var a = Map("a", """[ { "at": [3, 0], "to": "nowhere", "spawn": "start" }, { "at": [3, 1], "to": "b", "spawn": "back" } ]""",
            """[ { "kind": "npc", "id": "n", "at": [0, 0], "dialogue": "hi", "repeat": "missing" } ]""");
        var b = Map("b");

        var problems = WorldCheck.Problems(new GameContent { Maps = [a, b, Map("b")], Dialogue = Book("hi"), Characters = Characters(), Enemies = Enemies(), Techs = new TechBook() });

        Assert.Contains(problems, p => p.Contains("'nowhere', which doesn't exist"));
        Assert.Contains(problems, p => p.Contains("spawn 'back'"));
        Assert.Contains(problems, p => p.Contains("dialogue 'missing'"));
        Assert.Contains(problems, p => p.Contains("Two maps are called 'b'"));
    }

    [Fact]
    public void An_entity_says_its_repeat_line_once_used()
    {
        var npc = new MapEntity(EntityKind.Npc, "hollis", new(0, 0), "intro", "again", null);
        var flags = new WorldFlags();

        var first = EntityInteraction.Resolve("town", npc, flags, NewParty());
        Assert.Equal(new InteractionResult("intro", "talked:town/hollis"), first);

        flags.Set(first.Flag);
        Assert.Equal("again", EntityInteraction.Resolve("town", npc, flags, NewParty()).Dialogue);
    }

    [Fact]
    public void Without_a_repeat_an_entity_says_the_same_thing_and_chests_use_their_own_flag()
    {
        var chest = new MapEntity(EntityKind.Chest, "c", new(0, 0), "found", null, null);
        var flags = new WorldFlags();
        flags.Set("opened:town/c");

        Assert.Equal(new InteractionResult("found", "opened:town/c"), EntityInteraction.Resolve("town", chest, flags, NewParty()));
    }

    [Fact]
    public void A_joining_npc_joins_once_then_leaves_the_map()
    {
        var npc = new MapEntity(EntityKind.Npc, "pete", new(0, 0), "intro", null, "lumberjack", Joins: "pete");
        var characters = Characters();
        var party = new PartyRoster(characters.Lead);

        Assert.True(EntityInteraction.IsPresent(npc, party, new WorldFlags()));
        Assert.Equal("pete", EntityInteraction.Resolve("woods", npc, new WorldFlags(), party).Joins);

        party.Join(characters["pete"]);
        Assert.False(EntityInteraction.IsPresent(npc, party, new WorldFlags()));
        Assert.Null(EntityInteraction.Resolve("woods", npc, new WorldFlags(), party).Joins);
    }

    [Fact]
    public void Reports_joins_that_are_unknown_or_the_lead()
    {
        var a = Map("a", entities: """
            [ { "kind": "npc", "id": "x", "at": [0, 0], "dialogue": "hi", "joins": "nobody" },
              { "kind": "npc", "id": "y", "at": [1, 0], "dialogue": "hi", "joins": "lead" } ]
            """);

        var problems = WorldCheck.Problems(new GameContent { Maps = [a], Dialogue = Book("hi"), Characters = Characters(), Enemies = Enemies(), Techs = new TechBook() });

        Assert.Contains(problems, p => p.Contains("'nobody', which isn't a character"));
        Assert.Contains(problems, p => p.Contains("joins as the lead"));
    }

    [Fact]
    public void Reports_unknown_enemies_and_camps_rest_the_party()
    {
        var a = MapLayout.Parse("""
            { "id": "a", "rows": ["...."], "spawns": { "start": [0, 0] },
              "entities": [ { "kind": "camp", "id": "fire", "at": [3, 0], "dialogue": "hi" } ],
              "enemies": [ { "kind": "jackalope", "at": [1, 0] }, { "kind": "dragon", "at": [2, 0] } ] }
            """);

        var problems = WorldCheck.Problems(new GameContent { Maps = [a], Dialogue = Book("hi"), Characters = Characters(), Enemies = Enemies(), Techs = new TechBook() });

        Assert.Equal(2, a.Enemies.Count);
        Assert.Single(problems);
        Assert.Contains("'dragon'", problems[0]);
        Assert.True(EntityInteraction.Resolve("a", a.Entities[0], new WorldFlags(), NewParty()).Rests);
    }

    [Fact]
    public void Reports_techs_that_are_missing_or_not_theirs()
    {
        var techs = new TechBook();
        techs.Load("""
            { "chop": { "name": "C", "text": "t", "users": ["pete"], "cost": 1, "cooldown": 1, "effect": "damage", "area": "around",
                        "power": 1, "reach": 9, "windUp": 0, "active": 0.1, "recover": 0 },
              "zap": { "name": "Z", "text": "t", "users": ["nobody"], "cost": 1, "cooldown": 1, "effect": "damage", "area": "around",
                       "power": 1, "reach": 9, "windUp": 0, "active": 0.1, "recover": 0 } }
            """, "test");
        var characters = new CharacterBook();
        characters.Load("""
            { "lead": { "name": "W", "look": "lead", "hp": 1, "energy": 1, "attack": 1, "defense": 1, "techs": ["chop", "nope"] } }
            """, "test");

        var problems = WorldCheck.Problems(new GameContent { Maps = [], Dialogue = Book(), Characters = characters, Enemies = Enemies(), Techs = techs });

        Assert.Contains(problems, p => p.Contains("'nope', which doesn't exist"));
        Assert.Contains(problems, p => p.Contains("'chop', which isn't one of theirs"));
        Assert.Contains(problems, p => p.Contains("'nobody', which isn't a character"));
    }

    [Fact]
    public void Solid_tiles_block_inside_their_own_cell()
    {
        foreach (var kind in Enum.GetValues<TileKind>())
        {
            if (TileKinds.Blocker(kind) is not { } box) continue;
            Assert.True(box.Left >= 0 && box.Top >= 0 && box.Right <= TileKinds.Size && box.Bottom <= TileKinds.Size, $"{kind} blocks outside its tile.");
            Assert.True(box.Left < box.Right && box.Top < box.Bottom, $"{kind} has an empty blocker.");
        }
    }

    /// <summary>The maps, dialogue, characters, enemies and techs the game actually ships with load and agree with each other.</summary>
    [Fact]
    public void Shipped_game_data_is_consistent()
    {
        var data = Path.Combine(RepoRoot(), "game", "data");
        var book = new DialogueBook();
        foreach (var file in Directory.GetFiles(Path.Combine(data, "dialogue"), "*.json"))
            book.Load(File.ReadAllText(file), Path.GetFileName(file));
        var maps = Directory.GetFiles(Path.Combine(data, "maps"), "*.json").Select(f => MapLayout.Parse(File.ReadAllText(f))).ToList();
        var characters = new CharacterBook();
        characters.Load(File.ReadAllText(Path.Combine(data, "characters.json")), "characters.json");
        var enemies = new EnemyBook();
        enemies.Load(File.ReadAllText(Path.Combine(data, "enemies.json")), "enemies.json");
        var techs = new TechBook();
        techs.Load(File.ReadAllText(Path.Combine(data, "techs.json")), "techs.json");
        var quests = new QuestBook();
        quests.Load(File.ReadAllText(Path.Combine(data, "quests.json")), "quests.json");
        var legends = new LegendBook();
        legends.Load(File.ReadAllText(Path.Combine(data, "legends.json")), "legends.json");
        var items = new ItemBook();
        items.Load(File.ReadAllText(Path.Combine(data, "items.json")), "items.json");
        var shops = new ShopBook();
        shops.Load(File.ReadAllText(Path.Combine(data, "shops.json")), "shops.json");
        var world = new WorldAtlas();
        world.Load(File.ReadAllText(Path.Combine(data, "world.json")), "world.json");
        var notebook = new Story.Notebook();
        notebook.Load(File.ReadAllText(Path.Combine(data, "notebook.json")), "notebook.json");
        var acts = new Story.ActBook();
        acts.Load(File.ReadAllText(Path.Combine(data, "acts.json")), "acts.json");
        var pieces = new Story.SetPieceBook();
        pieces.Load(File.ReadAllText(Path.Combine(data, "setpieces.json")), "setpieces.json");
        var tellings = new Story.TellingBook();
        tellings.Load(File.ReadAllText(Path.Combine(data, "tellings.json")), "tellings.json");

        Assert.NotEmpty(maps);
        Assert.Empty(WorldCheck.Problems(new GameContent
        {
            Maps = maps, Dialogue = book, Characters = characters, Enemies = enemies, Techs = techs, Quests = quests, Legends = legends,
            Items = items, Shops = shops, World = world, Notebook = notebook, Acts = acts, SetPieces = pieces, Tellings = tellings,
        }));
    }

    internal static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "game", "project.godot"))) return dir.FullName;
        }
        throw new DirectoryNotFoundException("Couldn't find the repo root above the test assembly.");
    }
}
