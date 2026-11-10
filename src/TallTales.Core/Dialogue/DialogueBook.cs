using System.Text.Json;

namespace TallTales.Core.Dialogue;

/// <param name="Speaker">Who is talking; null for narration, like a sign or a chest.</param>
public sealed record DialogueLine(string? Speaker, string Text);

/// <summary>
/// Every conversation in the game by id, loaded from <c>game/data/dialogue/*.json</c>. Each file
/// is an object of id → list of lines, where a line is <c>{"speaker": "...", "text": "..."}</c> or
/// a bare string for narration. Several files merge into one book; an id defined twice is an error.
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
            return new DialogueLine(speaker, text.GetString()!);
        }
        throw new FormatException($"{source}: a line in '{id}' needs to be a string or have a \"text\".");
    }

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
