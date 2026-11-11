using System.Text.Json;

namespace TallTales.Core.Quests;

/// <summary>One step of a quest, done once its world flag is set.</summary>
/// <param name="Goal">What the player is told to do, as shown in the quest log.</param>
public sealed record QuestStage(string Id, string Goal, string DoneFlag);

/// <summary>What finishing a quest gives.</summary>
/// <param name="Techs">Techs taught, by character id.</param>
public sealed record QuestRewards(IReadOnlyDictionary<string, IReadOnlyList<string>> Techs)
{
    public static readonly QuestRewards None = new(new Dictionary<string, IReadOnlyList<string>>());
}

/// <summary>
/// A quest: it starts once <see cref="StartFlag"/> is set, then each stage in turn is done when its
/// flag is set. Everything about where a quest stands comes from world flags, so it needs no state
/// of its own to save.
/// </summary>
public sealed record QuestDef(string Id, string Name, string StartFlag, IReadOnlyList<QuestStage> Stages, QuestRewards Rewards);

/// <summary>Every quest, loaded from <c>game/data/quests.json</c>: an object of id → quest.</summary>
public sealed class QuestBook
{
    readonly Dictionary<string, QuestDef> quests = new();

    public QuestDef this[string id] =>
        quests.TryGetValue(id, out var q) ? q : throw new KeyNotFoundException($"No quest called '{id}'.");

    public bool Contains(string id) => quests.ContainsKey(id);

    /// <summary>In file order, which is the order the quest log lists them.</summary>
    public IEnumerable<QuestDef> All => quests.Values;

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new FormatException($"{source}: isn't valid JSON: {e.Message}");
        }

        using (doc)
        {
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
                throw new FormatException($"{source}: quests file must be an object of id → quest.");
            foreach (var entry in doc.RootElement.EnumerateObject())
            {
                if (quests.ContainsKey(entry.Name)) throw new FormatException($"{source}: quest '{entry.Name}' is already defined.");
                quests[entry.Name] = Read(entry.Name, entry.Value, source);
            }
        }
    }

    static QuestDef Read(string id, JsonElement e, string source)
    {
        T Fail<T>(string what) => throw new FormatException($"{source}: quest '{id}' {what}.");
        string Text(JsonElement on, string name, string where) =>
            on.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
                ? s
                : Fail<string>($"needs a \"{name}\"{where}");

        if (e.ValueKind != JsonValueKind.Object) Fail<bool>("must be an object");
        if (!e.TryGetProperty("stages", out var stagesJson) || stagesJson.ValueKind != JsonValueKind.Array || stagesJson.GetArrayLength() == 0)
            Fail<bool>("needs a list of \"stages\"");

        var stages = stagesJson.EnumerateArray().Select((s, i) =>
            new QuestStage(Text(s, "id", $" on stage {i}"), Text(s, "goal", $" on stage {i}"), Text(s, "done", $" on stage {i}"))).ToList();
        if (stages.Select(s => s.Id).Distinct().Count() != stages.Count) Fail<bool>("has two stages with the same id");

        var techs = new Dictionary<string, IReadOnlyList<string>>();
        if (e.TryGetProperty("rewards", out var rewards) && rewards.TryGetProperty("techs", out var taught))
        {
            if (taught.ValueKind != JsonValueKind.Object) Fail<bool>("\"rewards.techs\" must be an object of character → techs");
            foreach (var who in taught.EnumerateObject())
            {
                if (who.Value.ValueKind != JsonValueKind.Array || who.Value.EnumerateArray().Any(t => t.ValueKind != JsonValueKind.String))
                    Fail<bool>($"\"rewards.techs.{who.Name}\" must be a list of tech ids");
                techs[who.Name] = who.Value.EnumerateArray().Select(t => t.GetString()!).ToList();
            }
        }

        return new QuestDef(id, Text(e, "name", ""), Text(e, "start", ""), stages, new QuestRewards(techs));
    }
}
