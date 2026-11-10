using TallTales.Core.Dialogue;
using TallTales.Core.Maps;
using TallTales.Core.Quests;

namespace TallTales.Core.Tests;

public class WorldTests
{
    static MapLayout Map(string id, string exits = "[]", string entities = "[]") => MapLayout.Parse($$"""
        { "id": "{{id}}", "rows": ["....", "...."], "spawns": { "start": [1, 1] }, "exits": {{exits}}, "entities": {{entities}} }
        """);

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

        Assert.Empty(WorldCheck.Problems([a, b], Book("read", "reread")));
    }

    [Fact]
    public void Reports_missing_maps_spawns_dialogue_and_duplicate_ids()
    {
        var a = Map("a", """[ { "at": [3, 0], "to": "nowhere", "spawn": "start" }, { "at": [3, 1], "to": "b", "spawn": "back" } ]""",
            """[ { "kind": "npc", "id": "n", "at": [0, 0], "dialogue": "hi", "repeat": "missing" } ]""");
        var b = Map("b");

        var problems = WorldCheck.Problems([a, b, Map("b")], Book("hi"));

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

        var first = EntityInteraction.Resolve("town", npc, flags);
        Assert.Equal(new InteractionResult("intro", "talked:town/hollis"), first);

        flags.Set(first.Flag);
        Assert.Equal("again", EntityInteraction.Resolve("town", npc, flags).Dialogue);
    }

    [Fact]
    public void Without_a_repeat_an_entity_says_the_same_thing_and_chests_use_their_own_flag()
    {
        var chest = new MapEntity(EntityKind.Chest, "c", new(0, 0), "found", null, null);
        var flags = new WorldFlags();
        flags.Set("opened:town/c");

        Assert.Equal(new InteractionResult("found", "opened:town/c"), EntityInteraction.Resolve("town", chest, flags));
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

    /// <summary>The maps and dialogue the game actually ships with load and agree with each other.</summary>
    [Fact]
    public void Shipped_game_data_is_consistent()
    {
        var data = Path.Combine(RepoRoot(), "game", "data");
        var book = new DialogueBook();
        foreach (var file in Directory.GetFiles(Path.Combine(data, "dialogue"), "*.json"))
            book.Load(File.ReadAllText(file), Path.GetFileName(file));
        var maps = Directory.GetFiles(Path.Combine(data, "maps"), "*.json").Select(f => MapLayout.Parse(File.ReadAllText(f))).ToList();

        Assert.NotEmpty(maps);
        Assert.Empty(WorldCheck.Problems(maps, book));
    }

    static string RepoRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "game", "project.godot"))) return dir.FullName;
        }
        throw new DirectoryNotFoundException("Couldn't find the repo root above the test assembly.");
    }
}
