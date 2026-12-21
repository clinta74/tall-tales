namespace TallTales.Core.Maps;

/// <summary>
/// Checks that the game's data agrees with itself: every exit lands on a real map and spawn, every
/// conversation an entity names exists, everyone who joins the party is a real character, every
/// enemy is a known kind, every tech a character knows (or is taught by a quest) exists and is
/// theirs, and every legend's quest exists. <see cref="MapLayout.Parse"/> and the books check each
/// file on its own; this checks what only shows up with all of them loaded.
/// </summary>
public static class WorldCheck
{
    public static IReadOnlyList<string> Problems(GameContent content)
    {
        var (maps, dialogue, characters, enemies, techs) = (content.Maps, content.Dialogue, content.Characters, content.Enemies, content.Techs);
        var problems = new List<string>();
        problems.AddRange(content.Checkpoints.Problems(content));
        var byId = new Dictionary<string, MapLayout>();
        foreach (var map in maps)
        {
            if (!byId.TryAdd(map.Id, map)) problems.Add($"Two maps are called '{map.Id}'.");
        }

        void CheckTech(string who, string characterId, string id)
        {
            if (!techs.Contains(id)) problems.Add($"{who} '{id}', which doesn't exist.");
            else if (techs[id].IsCombo) problems.Add($"{who} combo tech '{id}'; combos are found from their users.");
            else if (!techs[id].UsedBy(characterId)) problems.Add($"{who} '{id}', which isn't one of theirs.");
        }

        foreach (var character in characters.All)
        {
            foreach (var id in character.Techs) CheckTech($"Character '{character.Id}' knows tech", character.Id, id);
        }
        foreach (var tech in techs.All)
        {
            foreach (var user in tech.Users.Where(u => !characters.Contains(u)))
                problems.Add($"Tech '{tech.Id}' is used by '{user}', which isn't a character.");
            foreach (var version in tech.Versions)
            {
                if (!techs.Contains(version)) problems.Add($"Tech '{tech.Id}' is told as '{version}', which doesn't exist.");
                else if (techs[version].IsCombo || techs[version].Versions.Count > 0)
                    problems.Add($"Tech '{tech.Id}' is told as '{version}', which has to be a plain tech of its own.");
                else if (!tech.Users.All(techs[version].UsedBy))
                    problems.Add($"Tech '{tech.Id}' is told as '{version}', which isn't its users'.");
            }
        }
        foreach (var quest in content.Quests.All)
        {
            foreach (var (characterId, taught) in quest.Rewards.Techs)
            {
                if (!characters.Contains(characterId)) problems.Add($"Quest '{quest.Id}' teaches '{characterId}', which isn't a character.");
                else foreach (var id in taught) CheckTech($"Quest '{quest.Id}' teaches '{characterId}' tech", characterId, id);
            }
        }
        var items = content.Items;
        void CheckItem(string who, string id)
        {
            if (!items.Contains(id)) problems.Add($"{who} '{id}', which isn't an item.");
        }
        foreach (var character in characters.All)
        {
            foreach (var id in character.Starts)
            {
                CheckItem($"Character '{character.Id}' starts with", id);
                if (items.Contains(id) && !items[id].CanEquip(character.Id))
                    problems.Add($"Character '{character.Id}' starts with '{id}', which they can't equip.");
            }
        }
        foreach (var enemy in enemies.All.Where(e => e.Drop is not null)) CheckItem($"Enemy '{enemy.Id}' drops", enemy.Drop!);
        foreach (var shop in content.Shops.All)
        {
            foreach (var id in shop.Items)
            {
                CheckItem($"Shop '{shop.Id}' sells", id);
                if (items.Contains(id) && items[id].Price <= 0) problems.Add($"Shop '{shop.Id}' sells '{id}', which has no price.");
            }
        }
        foreach (var item in items.All)
        {
            foreach (var user in item.Users.Where(u => !characters.Contains(u)))
                problems.Add($"Item '{item.Id}' is for '{user}', which isn't a character.");
        }

        foreach (var region in content.World.Regions)
        {
            if (region.EntryMap is { } entry)
            {
                if (!byId.TryGetValue(entry, out var map)) problems.Add($"Region '{region.Id}' is entered at map '{entry}', which doesn't exist.");
                else if (region.EntrySpawn is not { } spawn || !map.Spawns.ContainsKey(spawn))
                    problems.Add($"Region '{region.Id}' is entered at '{entry}' spawn '{region.EntrySpawn}', which '{entry}' doesn't have.");
            }
            foreach (var mapId in region.Maps.Where(m => !byId.ContainsKey(m)))
                problems.Add($"Region '{region.Id}' lists map '{mapId}', which doesn't exist.");
        }
        foreach (var (from, to) in content.World.Roads)
        {
            foreach (var end in new[] { from, to }.Where(r => !content.World.Contains(r)))
                problems.Add($"A road on the world map goes to '{end}', which isn't a region.");
        }

        foreach (var legend in content.Legends.All)
        {
            if (!content.Quests.Contains(legend.Quest)) problems.Add($"Legend '{legend.Id}' is earned by quest '{legend.Quest}', which doesn't exist.");
        }

        foreach (var map in maps)
        {
            foreach (var exit in map.Exits)
            {
                if (exit.ToWorld) continue;
                if (!byId.TryGetValue(exit.ToMap, out var target))
                    problems.Add($"Map '{map.Id}' has an exit to '{exit.ToMap}', which doesn't exist.");
                else if (!target.Spawns.ContainsKey(exit.ToSpawn))
                    problems.Add($"Map '{map.Id}' has an exit to '{exit.ToMap}' spawn '{exit.ToSpawn}', which '{exit.ToMap}' doesn't have.");
            }

            foreach (var enemy in map.Enemies)
            {
                foreach (var kind in enemy.Kinds.Where(k => !enemies.Contains(k)))
                    problems.Add($"Map '{map.Id}' has an enemy '{kind}' at ({enemy.At.X}, {enemy.At.Y}), which isn't a kind of enemy.");
                if (enemy.Dialogue is { } said && !dialogue.Contains(said))
                    problems.Add($"Map '{map.Id}' enemy '{enemy.Kind}' uses dialogue '{said}', which doesn't exist.");
            }

            foreach (var scene in map.Scenes.Where(sc => !dialogue.Contains(sc.Dialogue)))
                problems.Add($"Map '{map.Id}' has a scene with dialogue '{scene.Dialogue}', which doesn't exist.");

            foreach (var entity in map.Entities)
            {
                foreach (var id in new[] { entity.Dialogue, entity.Repeat, entity.AfterJoin }.Concat(entity.When.Select(w => w.Dialogue)))
                {
                    if (id is not null && !dialogue.Contains(id))
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' uses dialogue '{id}', which doesn't exist.");
                }
                if (entity.Gives is { } gives) CheckItem($"Map '{map.Id}' entity '{entity.Id}' gives", gives);
                if (entity.SwingWith is { } roper && !characters.Contains(roper))
                    problems.Add($"Map '{map.Id}' entity '{entity.Id}' swings with '{roper}', who isn't a character.");
                if (entity.Shop is { } shopId && !content.Shops.Contains(shopId))
                    problems.Add($"Map '{map.Id}' entity '{entity.Id}' keeps shop '{shopId}', which doesn't exist.");
                if (entity.Joins is { } joins)
                {
                    if (!characters.Contains(joins))
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' joins as '{joins}', which isn't a character.");
                    else if (characters[joins].IsLead)
                        problems.Add($"Map '{map.Id}' entity '{entity.Id}' joins as the lead, who is always in the party.");
                }
            }
        }
        foreach (var (from, to) in dialogue.Followers.Where(f => !dialogue.Contains(f.To)))
            problems.Add($"Dialogue '{from}' has a choice that carries on into '{to}', which doesn't exist.");
        void CheckSpot(string who, Story.MapSpot spot)
        {
            if (!byId.TryGetValue(spot.Map, out var map)) problems.Add($"{who} map '{spot.Map}', which doesn't exist.");
            else if (!map.Spawns.ContainsKey(spot.Spawn)) problems.Add($"{who} '{spot.Map}' spawn '{spot.Spawn}', which it doesn't have.");
        }
        foreach (var piece in content.SetPieces.All)
        {
            switch (piece)
            {
                case Story.FlashbackDef flashback:
                    CheckSpot($"Flashback '{piece.Id}' goes to", flashback.To);
                    CheckSpot($"Flashback '{piece.Id}' comes back to", flashback.Back);
                    foreach (var id in flashback.Party.Where(id => !characters.Contains(id)))
                        problems.Add($"Flashback '{piece.Id}' is played by '{id}', which isn't a character.");
                    if (characters.Contains(flashback.Party[0]) && !characters[flashback.Party[0]].CanLead)
                        problems.Add($"Flashback '{piece.Id}' is led by '{flashback.Party[0]}', who needs \"standIn\" to lead.");
                    break;
                case Story.RaceDef race:
                    CheckSpot($"Race '{piece.Id}' finishes at", race.To);
                    break;
                case Story.FlightDef flight:
                    CheckSpot($"Flight '{piece.Id}' lands at", flight.To);
                    break;
                case Story.TravelDef travel:
                    CheckSpot($"Set piece '{piece.Id}' goes to", travel.To);
                    break;
                case Story.ShowDef show:
                    foreach (var step in show.Steps.Where(s => s.Kind == Story.ShowStepKind.Say && !dialogue.Contains(s.Name!)))
                        problems.Add($"Scene '{piece.Id}' says '{step.Name}', which isn't a conversation.");
                    break;
            }
        }
        // Every deed is told somewhere: at a campfire (a conversation on a map) or along the Great Telling.
        var onMaps = maps.SelectMany(m => m.Entities).SelectMany(e => e.When.Select(w => w.Dialogue).Append(e.Dialogue)).ToHashSet();
        var followers = dialogue.Followers.ToLookup(f => f.From, f => f.To);
        var told = new HashSet<string>();
        var next = new Queue<string>(dialogue.Contains("great_telling") ? ["great_telling"] : []);
        while (next.TryDequeue(out var at))
            if (told.Add(at))
                foreach (var to in followers[at]) next.Enqueue(to);
        foreach (var deed in content.Tellings.All)
        {
            var id = $"telling_{deed.Id}";
            if (!dialogue.Contains(id))
                problems.Add($"Deed '{deed.Id}' has no telling conversation '{id}'.");
            else if (told.Count > 0 && !told.Contains(id) && !onMaps.Contains(id))
                problems.Add($"Deed '{deed.Id}' is never told: '{id}' isn't at a campfire or along the Great Telling.");
        }
        foreach (var act in content.Acts.All.Where(a => !dialogue.Contains(a.Dialogue)))
            problems.Add($"Act '{act.Id}' opens with dialogue '{act.Dialogue}', which doesn't exist.");
        // Once there's a cast, everyone who speaks has a voice (the lead and other "silent" ones aside).
        if (!content.Voices.IsEmpty)
            foreach (var unvoiced in content.Voices.Lines(dialogue).Where(l => l.Voice is null).GroupBy(l => l.Cast))
                problems.Add($"'{unvoiced.Key}' speaks (in '{unvoiced.First().Conversation}') but has no voice in voices.json.");
        return problems;
    }
}
