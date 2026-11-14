namespace TallTales.Core.Quests;

/// <summary>
/// Named facts about the world that stay true once they happen: a chest opened, an NPC talked to,
/// a quest step finished. Quests and saves build on these, so a name should say what happened,
/// e.g. <c>talked:tutorial_town/hollis</c>.
/// </summary>
public sealed class WorldFlags
{
    readonly HashSet<string> set = new(StringComparer.Ordinal);

    public bool Has(string flag) => set.Contains(flag);

    /// <returns>Whether the flag was newly set.</returns>
    public bool Set(string flag) => set.Add(flag);

    /// <summary>Clears a flag, for the few that start something that can happen again (a race).</summary>
    public bool Clear(string flag) => set.Remove(flag);

    public IReadOnlyCollection<string> All => set;
}
