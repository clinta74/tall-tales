using System.Text.Json;

namespace TallTales.Core.Dialogue;

/// <summary>One answer to a question in a conversation.</summary>
/// <param name="Sets">A world flag to set when it's picked.</param>
/// <param name="Then">A conversation to carry on with after it's picked.</param>
public sealed record DialogueChoice(string Text, string? Sets = null, string? Then = null);

/// <param name="Speaker">Who is talking; null for narration, like a sign or a chest.</param>
/// <param name="Choices">Answers to pick from after the line; null for a plain line.</param>
public sealed record DialogueLine(string? Speaker, string Text, IReadOnlyList<DialogueChoice>? Choices = null);

/// <summary>
/// Every conversation in the game by id, loaded from <c>game/data/dialogue/*.json</c>. Each file
/// is an object of id → list of lines, where a line is <c>{"speaker": "...", "text": "..."}</c> or
/// a bare string for narration. A line can end in <c>"choices"</c>: a list of
/// <c>{"text": "...", "sets": "flag", "then": "conversation"}</c> to pick from. Several files merge
/// into one book; an id defined twice is an error.
/// </summary>
public sealed class DialogueBook
{
    readonly Dictionary<string, IReadOnlyList<DialogueLine>> conversations = new();

    public IReadOnlyList<DialogueLine> this[string id] =>
        conversations.TryGetValue(id, out var lines) ? lines : throw new KeyNotFoundException($"No dialogue called '{id}'.");

    public bool Contains(string id) => conversations.ContainsKey(id);

    public IEnumerable<string> Ids => conversations.Keys;

    /// <param name="source">Named in errors, usually the file name.</param>
    public void Load(string json, string source)
    {
        using var doc = Parse(json, source);
        if (doc.RootElement.ValueKind != JsonValueKind.Object)
            throw new FormatException($"{source}: dialogue file must be an object of id → lines.");

        foreach (var conversation in doc.RootElement.EnumerateObject())
        {
            if (conversation.Value.ValueKind != JsonValueKind.Array || conversation.Value.GetArrayLength() == 0)
                throw new FormatException($"{source}: '{conversation.Name}' must be a non-empty list of lines.");
            if (conversations.ContainsKey(conversation.Name))
                throw new FormatException($"{source}: '{conversation.Name}' is already defined.");
            conversations[conversation.Name] = conversation.Value.EnumerateArray().Select(l => Line(l, conversation.Name, source)).ToList();
        }
    }

    static DialogueLine Line(JsonElement line, string id, string source)
    {
        if (line.ValueKind == JsonValueKind.String) return new DialogueLine(null, line.GetString()!);
        if (line.ValueKind == JsonValueKind.Object && line.TryGetProperty("text", out var text) && text.ValueKind == JsonValueKind.String)
        {
            var speaker = line.TryGetProperty("speaker", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
            List<DialogueChoice>? choices = null;
            if (line.TryGetProperty("choices", out var list))
            {
                if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() < 2)
                    throw new FormatException($"{source}: \"choices\" in '{id}' needs at least two answers.");
                choices = list.EnumerateArray().Select(c =>
                    c.ValueKind == JsonValueKind.Object && c.TryGetProperty("text", out var t) && t.ValueKind == JsonValueKind.String
                        ? new DialogueChoice(t.GetString()!, Optional(c, "sets"), Optional(c, "then"))
                        : throw new FormatException($"{source}: each choice in '{id}' needs a \"text\".")).ToList();
            }
            return new DialogueLine(speaker, text.GetString()!, choices);
        }
        throw new FormatException($"{source}: a line in '{id}' needs to be a string or have a \"text\".");
    }

    static string? Optional(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>Every conversation a choice carries on into, for checking they exist.</summary>
    public IEnumerable<(string From, string To)> Followers =>
        conversations.SelectMany(c => c.Value.SelectMany(l => l.Choices ?? []).Where(ch => ch.Then is not null)
            .Select(ch => (c.Key, ch.Then!)));

    static JsonDocument Parse(string json, string source)
    {
        try
        {
            return JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        }
        catch (JsonException e)
        {
            throw new FormatException($"{source}: isn't valid JSON: {e.Message}");
        }
    }
}
