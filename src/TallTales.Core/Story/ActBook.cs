using System.Text.Json;

namespace TallTales.Core.Story;

/// <summary>An act of the story, opened with a card: Tess, by a campfire, telling it.</summary>
/// <param name="Number">The act's numeral, as shown ("I", "II"); empty for the epilogue.</param>
/// <param name="Start">The flag that opens the act; null for the first, which opens a new game.</param>
/// <param name="Dialogue">Tess's narration on the card.</param>
public sealed record ActDef(string Id, string Number, string Title, string? Start, string Dialogue);

/// <summary>The acts, loaded from <c>game/data/acts.json</c> in order.</summary>
public sealed class ActBook
{
    readonly List<ActDef> acts = new();

    public IReadOnlyList<ActDef> All => acts;

    /// <summary>The act a new game opens with.</summary>
    public ActDef? Opening => acts.FirstOrDefault(a => a.Start is null);

    /// <summary>The act a flag opens, if it opens one.</summary>
    public ActDef? OpenedBy(string flag) => acts.FirstOrDefault(a => a.Start == flag);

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
            if (doc.RootElement.ValueKind != JsonValueKind.Array) throw new FormatException($"{source}: needs a list of acts.");
            foreach (var e in doc.RootElement.EnumerateArray())
            {
                string Text(string name) =>
                    e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String && v.GetString() is { Length: > 0 } s
                        ? s : throw new FormatException($"{source}: each act needs a \"{name}\".");
                var start = e.TryGetProperty("start", out var st) && st.ValueKind == JsonValueKind.String ? st.GetString() : null;
                // An epilogue has no number.
                var number = e.TryGetProperty("number", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() ?? "" : "";
                var act = new ActDef(Text("id"), number, Text("title"), start, Text("dialogue"));
                if (acts.Any(a => a.Id == act.Id)) throw new FormatException($"{source}: act '{act.Id}' is already defined.");
                if (start is null && acts.Any(a => a.Start is null))
                    throw new FormatException($"{source}: only the first act can have no \"start\" flag.");
                acts.Add(act);
            }
        }
    }
}
