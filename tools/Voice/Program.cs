using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using TallTales.Core;
using TallTales.Core.Dialogue;

// Makes the spoken dialogue: one Ogg Vorbis clip for every voiced line, by the casting in game/data/voices.json,
// with Kokoro (text to speech). It can also play every clip back through Whisper (speech to text)
// and list the lines that didn't come out as written. Both run in Familiar's Docker setup:
//   cd ..\familiar; docker compose --profile speech up -d tts stt
//
//   dotnet run --project tools/Voice -- make             voice new and changed lines, remove unused clips
//   dotnet run --project tools/Voice -- make --force     voice every line again
//   dotnet run --project tools/Voice -- check            play every clip back and list the ones that came out wrong
//   ... --only=Paul*          just one cast member, or conversations matching (with * for any)
//   ... --tts=URL --stt=URL   other servers (default 127.0.0.1:8002 and :8001)
//   ... --jobs=N              lines at once (default 2)
//
// Clips are game/assets/voice/<clip>.ogg, named by VoiceCast.ClipId (the speaker and the words), so
// an edited line gets a new clip and its old one is removed. tools/Voice/clips.json records how each
// was made, so a change of voice, speed or respelling redoes just those. After making clips, run
// .\tales --headless --import so the game picks them up.

// Options are --name=value or --name value (so "--only Paul*" doesn't quietly mean every line).
string[] takesValue = ["only", "tts", "stt", "jobs", "model"];
var options = new Dictionary<string, string>();
string? command = null;
for (var i = 0; i < args.Length; i++)
{
    if (!args[i].StartsWith("--")) { command ??= args[i]; continue; }
    var pair = args[i][2..].Split('=', 2);
    options[pair[0]] = pair.Length > 1 ? pair[1]
        : takesValue.Contains(pair[0]) && i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : "";
}
command ??= "make";
var root = Repo.Root();
var content = GameContent.LoadFolder(Path.Combine(root, "game", "data"));
var cast = content.Voices;
var lead = content.Characters.Lead.Name;
var clipsDir = Path.Combine(root, "game", "assets", "voice");
var manifestPath = Path.Combine(root, "tools", "Voice", "clips.json");
var only = options.GetValueOrDefault("only") is { Length: > 0 } o ? new Regex("^" + Regex.Escape(o).Replace(@"\*", ".*") + "$", RegexOptions.IgnoreCase) : null;
var jobs = int.TryParse(options.GetValueOrDefault("jobs"), out var j) ? Math.Max(1, j) : 2;

// Every voiced line once: the same words from the same speaker share a clip wherever they're said.
var lines = cast.Lines(content.Dialogue).Where(l => l.Voice is not null)
    .GroupBy(l => l.Clip).Select(g => g.First())
    .Select(l => new Clip(l.Clip, l.Cast, l.Conversation, l.Text, cast.Spoken(l.Text, lead), l.Voice!))
    .ToList();
var chosen = lines.Where(l => only is null || only.IsMatch(l.Cast) || only.IsMatch(l.Conversation)).ToList();

switch (command)
{
    case "make":
        await Make();
        break;
    case "check":
        await Check();
        break;
    default:
        Console.Error.WriteLine($"No command '{command}': make or check.");
        return 1;
}
return 0;

async Task Make()
{
    var tts = Client(options.GetValueOrDefault("tts") ?? "http://127.0.0.1:8002");
    Directory.CreateDirectory(clipsDir);
    var made = Manifest.Read(manifestPath);
    var force = options.ContainsKey("force");
    var todo = chosen.Where(c => force || !File.Exists(PathOf(c.Id)) || !made.TryGetValue(c.Id, out var m) || !m.Matches(c)).ToList();
    Console.WriteLine($"{lines.Count} voiced lines; {todo.Count} to make{(only is null ? "" : $" (of {chosen.Count} matching --only)")}.");

    var done = 0;
    var clock = Stopwatch.StartNew();
    var gate = new SemaphoreSlim(jobs);
    var failed = new List<string>();
    await Task.WhenAll(todo.Select(async clip =>
    {
        await gate.WaitAsync();
        try
        {
            var body = new JsonObject
            {
                ["model"] = "kokoro", ["input"] = clip.Said, ["voice"] = clip.Voice.Voice,
                ["speed"] = clip.Voice.Speed, ["response_format"] = "wav",
            };
            using var response = await tts.PostAsync("v1/audio/speech", JsonContent.Create(body));
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
            // Named by its clip, the file's serial number is the same each time, so remaking a clip
            // unchanged gives the same bytes and git sees no change.
            var serial = Convert.ToInt32(clip.Id[..7], 16);
            var ogg = Ogg.FromWav(await response.Content.ReadAsByteArrayAsync(), serial, clip.Voice.Pitch, clip.Voice.Waver);
            await File.WriteAllBytesAsync(PathOf(clip.Id), ogg);
            lock (made) made[clip.Id] = Made.Of(clip);
            var n = Interlocked.Increment(ref done);
            Console.WriteLine($"[{n}/{todo.Count}] {clip.Cast}: {Short(clip.Text)}");
        }
        catch (HttpRequestException e)
        {
            lock (failed) failed.Add($"{clip.Conversation} ({clip.Cast}): {e.Message}");
            if (e.HttpRequestError == HttpRequestError.ConnectionError)
                Console.Error.WriteLine($"Can't reach Kokoro at {tts.BaseAddress}. Start it: cd ..\\familiar; docker compose --profile speech up -d tts");
        }
        finally
        {
            gate.Release();
        }
    }));

    // Clips nothing says any more (an edited line's old words, a removed line) go, with their imports.
    var wanted = lines.Select(l => l.Id).ToHashSet();
    var removed = 0;
    foreach (var file in Directory.GetFiles(clipsDir, "*.*").Where(f => f.EndsWith(".ogg") || f.EndsWith(".mp3")))
    {
        var id = Path.GetFileNameWithoutExtension(file);
        if (wanted.Contains(id) && file.EndsWith(".ogg")) continue;
        File.Delete(file);
        if (File.Exists(file + ".import")) File.Delete(file + ".import");
        if (!wanted.Contains(id)) made.Remove(id);
        removed++;
    }
    foreach (var id in made.Keys.Where(id => !wanted.Contains(id)).ToList()) made.Remove(id);
    Manifest.Write(manifestPath, made);

    Console.WriteLine($"Made {done} in {clock.Elapsed.TotalSeconds:0}s, removed {removed} unused.");
    if (failed.Count > 0)
    {
        Console.Error.WriteLine($"{failed.Count} failed:");
        foreach (var f in failed.Take(10)) Console.Error.WriteLine("  " + f);
        Environment.Exit(1);
    }
    if (done + removed > 0) Console.WriteLine("Now run .\\tales --headless --import so the game picks them up.");
}

async Task Check()
{
    var stt = Client(options.GetValueOrDefault("stt") ?? "http://127.0.0.1:8001");
    var model = options.GetValueOrDefault("model") ?? "Systran/faster-distil-whisper-small.en";
    var have = chosen.Where(c => File.Exists(PathOf(c.Id))).ToList();
    Console.WriteLine($"Checking {have.Count} clips with {model}...");
    var results = new List<(Clip Clip, string Heard, double Wrong)>();
    var misheard = new Dictionary<string, Dictionary<string, int>>();
    var gate = new SemaphoreSlim(jobs);
    var done = 0;
    await Task.WhenAll(have.Select(async clip =>
    {
        await gate.WaitAsync();
        try
        {
            using var form = new MultipartFormDataContent();
            var audio = new ByteArrayContent(await File.ReadAllBytesAsync(PathOf(clip.Id)));
            audio.Headers.ContentType = new MediaTypeHeaderValue("audio/ogg");
            form.Add(audio, "file", clip.Id + ".ogg");
            form.Add(new StringContent(model), "model");
            form.Add(new StringContent("en"), "language");
            using var response = await stt.PostAsync("v1/audio/transcriptions", form);
            response.EnsureSuccessStatusCode();
            var heard = (await response.Content.ReadFromJsonAsync<JsonObject>())?["text"]?.GetValue<string>() ?? "";
            var expected = Words(clip.Text.Replace("{lead}", lead));
            var got = Words(heard);
            var wrong = Distance(expected, got) / (double)Math.Max(1, expected.Count);
            lock (results)
            {
                results.Add((clip, heard.Trim(), wrong));
                foreach (var word in expected.Except(got))
                {
                    if (!misheard.TryGetValue(word, out var times)) misheard[word] = times = new();
                    var guess = got.Except(expected).FirstOrDefault() ?? "(nothing)";
                    times[guess] = times.GetValueOrDefault(guess) + 1;
                }
            }
            var n = Interlocked.Increment(ref done);
            if (n % 50 == 0) Console.WriteLine($"  {n}/{have.Count}");
        }
        catch (HttpRequestException e)
        {
            Console.Error.WriteLine($"Can't check {clip.Id}: {e.Message}. Is Whisper up? cd ..\\familiar; docker compose --profile speech up -d stt");
            Environment.Exit(1);
        }
        finally
        {
            gate.Release();
        }
    }));

    var report = new StringBuilder();
    var bad = results.Where(r => r.Wrong >= 0.2).OrderByDescending(r => r.Wrong).ToList();
    report.AppendLine($"{results.Count} clips checked; {bad.Count} came back at least a fifth wrong.\n");
    foreach (var (clip, heard, wrong) in bad)
        report.AppendLine($"{wrong:P0}  {clip.Conversation} / {clip.Cast} [{clip.Id}]\n      wrote: {clip.Text}\n      heard: {heard}\n");
    // Words that keep going wrong are worth a respelling in voices.json's "say".
    report.AppendLine("Words most often missing from what was heard (and the first stray word heard instead):");
    foreach (var (word, times) in misheard.OrderByDescending(m => m.Value.Values.Sum()).Take(60))
        report.AppendLine($"  {word} x{times.Values.Sum()}: {string.Join(", ", times.OrderByDescending(t => t.Value).Take(3).Select(t => $"{t.Key} ({t.Value})"))}");
    var path = Path.Combine(root, "builds", "voice-check.txt");
    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
    File.WriteAllText(path, report.ToString());
    Console.WriteLine($"{bad.Count} of {results.Count} came back at least a fifth wrong. Report: {path}");
}

string PathOf(string id) => Path.Combine(clipsDir, id + ".ogg");

static HttpClient Client(string url) =>
    new() { BaseAddress = new Uri(url.TrimEnd('/') + "/"), Timeout = TimeSpan.FromMinutes(5) };

static string Short(string text) => text.Length <= 70 ? text : text[..67] + "...";

// Words to compare: lower case, letters and digits only, so punctuation and capitals don't count.
static List<string> Words(string text) =>
    Regex.Matches(text.ToLowerInvariant().Replace("'", "").Replace("’", ""), "[a-z0-9]+").Select(m => m.Value).ToList();

// How many words would have to change to turn one into the other.
static int Distance(List<string> a, List<string> b)
{
    var row = Enumerable.Range(0, b.Count + 1).ToArray();
    for (var i = 1; i <= a.Count; i++)
    {
        var previous = row[0];
        row[0] = i;
        for (var k = 1; k <= b.Count; k++)
        {
            var keep = row[k];
            row[k] = Math.Min(Math.Min(row[k] + 1, row[k - 1] + 1), previous + (a[i - 1] == b[k - 1] ? 0 : 1));
            previous = keep;
        }
    }
    return row[b.Count];
}

sealed record Clip(string Id, string Cast, string Conversation, string Text, string Said, VoiceDef Voice);

/// <summary>How a clip was made: if any of it changes, the clip is made again.</summary>
sealed record Made(string Voice, double Speed, string Said, double Pitch = 1, double Waver = 0)
{
    public static Made Of(Clip clip) => new(clip.Voice.Voice, clip.Voice.Speed, clip.Said, clip.Voice.Pitch, clip.Voice.Waver);
    public bool Matches(Clip clip) => this == Of(clip);
}

static class Manifest
{
    static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    public static Dictionary<string, Made> Read(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<Dictionary<string, Made>>(File.ReadAllText(path), Json) ?? new() : new();

    public static void Write(string path, Dictionary<string, Made> made) =>
        File.WriteAllText(path, JsonSerializer.Serialize(new SortedDictionary<string, Made>(made, StringComparer.Ordinal), Json) + "\n");
}

static class Repo
{
    public static string Root()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "game", "project.godot"))) return dir.FullName;
        throw new DirectoryNotFoundException("Run this from inside the tall-tales repository.");
    }
}
