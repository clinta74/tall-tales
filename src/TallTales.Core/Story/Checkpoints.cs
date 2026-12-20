using System.Text.Json;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Save;

namespace TallTales.Core.Story;

/// <summary>What the party has by the end of a region: the level they'd be, what they wear, and the pack.</summary>
/// <param name="Gear">Character id → the items they wear (any they can't wear are left off).</param>
/// <param name="Items">The pack's supplies: item id → how many.</param>
public sealed record CheckpointKit(string Id, int Level, IReadOnlyDictionary<string, IReadOnlyList<string>> Gear,
    IReadOnlyDictionary<string, int> Items, int Money);

/// <summary>A starting point for play-testing: see <see cref="CheckpointBook"/>.</summary>
/// <param name="Kit">The region whose <see cref="CheckpointKit"/> the party has.</param>
/// <param name="UpTo">"quest": every quest before it done and it started; "quest/stage": its stages before that one done too.</param>
/// <param name="Party">Who's joined besides the lead; the first two are on the field with them.</param>
/// <param name="Flags">Any other flags to set.</param>
public sealed record CheckpointDef(string Id, string Name, string Kit, string UpTo, IReadOnlyList<string> Party, MapSpot At,
    IReadOnlyList<string> Flags)
{
    public string Quest => UpTo.Split('/')[0];
    public string? Stage => UpTo.Split('/') is [_, var stage] ? stage : null;
}

/// <summary>
/// Starting points for play-testing, loaded from <c>game/data/checkpoints.json</c>: the story done
/// up to a point, the party at the level and in the gear they'd have by then. <see cref="Build"/>
/// turns one into a save to start from.
/// </summary>
public sealed class CheckpointBook
{
    readonly List<string> story = [];
    readonly Dictionary<string, CheckpointKit> kits = new();
    readonly List<string> regions = [];
    readonly Dictionary<string, CheckpointDef> points = new();

    /// <summary>The quests in the order they're done.</summary>
    public IReadOnlyList<string> Story => story;

    /// <summary>The kits' regions, in the order they're played.</summary>
    public IReadOnlyList<string> Regions => regions;

    public IReadOnlyDictionary<string, CheckpointKit> Kits => kits;

    /// <summary>The checkpoints in the order they're listed (the order they come in the story).</summary>
    public IEnumerable<CheckpointDef> All => points.Values;

    public bool Contains(string id) => points.ContainsKey(id);

    public CheckpointDef this[string id] =>
        points.TryGetValue(id, out var p) ? p : throw new KeyNotFoundException($"No checkpoint called '{id}'.");

    sealed class FileDto
    {
        public List<string> Story { get; set; } = [];
        public Dictionary<string, KitDto> Kits { get; set; } = new();
        public Dictionary<string, PointDto> Checkpoints { get; set; } = new();
    }

    sealed class KitDto
    {
        public int Level { get; set; } = 1;
        public int Money { get; set; }
        public Dictionary<string, int> Items { get; set; } = new();
        public Dictionary<string, List<string>> Gear { get; set; } = new();
    }

    sealed class PointDto
    {
        public string Name { get; set; } = "";
        public string Kit { get; set; } = "";
        public string UpTo { get; set; } = "";
        public List<string> Party { get; set; } = [];
        public List<string> At { get; set; } = [];
        public List<string> Flags { get; set; } = [];
    }

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        FileDto file;
        try
        {
            file = JsonSerializer.Deserialize<FileDto>(json, new JsonSerializerOptions
            {
                ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, PropertyNameCaseInsensitive = true,
            }) ?? new FileDto();
        }
        catch (JsonException e)
        {
            throw new FormatException($"{source}: isn't valid checkpoints JSON: {e.Message}");
        }
        story.AddRange(file.Story);
        foreach (var (id, k) in file.Kits)
        {
            kits[id] = new CheckpointKit(id, k.Level, k.Gear.ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Value), k.Items, k.Money);
            regions.Add(id);
        }
        foreach (var (id, p) in file.Checkpoints)
        {
            if (p.At is not [var map, var spawn]) throw new FormatException($"{source}: checkpoint '{id}' needs \"at\": [map, spawn].");
            if (string.IsNullOrEmpty(p.UpTo)) throw new FormatException($"{source}: checkpoint '{id}' needs an \"upTo\".");
            points[id] = new CheckpointDef(id, p.Name.Length > 0 ? p.Name : id, p.Kit, p.UpTo, p.Party, new MapSpot(map, spawn), p.Flags);
        }
    }

    /// <summary>Whatever in the checkpoints doesn't agree with the rest of the game's data.</summary>
    public IEnumerable<string> Problems(GameContent content)
    {
        foreach (var q in story.Where(q => !content.Quests.Contains(q)))
            yield return $"Checkpoints: the story lists quest '{q}', which doesn't exist.";
        foreach (var q in content.Quests.All.Where(q => story.Count > 0 && !story.Contains(q.Id)))
            yield return $"Checkpoints: quest '{q.Id}' isn't in the story order.";
        foreach (var kit in kits.Values)
        {
            foreach (var (who, gear) in kit.Gear)
            {
                if (!content.Characters.Contains(who)) yield return $"Checkpoint kit '{kit.Id}' dresses '{who}', who isn't a character.";
                foreach (var item in gear)
                {
                    if (!content.Items.Contains(item)) yield return $"Checkpoint kit '{kit.Id}' gives '{who}' '{item}', which isn't an item.";
                    else if (!content.Items[item].IsGear || !content.Items[item].CanEquip(who))
                        yield return $"Checkpoint kit '{kit.Id}' gives '{who}' '{item}', which they can't wear.";
                }
            }
            foreach (var item in kit.Items.Keys.Where(i => !content.Items.Contains(i)))
                yield return $"Checkpoint kit '{kit.Id}' packs '{item}', which isn't an item.";
        }
        var maps = content.Maps.GroupBy(m => m.Id).ToDictionary(g => g.Key, g => g.First());
        foreach (var p in points.Values)
        {
            if (!kits.ContainsKey(p.Kit)) yield return $"Checkpoint '{p.Id}' has kit '{p.Kit}', which isn't one of the kits.";
            if (!content.Quests.Contains(p.Quest)) yield return $"Checkpoint '{p.Id}' is up to quest '{p.Quest}', which doesn't exist.";
            else if (p.Stage is { } stage && content.Quests[p.Quest].Stages.All(s => s.Id != stage))
                yield return $"Checkpoint '{p.Id}' is up to stage '{stage}', which quest '{p.Quest}' doesn't have.";
            foreach (var who in p.Party.Where(w => !content.Characters.Contains(w)))
                yield return $"Checkpoint '{p.Id}' has '{who}' in the party, who isn't a character.";
            if (!maps.TryGetValue(p.At.Map, out var map)) yield return $"Checkpoint '{p.Id}' starts on map '{p.At.Map}', which doesn't exist.";
            else if (!map.Spawns.ContainsKey(p.At.Spawn)) yield return $"Checkpoint '{p.Id}' starts at '{p.At.Spawn}', which map '{p.At.Map}' doesn't have.";
        }
    }

    /// <summary>
    /// The story flags a checkpoint stands on: every quest before its own done (started, and each
    /// stage finished), its own started with the stages before <see cref="CheckpointDef.Stage"/> done,
    /// whoever's in the party joined, and what all that implies: anyone talked to has set what they
    /// set, set pieces those flags start have played, the arrival scenes have been seen in regions
    /// before the kit's and on any map where someone's been talked to or something beaten, and a
    /// legend's deeds are done once they've been met at home.
    /// </summary>
    public WorldFlags FlagsFor(CheckpointDef point, GameContent content, IEnumerable<string> party)
    {
        var flags = new WorldFlags();
        foreach (var id in story.Where(content.Quests.Contains))
        {
            var quest = content.Quests[id];
            flags.Set(quest.StartFlag);
            var here = id == point.Quest;
            foreach (var stage in quest.Stages)
            {
                if (here && (point.Stage is null || stage.Id == point.Stage)) break;
                flags.Set(stage.DoneFlag);
            }
            if (here) break;
        }
        foreach (var who in party) flags.Set($"joined:{who}");
        foreach (var flag in point.Flags) flags.Set(flag);

        var earlier = regions.TakeWhile(r => r != point.Kit).ToHashSet();
        foreach (var region in content.World.Regions.Where(r => earlier.Contains(r.Id)))
            foreach (var map in content.Maps.Where(m => region.Maps.Contains(m.Id)))
                foreach (var scene in map.Scenes.Where(s => s.After is null || flags.Has(s.After)))
                    flags.Set(scene.Flag);

        for (var changed = true; changed;)
        {
            changed = false;
            void Set(string? flag)
            {
                if (flag is not null && flags.Set(flag)) changed = true;
            }

            foreach (var map in content.Maps)
            {
                foreach (var entity in map.Entities.Where(e => flags.Has(EntityInteraction.FlagFor(map.Id, e))))
                    Set(entity.Sets);
                // Anyone talked to or anything beaten here means the party's been here: its arrival scenes are past.
                if (map.Entities.Any(e => flags.Has(EntityInteraction.FlagFor(map.Id, e))) || map.Enemies.Any(e => e.Flag is { } f && flags.Has(f)))
                    foreach (var scene in map.Scenes.Where(s => s.After is null || flags.Has(s.After)))
                        Set(scene.Flag);
            }
            foreach (var piece in content.SetPieces.All)
            {
                switch (piece)
                {
                    case ShowDef show when flags.Has(show.On):
                        Set(show.Done);
                        foreach (var step in show.Steps.Where(s => s.Kind == ShowStepKind.Set)) Set(step.Name);
                        break;
                    case AllOfDef all when all.Of.All(flags.Has):
                        Set(all.Sets);
                        break;
                    case FlashbackDef flashback when flags.Has(flashback.On):
                        Set(flashback.Ends);
                        break;
                }
            }
            foreach (var flag in StoryUpgrades.Implied(flags).ToList()) Set(flag);
        }
        return flags;
    }

    /// <summary>
    /// A save to start a checkpoint from, with the party at <paramref name="level"/> (the kit's if
    /// null) and <paramref name="onField"/> on the field with the lead (the checkpoint's first two if
    /// null; anyone named who hasn't joined joins). It starts at the checkpoint's spawn, so the
    /// save's position is left at nothing.
    /// </summary>
    public SaveData Build(CheckpointDef point, GameContent content, int? level = null, IReadOnlyList<string>? onField = null)
    {
        var kit = kits[point.Kit];
        var party = point.Party.Concat(onField ?? []).Where(id => id != CharacterBook.LeadId && content.Characters.Contains(id)).Distinct().ToList();
        var flags = FlagsFor(point, content, party);
        var log = new QuestLog(content.Quests);

        var members = new List<PartyMemberState>();
        foreach (var id in party.Prepend(CharacterBook.LeadId))
        {
            var member = new PartyMemberState(content.Characters[id]);
            var gear = kit.Gear.GetValueOrDefault(id, []).Where(content.Items.Contains).Select(i => content.Items[i])
                .Where(i => i.IsGear && i.CanEquip(id));
            var taught = content.Quests.All.Where(q => log.IsComplete(q.Id, flags))
                .SelectMany(q => q.Rewards.Techs.GetValueOrDefault(id, []));
            member.Load(level ?? kit.Level, 0, gear, taught, int.MaxValue, int.MaxValue);
            members.Add(member);
        }
        var field = (onField ?? party).Where(party.Contains).Distinct().Take(PartyRoster.ActiveSize - 1).Prepend(CharacterBook.LeadId);
        var roster = new PartyRoster(members, field, 0);

        var pack = new Inventory { Money = kit.Money };
        foreach (var (item, count) in kit.Items.Where(i => content.Items.Contains(i.Key))) pack.Add(item, count);

        var map = content.Maps.FirstOrDefault(m => m.Id == point.At.Map);
        return SaveGame.Capture(roster, pack, flags, new LegendGauge()) with
        {
            SavedAt = DateTime.Now,
            Map = point.At.Map,
            Place = map?.Name ?? point.At.Map,
        };
    }
}
