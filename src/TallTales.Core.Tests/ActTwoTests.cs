using TallTales.Core.Combat;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Story;
using TallTales.Core.Techs;

namespace TallTales.Core.Tests;

public class ActTwoTests
{
    const string Town = """
        {
          "id": "town", "rows": [ "....", "....", "....", "...." ],
          "spawns": { "in": [0, 0] },
          "lighting": [ { "flag": "show_gone", "until": "letter_read", "ambient": "#405070" } ],
          "entities": [
            { "kind": "npc", "id": "polly", "at": [1, 1], "look": "polly_ann", "dialogue": "hello", "joins": "polly", "joinsAfter": "raced",
              "when": [ { "flag": "raced", "dialogue": "joining" } ] },
            { "kind": "thing", "id": "litter", "at": [2, 2], "look": "show_leavings", "dialogue": "litter", "showIf": "show_gone" }
          ]
        }
        """;

    [Fact]
    public void Night_falls_on_a_map_while_its_flag_holds()
    {
        var map = MapLayout.Parse(Town.Replace("\"spawns\"", "\"ambient\": \"#a0a0b0\", \"spawns\""));
        var flags = new WorldFlags();

        Assert.Equal("#a0a0b0", map.AmbientFor(flags));
        flags.Set("show_gone");
        Assert.Equal("#405070", map.AmbientFor(flags));
        flags.Set("letter_read");
        Assert.Equal("#a0a0b0", map.AmbientFor(flags));
        Assert.Null(MapLayout.Parse(Town).AmbientFor(flags));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Town.Replace("#405070", "dark")));
    }

    [Fact]
    public void Someone_can_wait_for_a_flag_before_joining_and_things_can_wait_to_appear()
    {
        var map = MapLayout.Parse(Town);
        var (polly, litter) = (map.Entities[0], map.Entities[1]);
        var party = new PartyRoster(new CharacterDef("lead", "Wren", "lead", 1, 1));
        var flags = new WorldFlags();

        var before = EntityInteraction.Resolve("town", polly, flags, party);
        Assert.Equal(("hello", null), (before.Dialogue, before.Joins));
        Assert.False(EntityInteraction.IsPresent(litter, party, flags));

        flags.Set("raced");
        var after = EntityInteraction.Resolve("town", polly, flags, party);
        Assert.Equal(("joining", "polly"), (after.Dialogue, after.Joins));

        flags.Set("show_gone");
        Assert.True(EntityInteraction.IsPresent(litter, party, flags));
        Assert.Throws<MapFormatException>(() => MapLayout.Parse(Town.Replace("\"joins\": \"polly\", ", "")));
    }

    [Fact]
    public void A_notebook_page_gathers_more_of_the_truth_as_it_is_found()
    {
        var notebook = new Notebook();
        notebook.Load("""
            [ { "id": "babe", "title": "Babe", "gran": ["I rode her across the lake."], "truth": ["Blue hair, high up."],
                "shows": "has_notebook", "found": "saw_hair",
                "more": [ { "found": "saw_pine", "truth": ["She fell off.", "Paul marked the spot."] } ] } ]
            """, "test");
        var flags = new WorldFlags();
        flags.Set("has_notebook");

        var page = Assert.Single(notebook.Pages(flags));
        Assert.False(page.TruthFound);

        flags.Set("saw_pine");
        page = notebook.Pages(flags)[0];
        Assert.Equal(["She fell off.", "Paul marked the spot."], page.Truth);
        Assert.False(page.Complete);

        flags.Set("saw_hair");
        page = notebook.Pages(flags)[0];
        Assert.Equal(["Blue hair, high up.", "She fell off.", "Paul marked the spot."], page.Truth);
        Assert.True(page.Complete);

        Assert.Throws<FormatException>(() => new Notebook().Load(
            """[ { "id": "x", "title": "X", "gran": ["g"], "truth": ["t"], "shows": "a", "found": "b", "more": [ { "truth": ["t"] } ] } ]""", "t"));
    }

    [Fact]
    public void Cracked_armour_halves_defense_and_hits_harder()
    {
        Assert.Equal(7, Damage.Cracked(14));
        Assert.Equal(0, Damage.Cracked(1));
        Assert.True(Damage.Calculate(20, 14, Damage.Cracked(14), 0.5) > Damage.Calculate(20, 14, 14, 0.5));
    }

    [Fact]
    public void A_tech_can_crack_armour_for_a_while()
    {
        var techs = new TechBook();
        techs.Load("""
            { "spike_drive": { "name": "Spike Drive", "text": "t", "users": ["polly"], "cost": 8, "cooldown": 4,
                "effect": "damage", "area": "front", "power": 16, "reach": 26, "width": 18, "breaks": 6,
                "windUp": 0.3, "active": 0.1, "recover": 0.3 } }
            """, "test");

        Assert.Equal(6, techs["spike_drive"].Breaks);
    }
}
