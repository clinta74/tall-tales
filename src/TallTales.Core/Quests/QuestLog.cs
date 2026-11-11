namespace TallTales.Core.Quests;

public enum QuestStatus { NotStarted, Active, Complete }

/// <summary>Where a quest stands.</summary>
/// <param name="Stage">How many stages are done; the current one is at this index while active.</param>
public readonly record struct QuestProgress(QuestStatus Status, int Stage);

public enum QuestEventKind { Started, Advanced, Completed }

/// <summary>Something that changed in the quest log since it was last checked.</summary>
public readonly record struct QuestEvent(QuestEventKind Kind, QuestDef Quest, QuestStage? Stage);

/// <summary>
/// Works out every quest's progress from world flags, and what changed since the last look, so the
/// game can announce new quests and finished stages and hand out rewards once.
/// </summary>
public sealed class QuestLog(QuestBook book)
{
    readonly Dictionary<string, QuestProgress> seen = new();

    public QuestBook Book { get; } = book;

    /// <summary>
    /// A quest's progress. Stages count only in order: a later stage's flag set early is counted
    /// once the stages before it are done.
    /// </summary>
    public static QuestProgress ProgressOf(QuestDef quest, WorldFlags flags)
    {
        if (!flags.Has(quest.StartFlag)) return new QuestProgress(QuestStatus.NotStarted, 0);
        var done = 0;
        while (done < quest.Stages.Count && flags.Has(quest.Stages[done].DoneFlag)) done++;
        return new QuestProgress(done == quest.Stages.Count ? QuestStatus.Complete : QuestStatus.Active, done);
    }

    public bool IsComplete(string questId, WorldFlags flags) => ProgressOf(Book[questId], flags).Status == QuestStatus.Complete;

    /// <summary>The current goal of an active quest; null otherwise.</summary>
    public static QuestStage? CurrentStage(QuestDef quest, WorldFlags flags) =>
        ProgressOf(quest, flags) is { Status: QuestStatus.Active, Stage: var i } ? quest.Stages[i] : null;

    /// <summary>
    /// What's changed since the last call (or since nothing, the first time; pass
    /// <paramref name="quietly"/> to take the current state as the starting point without events).
    /// </summary>
    public IReadOnlyList<QuestEvent> Update(WorldFlags flags, bool quietly = false)
    {
        var events = new List<QuestEvent>();
        foreach (var quest in Book.All)
        {
            var now = ProgressOf(quest, flags);
            var before = seen.GetValueOrDefault(quest.Id, new QuestProgress(QuestStatus.NotStarted, 0));
            seen[quest.Id] = now;
            if (quietly || now == before) continue;

            var current = now.Status == QuestStatus.Active ? quest.Stages[now.Stage] : null;
            var starting = before.Status == QuestStatus.NotStarted;
            // A quest can start with stages already done; it's announced at the stage it's really on.
            if (starting) events.Add(new QuestEvent(QuestEventKind.Started, quest, current));
            if (now.Status == QuestStatus.Complete) events.Add(new QuestEvent(QuestEventKind.Completed, quest, null));
            else if (!starting && now.Stage > before.Stage) events.Add(new QuestEvent(QuestEventKind.Advanced, quest, current));
        }
        return events;
    }
}
