using TallTales.Core.Party;

namespace TallTales.Core.Tests;

public class PartyTests
{
    static CharacterDef Character(string id) => new(id, id.ToUpperInvariant(), id, 100, 20);

    static readonly CharacterDef Lead = Character(CharacterBook.LeadId);

    static PartyRoster PartyOf(params string[] companions)
    {
        var party = new PartyRoster(Lead);
        foreach (var id in companions) party.Join(Character(id));
        return party;
    }

    static string[] Ids(IEnumerable<PartyMemberState> members) => members.Select(m => m.Id).ToArray();

    [Fact]
    public void Starts_with_the_lead_steering()
    {
        var party = new PartyRoster(Lead);

        Assert.Equal(["lead"], Ids(party.Active));
        Assert.Equal("lead", party.Leader.Id);
        Assert.Empty(party.Followers);
    }

    [Fact]
    public void Must_start_with_the_lead_character()
    {
        Assert.Throws<ArgumentException>(() => new PartyRoster(Character("pete")));
    }

    [Fact]
    public void Late_joiners_catch_up_to_the_party()
    {
        var party = new PartyRoster(Lead);
        party.Roster[0].GainXp(500);
        var level = party.Leader.Level;
        Assert.True(level > 1);

        party.Join(Character("pete"));

        var pete = party["pete"];
        Assert.Equal(level, pete.Level);
        Assert.Equal((pete.MaxHp, pete.MaxEnergy), (pete.Hp, pete.Energy));
    }

    [Fact]
    public void Joiners_fill_the_field_then_go_to_reserve()
    {
        var party = new PartyRoster(Lead);

        Assert.Equal(JoinResult.Active, party.Join(Character("pete")));
        Assert.Equal(JoinResult.Active, party.Join(Character("sue")));
        Assert.Equal(JoinResult.Reserve, party.Join(Character("mike")));
        Assert.Equal(JoinResult.AlreadyMember, party.Join(Character("pete")));

        Assert.Equal(["lead", "pete", "sue"], Ids(party.Active));
        Assert.Equal(["mike"], Ids(party.Reserve));
        Assert.Equal(4, party.Roster.Count);
        Assert.True(party.Has("mike"));
    }

    [Fact]
    public void Switching_cycles_both_ways_and_followers_line_up_after_the_leader()
    {
        var party = PartyOf("pete", "sue");
        Assert.Equal(["pete", "sue"], Ids(party.Followers));

        Assert.True(party.SwitchLeader(1));
        Assert.Equal("pete", party.Leader.Id);
        Assert.Equal(["sue", "lead"], Ids(party.Followers));

        Assert.True(party.SwitchLeader(1));
        Assert.True(party.SwitchLeader(1));
        Assert.Equal("lead", party.Leader.Id);

        Assert.True(party.SwitchLeader(-1));
        Assert.Equal("sue", party.Leader.Id);
        Assert.Equal(["lead", "pete"], Ids(party.Followers));
    }

    [Fact]
    public void Switching_skips_anyone_knocked_out_and_fails_with_nobody_to_switch_to()
    {
        var party = PartyOf("pete", "sue");
        party["pete"].Hp = 0;

        Assert.True(party.SwitchLeader(1));
        Assert.Equal("sue", party.Leader.Id);

        party["lead"].Hp = 0;
        Assert.False(party.SwitchLeader(1));
        Assert.False(party.SwitchLeader(-1));
        Assert.Equal("sue", party.Leader.Id);

        Assert.False(new PartyRoster(Lead).SwitchLeader(1));
    }

    [Fact]
    public void Hp_and_energy_stay_in_range()
    {
        var member = new PartyMemberState(Lead);
        Assert.Equal(100, member.Hp);
        Assert.Equal(20, member.Energy);

        member.Hp = -5;
        member.Energy = 999;

        Assert.Equal(0, member.Hp);
        Assert.True(member.IsKnockedOut);
        Assert.Equal(20, member.Energy);
    }

    [Fact]
    public void Swapping_puts_a_reserve_member_in_the_same_place_and_keeps_the_lead_on_the_field()
    {
        var party = PartyOf("pete", "sue", "mike");
        party.SwitchLeader(1); // steering pete

        party.Swap("pete", "mike");

        Assert.Equal(["lead", "mike", "sue"], Ids(party.Active));
        Assert.Equal(["pete"], Ids(party.Reserve));
        Assert.Equal("mike", party.Leader.Id);
        Assert.Throws<InvalidOperationException>(() => party.Swap("lead", "pete"));
        Assert.Throws<InvalidOperationException>(() => party.Swap("sue", "sue"));
        Assert.Throws<InvalidOperationException>(() => party.Swap("pete", "sue"));
    }

    [Fact]
    public void Character_book_reads_characters_and_needs_a_lead()
    {
        var book = new CharacterBook();
        book.Load("""
            {
              // comment
              "lead": { "name": "Wren", "look": "lead", "hp": 120, "energy": 30, "attack": 12, "defense": 6 },
              "pete": { "name": "Cordwood Pete", "look": "lumberjack", "hp": 160, "energy": 20, "attack": 15, "defense": 8, "techs": ["timber"] },
            }
            """, "test");

        var pete = book["pete"];
        Assert.Equal(("Cordwood Pete", "lumberjack", 160, 20, 15, 8), (pete.Name, pete.Look, pete.MaxHp, pete.MaxEnergy, pete.Attack, pete.Defense));
        Assert.Equal(["timber"], pete.Techs);
        Assert.Empty(book.Lead.Techs);
        Assert.True(book.Lead.IsLead);
        Assert.False(book["pete"].IsLead);

        Assert.Throws<FormatException>(() => new CharacterBook().Load("""{ "pete": { "name": "P", "look": "l", "hp": 1, "energy": 1, "attack": 1, "defense": 1 } }""", "test"));
        Assert.Throws<FormatException>(() => new CharacterBook().Load("""{ "lead": { "name": "W", "look": "l", "hp": 0, "energy": 1, "attack": 1, "defense": 1 } }""", "test"));
        Assert.Throws<FormatException>(() => new CharacterBook().Load("""{ "lead": { "name": "W", "look": "l", "hp": 1, "energy": 1 } }""", "test"));
        Assert.Throws<FormatException>(() => new CharacterBook().Load("[", "test"));
    }
}
