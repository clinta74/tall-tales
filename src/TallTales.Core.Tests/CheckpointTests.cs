using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Save;

namespace TallTales.Core.Tests;

public class CheckpointTests
{
    static readonly GameContent Content = WorldTests.Shipped();

    static (SaveData Save, WorldFlags Flags) Start(string id, int? level = null, IReadOnlyList<string>? field = null)
    {
        var save = Content.Checkpoints.Build(Content.Checkpoints[id], Content, level, field);
        return (save, SaveGame.RestoreFlags(save));
    }

    [Fact]
    public void Every_checkpoint_builds_a_save_the_game_can_read_back()
    {
        Assert.NotEmpty(Content.Checkpoints.All);
        foreach (var point in Content.Checkpoints.All)
        {
            var save = Content.Checkpoints.Build(point, Content);
            var read = SaveGame.Read(SaveGame.Write(save));
            var party = SaveGame.RestoreParty(read, Content.Characters, Content.Items);
            Assert.Equal(point.At.Map, read.Map);
            Assert.Equal(1 + point.Party.Count, party.Roster.Count);
            Assert.All(party.Roster, m => Assert.Equal(m.MaxHp, m.Hp));
            Assert.Equal(Math.Min(PartyRoster.ActiveSize, 1 + point.Party.Count), party.Active.Count);
            // The quest it's up to is under way, at that stage, and the one before it is done.
            var log = new QuestLog(Content.Quests);
            var flags = SaveGame.RestoreFlags(read);
            Assert.False(log.IsComplete(point.Quest, flags), point.Id);
            Assert.True(flags.Has(Content.Quests[point.Quest].StartFlag), point.Id);
            var before = Content.Checkpoints.Story.TakeWhile(q => q != point.Quest).LastOrDefault();
            if (before is not null) Assert.True(log.IsComplete(before, flags), $"{point.Id}: {before} not done");
        }
    }

    [Fact]
    public void The_last_fight_starts_with_everything_before_it_done()
    {
        var (save, flags) = Start("quill");
        Assert.True(flags.Has("defeated:the_press"));
        Assert.True(flags.Has("joined:gran"));
        Assert.True(flags.Has("unpinned:frontier"));
        Assert.False(flags.Has("defeated:quill"));
        // What earlier flags imply: Gran's notebook picked up, the legends' grounds walked.
        Assert.True(flags.Has("has_notebook"));
        Assert.True(flags.Has("seed_road_done"));
        var party = SaveGame.RestoreParty(save, Content.Characters, Content.Items);
        var lead = party.Roster.First(m => m.Def.IsLead);
        Assert.Equal(Content.Checkpoints.Kits["coast"].Level, lead.Level);
        Assert.Contains("fog_bank", lead.Learned);
        Assert.Contains("hinged_mast", party.Roster.First(m => m.Id == "mike").Learned);
        Assert.NotEmpty(lead.Gear);
        Assert.Contains("gran", party.Active.Select(m => m.Id));

        var (_, after) = Start("hidebehind");
        Assert.True(after.Has("defeated:quill"));
        Assert.False(after.Has("defeated:hidebehind"));
        Assert.True(after.Has("seen:quills_office"));
        Assert.False(after.Has("seen:hall_stacks"));
        // The ending: the Stacks are past, so their "something's behind you" doesn't play again.
        var (_, ending) = Start("finale");
        Assert.True(ending.Has("seen:hall_stacks"));
    }

    [Fact]
    public void A_checkpoint_can_be_tried_at_another_level_with_others_on_the_field()
    {
        var (save, _) = Start("act2", level: 15, field: ["pete", "sue"]);
        var party = SaveGame.RestoreParty(save, Content.Characters, Content.Items);
        Assert.All(party.Roster, m => Assert.Equal(15, m.Level));
        Assert.Equal(["lead", "pete", "sue"], party.Active.Select(m => m.Id).ToArray());
        // Starting Act II: the trail's done and Paul's tale only just begun.
        var (_, flags) = Start("act2");
        Assert.True(flags.Has("road_cleared"));
        Assert.False(flags.Has("babe_home"));
    }
}
