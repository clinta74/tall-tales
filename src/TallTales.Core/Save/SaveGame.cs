using System.Text.Json;
using System.Text.Json.Serialization;
using TallTales.Core.Items;
using TallTales.Core.Legends;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Tactics;

namespace TallTales.Core.Save;

/// <summary>One party member as saved.</summary>
public sealed record MemberSave(
    string Id, int Level, int Xp, int Hp, int Energy,
    List<string> Learned, Dictionary<string, string> Gear, TacticsSave Tactics);

/// <summary>A member's tactics as saved, enum values by name so a save survives reordering.</summary>
public sealed record TacticsSave(string Aggression, string Target, bool HelpUp, string Retreat, string Heal, bool SaveForCombos);

/// <summary>
/// Everything needed to pick up where the player left off. Quest progress isn't stored: it comes
/// from <see cref="Flags"/>. Positions are in pixels on the saved map.
/// </summary>
public sealed record SaveData
{
    /// <summary>
    /// 2: the legends' deeds (Paul's Blue Snow, John Henry's cut, the six grounds). A save from before
    /// gets the deeds it's already past marked done on load (see <see cref="Story.StoryUpgrades"/>).
    /// </summary>
    public const int CurrentVersion = 2;

    public int Version { get; init; } = CurrentVersion;
    public DateTime SavedAt { get; init; }
    public double PlaySeconds { get; init; }

    public string Map { get; init; } = "";

    /// <summary>The map's display name, for the slot list.</summary>
    public string Place { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    public string Facing { get; init; } = "Down";

    public List<string> Flags { get; init; } = [];
    public List<MemberSave> Members { get; init; } = [];
    public List<string> Active { get; init; } = [];
    public int LeaderIndex { get; init; }
    public Dictionary<string, int> Items { get; init; } = new();
    public int Money { get; init; }
    public int Gauge { get; init; }

    /// <summary>What the player named the lead; empty for the default name.</summary>
    public string LeadName { get; init; } = "";
}

/// <summary>Turns the running game into a <see cref="SaveData"/> and back, and to and from JSON.</summary>
public static class SaveGame
{
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    public static string Write(SaveData save) => JsonSerializer.Serialize(save, Json);

    /// <exception cref="FormatException">Not a save this version of the game can read.</exception>
    public static SaveData Read(string json)
    {
        SaveData? save;
        try
        {
            save = JsonSerializer.Deserialize<SaveData>(json, Json);
        }
        catch (JsonException e)
        {
            throw new FormatException($"The save file is damaged: {e.Message}");
        }
        if (save is null) throw new FormatException("The save file is empty.");
        if (save.Version != SaveData.CurrentVersion) throw new FormatException($"The save is from version {save.Version}; this game reads version {SaveData.CurrentVersion}.");
        if (string.IsNullOrEmpty(save.Map) || save.Members.Count == 0 || save.Active.Count == 0)
            throw new FormatException("The save file is missing the map or the party.");
        return save;
    }

    /// <summary>Everything about the party, pack and world that a save holds; the caller fills in where they are.</summary>
    public static SaveData Capture(PartyRoster party, Inventory pack, WorldFlags flags, LegendGauge gauge) => new()
    {
        Flags = flags.All.Order().ToList(),
        Members = party.Roster.Select(m => new MemberSave(
            m.Id, m.Level, m.Xp, m.Hp, m.Energy, m.Learned.ToList(),
            m.Gear.ToDictionary(g => g.Key.ToString(), g => g.Value.Id),
            new TacticsSave(m.Tactics.Aggression.ToString(), m.Tactics.Target.ToString(), m.Tactics.HelpUpAllies,
                m.Tactics.Retreat.ToString(), m.Tactics.Heal.ToString(), m.Tactics.SaveForCombos))).ToList(),
        Active = party.Active.Select(m => m.Id).ToList(),
        LeaderIndex = party.LeaderIndex,
        Items = pack.Items.ToDictionary(i => i.Id, i => i.Count),
        Money = pack.Money,
        Gauge = gauge.Value,
        LeadName = party.Roster.First(m => m.Def.IsLead).Def.Name,
    };

    /// <summary>Rebuilds the party from a save. Things the game no longer has (a removed item, say) are skipped.</summary>
    public static PartyRoster RestoreParty(SaveData save, CharacterBook characters, ItemBook items)
    {
        var members = new List<PartyMemberState>();
        foreach (var saved in save.Members.Where(m => characters.Contains(m.Id)))
        {
            var member = new PartyMemberState(characters[saved.Id]);
            var gear = saved.Gear.Values.Where(items.Contains).Select(id => items[id]).Where(i => i.CanEquip(saved.Id));
            member.Load(saved.Level, saved.Xp, gear, saved.Learned, saved.Hp, saved.Energy);
            var t = member.Tactics;
            t.Aggression = Enum.TryParse<Aggression>(saved.Tactics.Aggression, out var a) ? a : t.Aggression;
            t.Target = Enum.TryParse<TargetPriority>(saved.Tactics.Target, out var p) ? p : t.Target;
            t.HelpUpAllies = saved.Tactics.HelpUp;
            t.Retreat = Enum.TryParse<RetreatAt>(saved.Tactics.Retreat, out var r) ? r : t.Retreat;
            t.Heal = Enum.TryParse<HealAt>(saved.Tactics.Heal, out var h) ? h : t.Heal;
            t.SaveForCombos = saved.Tactics.SaveForCombos;
            members.Add(member);
        }
        if (!members.Any(m => m.Def.IsLead)) members.Insert(0, new PartyMemberState(characters.Lead));
        if (save.LeadName is { Length: > 0 } name) members.First(m => m.Def.IsLead).Rename(name);
        var onField = save.Active.Where(id => members.Any(m => m.Id == id)).ToList();
        if (!onField.Contains(CharacterBook.LeadId)) onField.Insert(0, CharacterBook.LeadId);
        return new PartyRoster(members, onField, save.LeaderIndex);
    }

    public static Inventory RestorePack(SaveData save, ItemBook items)
    {
        var pack = new Inventory { Money = save.Money };
        foreach (var (id, count) in save.Items.Where(i => items.Contains(i.Key))) pack.Add(id, count);
        return pack;
    }

    public static WorldFlags RestoreFlags(SaveData save)
    {
        var flags = new WorldFlags();
        foreach (var flag in save.Flags) flags.Set(flag);
        if (save.Version < 2)
            foreach (var flag in Story.StoryUpgrades.Implied(flags).ToList()) flags.Set(flag);
        return flags;
    }
}
