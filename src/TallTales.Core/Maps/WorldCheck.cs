using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Party;
using TallTales.Core.Techs;

namespace TallTales.Core.Maps;

/// <summary>
/// Checks that maps and dialogue agree with each other: every exit lands on a real map and spawn,
/// every conversation an entity names exists, everyone who joins the party is a real character, and
/// every enemy is a known kind, and every tech a character knows exists and is theirs to use. <see cref="MapLayout.Parse"/> checks each map on
/// its own; this checks what only shows up with all of them loaded.
/// </summary>
public static class WorldCheck
{
    public static IReadOnlyList<string> Problems(IReadOnlyCollection<MapLayout> maps, DialogueBook dialogue, CharacterBook characters, EnemyBook enemies, TechBook techs)
    {
        var problems = new List<string>();
        var byId = new Dictionary<string, MapLayout>();
        foreach (var map in maps)
        {
            if (!byId.TryAdd(map.Id, map)) problems.Add($"Two maps are called '{map.Id}'.");
        }

        foreach (var character in characters.All)
        {
            foreach (var id in character.Techs)
            {
                if (!techs.Contains(id)) problems.Add($"Character '{character.Id}' knows tech '{id}', which doesn't exist.");
                else if (techs[id].IsCombo) problems.Add($"Character '{character.Id}' lists combo tech '{id}'; combos are found from their users.");
                else if (!techs[id].UsedBy(character.Id)) problems.Add($"Character '{character.Id}' knows tech '{id}', which isn't one of theirs.");
            }
        }
        foreach (var tech in techs.All)
        {
            foreach (var user in tech.Users.Where(u => !characters.Contains(u)))
                problems.Add($"Tech '{tech.Id}' is used by '{user}', which isn't a character.");
        }

        foreach (var map in maps)
        {
            foreach (var exit in map.Exits)
            {
                if (!byId.TryGetValue(exit.ToMap, out var target))
                    problems.Add($"Map '{map.Id}' has an exit to '{exit.ToMap}', which doesn't exist.");
                else if (!target.Spawns.ContainsKey(exit.ToSpawn))
                    problems.Add($"Map '{map.Id}' has an exit to '{exit.ToMap}' spawn '{exit.ToSpawn}', which '{exit.ToMap}' doesn't have.");
            }

            foreach (var enemy in map.Enemies)
            {
                if (!enemies.Contains(enemy.Kind))
                    problems.Add($"Map '{map.Id}' has an enemy '{enemy.Kind}' at ({enemy.At.X}, {enemy.At.Y}), which isn't a kind of enemy.");
            }

            foreach (var entity in map.Entities)
            {
                foreach (var id in new[] { entity.Dialogue, entity.Repeat, entity.AfterJoin })
                {
                    if (id is not null && !dialogue.Contains(id))
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' uses dialogue '{id}', which doesn't exist.");
                }
                if (entity.Joins is { } joins)
                {
                    if (!characters.Contains(joins))
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' joins as '{joins}', which isn't a character.");
                    else if (characters[joins].IsLead)
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' joins as the lead, who is always in the party.");
                }
            }
        }
        return problems;
    }
}
