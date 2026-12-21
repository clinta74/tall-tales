using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TallTales.Core.Dialogue;

/// <summary>
/// A Kokoro voice (or a blend, "am_onyx+am_santa") and how fast it talks (1 is normal). Then, on the
/// recording: <see cref="Pitch"/> under 1 plays it lower and slower together, like a tape slowed
/// down (0.88 is about two semitones deeper); <see cref="Waver"/> (0 to 1) gives it the unsteady
/// wobble of an old voice.
/// </summary>
public sealed record VoiceDef(string Voice, double Speed = 1.0, double Pitch = 1.0, double Waver = 0.0);

/// <summary>
/// Who speaks each line aloud, from <c>game/data/voices.json</c>. Lines are voiced by a cast
/// member: a speaker's own name unless <c>"speakers"</c> points it at someone else (the Barefoot
/// Stranger is Johnny Appleseed), or <c>"conversations"</c> recasts them in particular conversations
/// (Tess in the act cards is old Tess, telling it). Narration (a line with no speaker) is read by the
/// <c>"narrator"</c>. The <c>"silent"</c> speakers are never voiced: the lead, whose name the player
/// chooses, speaks for themself. <c>"say"</c> respells words the voices get wrong.
/// </summary>
public sealed class VoiceCast
{
    readonly Dictionary<string, VoiceDef> voices = new();
    readonly Dictionary<string, string> speakers = new();
    readonly List<(Regex Conversation, Dictionary<string, string> Recast)> conversations = [];
    readonly HashSet<string> silent = [];
    readonly List<(Regex Word, string Say)> respellings = [];

    /// <summary>The cast member who reads narration, or null if narration isn't voiced.</summary>
    public string? Narrator { get; private set; }

    /// <summary>Whether there's any casting at all (an empty cast voices nothing and checks nothing).</summary>
    public bool IsEmpty => voices.Count == 0;

    public IReadOnlyDictionary<string, VoiceDef> Voices => voices;

    public void Load(string json, string source)
    {
        using var doc = Parse(json, source);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object) throw new FormatException($"{source}: must be an object.");

        if (root.TryGetProperty("narrator", out var narrator) && narrator.ValueKind == JsonValueKind.String) Narrator = narrator.GetString();
        if (root.TryGetProperty("silent", out var quiet))
            foreach (var s in quiet.EnumerateArray()) silent.Add(s.GetString() ?? "");
        if (root.TryGetProperty("voices", out var cast))
            foreach (var member in cast.EnumerateObject())
            {
                var v = member.Value;
                voices[member.Name] = v.ValueKind == JsonValueKind.String
                    ? new VoiceDef(v.GetString()!)
                    : v.TryGetProperty("voice", out var id) && id.ValueKind == JsonValueKind.String
                        ? new VoiceDef(id.GetString()!, Number(v, "speed", 1.0), Number(v, "pitch", 1.0), Number(v, "waver", 0.0))
                        : throw new FormatException($"{source}: the voice for '{member.Name}' needs a \"voice\".");
            }
        if (root.TryGetProperty("speakers", out var aliases))
            foreach (var alias in aliases.EnumerateObject()) speakers[alias.Name] = alias.Value.GetString() ?? "";
        if (root.TryGetProperty("conversations", out var recasts))
            foreach (var recast in recasts.EnumerateObject())
                conversations.Add((Glob(recast.Name), recast.Value.EnumerateObject().ToDictionary(r => r.Name, r => r.Value.GetString() ?? "")));
        if (root.TryGetProperty("say", out var say))
            foreach (var word in say.EnumerateObject())
                respellings.Add((new Regex($@"\b{Regex.Escape(word.Name)}\b", RegexOptions.IgnoreCase), word.Value.GetString() ?? word.Name));
    }

    /// <summary>
    /// The cast member who speaks a line of <paramref name="conversation"/> said by
    /// <paramref name="speaker"/> (null for narration), or null if it isn't voiced.
    /// </summary>
    public string? CastOf(string conversation, string? speaker)
    {
        if (speaker is null) return Narrator;
        if (silent.Contains(speaker)) return null;
        foreach (var (pattern, recast) in conversations)
            if (pattern.IsMatch(conversation) && recast.TryGetValue(speaker, out var who)) return who;
        return speakers.GetValueOrDefault(speaker, speaker);
    }

    /// <summary>The voice for a line, or null if it isn't voiced (or its cast member has no voice yet).</summary>
    public VoiceDef? VoiceOf(string conversation, string? speaker) =>
        CastOf(conversation, speaker) is { } who ? voices.GetValueOrDefault(who) : null;

    /// <summary>
    /// The words as they're sent to the voice: the lead's name filled in, words it says wrong
    /// respelled, and "..." left for it to pause on, except at the start, where it reads it out
    /// as "dot dot dot".
    /// </summary>
    public string Spoken(string text, string leadName)
    {
        var spoken = text.Replace("{lead}", leadName).TrimStart('.', '…', ' ');
        foreach (var (word, say) in respellings) spoken = word.Replace(spoken, say);
        return spoken;
    }

    /// <summary>Whether a line has anything to say aloud (not just "..." or "!").</summary>
    public static bool HasWords(string text) => text.Any(char.IsLetter);

    /// <summary>
    /// The name of a line's voice clip: the same for the same words from the same speaker, wherever
    /// they're said, and different as soon as either changes, so an edited line never plays its old
    /// recording. The game finds clips by it; <c>tools/Voice</c> names them by it.
    /// </summary>
    public static string ClipId(string? speaker, string text)
    {
        var hash = SHA1.HashData(Encoding.UTF8.GetBytes($"{speaker}\n{text}"));
        return Convert.ToHexString(hash, 0, 8).ToLowerInvariant();
    }

    /// <summary>Every voiced line in <paramref name="dialogue"/>: where it is, who speaks it and its clip.</summary>
    public IEnumerable<VoicedLine> Lines(DialogueBook dialogue)
    {
        foreach (var id in dialogue.Ids)
        {
            var lines = dialogue[id];
            for (var i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                if (!HasWords(line.Text) || CastOf(id, line.Speaker) is not { } who) continue;
                yield return new VoicedLine(id, i, line.Speaker, line.Text, who, voices.GetValueOrDefault(who), ClipId(line.Speaker, line.Text));
            }
        }
    }

    static double Number(JsonElement e, string name, double otherwise) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : otherwise;

    static Regex Glob(string pattern) =>
        new("^" + Regex.Escape(pattern).Replace(@"\*", ".*") + "$", RegexOptions.CultureInvariant);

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

/// <summary>A line that's spoken aloud: <see cref="Voice"/> is null if its cast member hasn't been given one.</summary>
public sealed record VoicedLine(string Conversation, int Index, string? Speaker, string Text, string Cast, VoiceDef? Voice, string Clip);
