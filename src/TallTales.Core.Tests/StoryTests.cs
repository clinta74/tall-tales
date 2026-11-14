using TallTales.Core.Dialogue;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Save;
using TallTales.Core.Story;

namespace TallTales.Core.Tests;

public class StoryTests
{
    [Fact]
    public void A_line_can_end_in_choices_that_set_flags_and_carry_on()
    {
        var book = new DialogueBook();
        book.Load("""
            {
              "telling": [
                "How do you tell it?",
                { "speaker": "{lead}", "text": "Well...", "choices": [
                  { "text": "Plainly.", "sets": "told:grady/plain", "then": "plain" },
                  { "text": "Taller!", "sets": "told:grady/taller" } ] }
              ],
              "plain": [ "So you told it plain." ]
            }
            """, "test");

        var line = book["telling"][1];
        Assert.Equal(2, line.Choices!.Count);
        Assert.Equal(new DialogueChoice("Plainly.", "told:grady/plain", "plain"), line.Choices[0]);
        Assert.Null(line.Choices[1].Then);
        Assert.Null(book["telling"][0].Choices);
        Assert.Equal([("telling", "plain")], book.Followers);
    }

    [Fact]
    public void Choices_need_two_answers_with_text()
    {
        Assert.Throws<FormatException>(() => new DialogueBook().Load("""{ "x": [ { "text": "?", "choices": [ { "text": "only" } ] } ] }""", "t"));
        Assert.Throws<FormatException>(() => new DialogueBook().Load("""{ "x": [ { "text": "?", "choices": [ { "sets": "a" }, { "text": "b" } ] } ] }""", "t"));
    }

    const string Room = """
        {
          "id": "room", "rows": [ "XXXX", "XWWX", "X_BX", "X__X" ],
          "spawns": { "in": [1, 3] },
          "scenes": [ { "dialogue": "arrive", "flag": "seen_room" }, { "dialogue": "later", "flag": "seen_later", "after": "act2" } ],
          "entities": [ { "kind": "thing", "id": "notebook", "at": [2, 3], "look": "notebook_table", "dialogue": "read" } ]
        }
        """;

    [Fact]
    public void Maps_have_arrival_scenes_things_and_furniture()
    {
        var map = MapLayout.Parse(Room);

        Assert.Equal([new MapScene("arrive", "seen_room"), new MapScene("later", "seen_later", "act2")], map.Scenes);
        var thing = Assert.Single(map.Entities);
        Assert.Equal((EntityKind.Thing, "notebook_table"), (thing.Kind, thing.Look));
        Assert.Equal(new TileLegend.Cell(TileKind.Void, null), map.CellAt(new(0, 0)));
        Assert.Equal(new TileLegend.Cell(TileKind.Floor, TileKind.Bed), map.CellAt(new(2, 2)));
        Assert.False(map.IsWalkable(new(2, 2)));
        Assert.False(map.IsWalkable(new(0, 3)));
    }

    [Fact]
    public void A_thing_needs_a_look_and_scenes_need_their_dialogue()
    {
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Room.Replace("\"look\": \"notebook_table\", ", "")));

        var problems = WorldCheck.Problems(new GameContent { Maps = [MapLayout.Parse(Room)], Dialogue = new DialogueBook() });
        Assert.Contains(problems, p => p.Contains("scene with dialogue 'arrive'"));
        Assert.Contains(problems, p => p.Contains("uses dialogue 'read'"));
    }

    [Fact]
    public void Notebook_pages_appear_by_flag_and_fill_in_the_truth_later()
    {
        var notebook = new Notebook();
        notebook.Load("""
            [
              { "id": "crossroads", "title": "The Crossroads", "gran": ["Every road meets here."], "truth": ["Not every road. Most."],
                "shows": "has_notebook", "found": "talked:tutorial_town/sign_east" },
              { "id": "jackalopes", "title": "The Night the Jackalopes Ate the Fourth of July", "gran": ["They ate the fireworks."],
                "truth": ["There are scorch marks."], "shows": "met:jackalope", "found": "saw:scorch" }
            ]
            """, "test");
        var flags = new WorldFlags();

        Assert.Empty(notebook.Pages(flags));
        flags.Set("has_notebook");
        var page = Assert.Single(notebook.Pages(flags));
        Assert.False(page.TruthFound);
        flags.Set("talked:tutorial_town/sign_east");
        flags.Set("met:jackalope");
        Assert.Equal([true, false], notebook.Pages(flags).Select(p => p.TruthFound));
        Assert.Throws<FormatException>(() => new Notebook().Load("""[ { "id": "x", "title": "X", "gran": [], "truth": ["t"], "shows": "a", "found": "b" } ]""", "t"));
    }

    [Fact]
    public void Acts_open_a_new_game_or_on_a_flag()
    {
        var acts = new ActBook();
        acts.Load("""
            [ { "id": "act1", "number": "I", "title": "Gran's Trail", "dialogue": "act1_card" },
              { "id": "act2", "number": "II", "title": "The Woods and the Rails", "start": "act1_done", "dialogue": "act2_card" } ]
            """, "test");

        Assert.Equal("act1", acts.Opening!.Id);
        Assert.Equal("act2", acts.OpenedBy("act1_done")!.Id);
        Assert.Null(acts.OpenedBy("something_else"));
        Assert.Throws<FormatException>(() => new ActBook().Load("""
            [ { "id": "a", "number": "I", "title": "A", "dialogue": "d" }, { "id": "b", "number": "II", "title": "B", "dialogue": "d" } ]
            """, "t"));
        var problems = WorldCheck.Problems(new GameContent { Acts = acts });
        Assert.Contains(problems, p => p.Contains("'act1_card'"));
    }

    [Fact]
    public void The_leads_new_name_is_kept_in_the_book_and_the_save()
    {
        var characters = new CharacterBook();
        characters.Load("""{ "lead": { "name": "Wren", "look": "lead", "hp": 100, "energy": 20, "attack": 10, "defense": 5 } }""", "test");
        var party = new PartyRoster(characters.Lead);

        characters.Rename(CharacterBook.LeadId, "Junebug");
        party["lead"].Rename("Junebug");
        Assert.Equal("Junebug", characters.Lead.Name);

        var save = SaveGame.Read(SaveGame.Write(SaveGame.Capture(party, new Inventory(), new WorldFlags(), new LegendGauge()) with { Map = "room" }));
        Assert.Equal("Junebug", save.LeadName);
        var fresh = new CharacterBook();
        fresh.Load("""{ "lead": { "name": "Wren", "look": "lead", "hp": 100, "energy": 20, "attack": 10, "defense": 5 } }""", "test");
        Assert.Equal("Junebug", SaveGame.RestoreParty(save, fresh, new ItemBook())["lead"].Def.Name);
    }

    [Fact]
    public void An_entity_can_set_a_flag_after_its_first_conversation()
    {
        var map = MapLayout.Parse(Room.Replace("\"dialogue\": \"read\"", "\"dialogue\": \"read\", \"repeat\": \"again\", \"sets\": \"has_notebook\""));
        var entity = map.Entities[0];
        var flags = new WorldFlags();
        var party = new PartyRoster(new CharacterDef("lead", "Wren", "lead", 1, 1));

        Assert.Equal("has_notebook", EntityInteraction.Resolve("room", entity, flags, party).Sets);
        flags.Set(EntityInteraction.FlagFor("room", entity));
        var again = EntityInteraction.Resolve("room", entity, flags, party);
        Assert.Equal(("again", null), (again.Dialogue, again.Sets));
    }
}
