using TallTales.Core.Tactics;

namespace TallTales.Core.Party;

/// <summary>One character's running state in the party.</summary>
public sealed class PartyMemberState(CharacterDef def)
{
    public CharacterDef Def { get; } = def;
    public string Id => Def.Id;

    int hp = def.MaxHp;
    int energy = def.MaxEnergy;

    public int Hp
    {
        get => hp;
        set => hp = Math.Clamp(value, 0, Def.MaxHp);
    }

    public int Energy
    {
        get => energy;
        set => energy = Math.Clamp(value, 0, Def.MaxEnergy);
    }

    public bool IsKnockedOut => hp == 0;

    /// <summary>How they fight when the player isn't steering them.</summary>
    public TacticsSettings Tactics { get; } = new();

    readonly List<string> learned = new();

    /// <summary>Every tech they know: their own, then any taught along the way.</summary>
    public IReadOnlyList<string> Techs => Def.Techs.Concat(learned).ToList();

    /// <summary>Teaches a tech.</summary>
    /// <returns>Whether it was new to them.</returns>
    public bool Learn(string techId)
    {
        if (Techs.Contains(techId)) return false;
        learned.Add(techId);
        return true;
    }

    readonly Dictionary<string, float> cooldowns = new();
    float regen;

    /// <summary>Seconds until a tech can be used again; 0 when ready.</summary>
    public float CooldownLeft(string techId) => cooldowns.GetValueOrDefault(techId);

    public void StartCooldown(string techId, float seconds) => cooldowns[techId] = seconds;

    /// <summary>Counts cooldowns down and lets energy trickle back (not while knocked out).</summary>
    public void Tick(float delta, float energyPerSecond)
    {
        foreach (var id in cooldowns.Keys.ToList()) cooldowns[id] = Math.Max(0, cooldowns[id] - delta);
        if (IsKnockedOut) return;
        regen += energyPerSecond * delta;
        var whole = (int)regen;
        if (whole == 0) return;
        regen -= whole;
        Energy += whole;
    }

    /// <summary>Back to full HP and energy, getting up if knocked out.</summary>
    public void Restore()
    {
        hp = Def.MaxHp;
        energy = Def.MaxEnergy;
        cooldowns.Clear();
    }

    /// <summary>Gets a knocked-out member back up with part of their HP.</summary>
    /// <returns>Whether they were down.</returns>
    public bool Revive(float fraction)
    {
        if (!IsKnockedOut) return false;
        Hp = Math.Max(1, (int)MathF.Ceiling(Def.MaxHp * fraction));
        return true;
    }
}

public enum JoinResult { Active, Reserve, AlreadyMember }

/// <summary>
/// Everyone who has joined, which of them are on the field, and which of those the player is
/// steering. The <b>leader</b> is whoever is being steered, which isn't always the lead character;
/// the others follow the leader. The lead character is always on the field.
/// </summary>
public sealed class PartyRoster
{
    public const int ActiveSize = 3;

    readonly List<PartyMemberState> roster = new();
    readonly List<PartyMemberState> active = new();

    public PartyRoster(CharacterDef lead)
    {
        if (!lead.IsLead) throw new ArgumentException($"'{lead.Id}' isn't the lead character.", nameof(lead));
        var member = new PartyMemberState(lead);
        roster.Add(member);
        active.Add(member);
    }

    /// <summary>Everyone who has joined, in joining order.</summary>
    public IReadOnlyList<PartyMemberState> Roster => roster;

    /// <summary>The members on the field, in party order.</summary>
    public IReadOnlyList<PartyMemberState> Active => active;

    public IEnumerable<PartyMemberState> Reserve => roster.Where(m => !active.Contains(m));

    /// <summary>Index into <see cref="Active"/> of the member being steered.</summary>
    public int LeaderIndex { get; private set; }

    public PartyMemberState Leader => active[LeaderIndex];

    /// <summary>
    /// The other active members in the order they line up behind the leader: whoever comes after
    /// the leader in party order first, wrapping round.
    /// </summary>
    public IReadOnlyList<PartyMemberState> Followers =>
        Enumerable.Range(1, active.Count - 1).Select(i => active[(LeaderIndex + i) % active.Count]).ToList();

    /// <summary>Everyone on the field is knocked out: the fight is lost.</summary>
    public bool IsWiped => active.All(m => m.IsKnockedOut);

    /// <summary>If the leader has been knocked out, hands control to the next member still standing.</summary>
    /// <returns>Whether the leader changed.</returns>
    public bool PassLeadIfDown() => Leader.IsKnockedOut && SwitchLeader(1);

    public bool Has(string id) => roster.Any(m => m.Id == id);

    public PartyMemberState this[string id] =>
        roster.FirstOrDefault(m => m.Id == id) ?? throw new KeyNotFoundException($"'{id}' isn't in the party.");

    /// <summary>Adds a character, onto the field if there's room and into reserve if not.</summary>
    public JoinResult Join(CharacterDef character)
    {
        if (Has(character.Id)) return JoinResult.AlreadyMember;
        var member = new PartyMemberState(character);
        roster.Add(member);
        if (active.Count >= ActiveSize) return JoinResult.Reserve;
        active.Add(member);
        return JoinResult.Active;
    }

    /// <summary>
    /// Hands control to the next (<paramref name="step"/> = 1) or previous (-1) active member,
    /// skipping anyone knocked out.
    /// </summary>
    /// <returns>Whether the leader changed.</returns>
    public bool SwitchLeader(int step)
    {
        if (step == 0) return false;
        var direction = Math.Sign(step);
        for (var i = 1; i < active.Count; i++)
        {
            var index = ((LeaderIndex + direction * i) % active.Count + active.Count) % active.Count;
            if (active[index].IsKnockedOut) continue;
            LeaderIndex = index;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Swaps an active member out for one in reserve. The new member takes the same place in line,
    /// and takes over steering if the one leaving was the leader. The lead character can't leave.
    /// </summary>
    public void Swap(string activeId, string reserveId)
    {
        var index = active.FindIndex(m => m.Id == activeId);
        if (index < 0) throw new InvalidOperationException($"'{activeId}' isn't on the field.");
        if (active[index].Def.IsLead) throw new InvalidOperationException("The lead character always stays on the field.");
        var incoming = Reserve.FirstOrDefault(m => m.Id == reserveId)
            ?? throw new InvalidOperationException($"'{reserveId}' isn't in reserve.");
        active[index] = incoming;
    }
}
