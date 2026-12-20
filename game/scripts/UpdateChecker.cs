using System.Reflection;
using System.Text;
using Godot;
using TallTales.Core.Releases;

namespace TallTales.Game;

/// <summary>
/// Asks GitHub, once and in the background, whether a newer release is out. It never holds anything
/// up and never complains: offline, rate-limited, or any answer it can't read, and the game carries
/// on as if there were nothing new.
/// </summary>
public partial class UpdateChecker : Node
{
    // Long enough for a slow connection, short enough that a dead one is given up on quietly.
    const double TimeoutSeconds = 8.0;

    /// <summary>
    /// This build's version, stamped in on export through the <c>GameVersion</c> build property (the
    /// release workflow sets it from the tag; <c>installer 1.2.0</c> does too). A development build has
    /// none, reads as 0.0.0, and never checks.
    /// </summary>
    public static GameVersion CurrentVersion { get; } = ReadVersion();

    /// <summary>The newer release, once one has been found.</summary>
    public static ReleaseInfo? Found { get; private set; }

    /// <summary>Raised on the main thread when a release newer than this build is found.</summary>
    public event Action<ReleaseInfo>? UpdateFound;

    bool started;

    /// <summary>
    /// Whether this run should ask at all: a release build, with the option on, that isn't a scripted
    /// test run, a checkpoint, or started with <c>--no-update-check</c>.
    /// </summary>
    public static bool ShouldCheck =>
        !CurrentVersion.IsDevelopment && Settings.CheckForUpdates && GameRoot.CheckpointArg is null &&
        !OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--steps=") || a == "--no-update-check");

    public override void _Ready() => ProcessMode = ProcessModeEnum.Always;

    public void Start()
    {
        if (started) return;
        // For trying the title's notice in a development build: --fake-update=1.2.0 acts as if that
        // release were out. Release builds ignore it.
        if (OS.IsDebugBuild() && OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--fake-update="))?["--fake-update=".Length..] is { } fake &&
            GameVersion.TryParse(fake, out var pretend))
        {
            started = true;
            Found = new ReleaseInfo(pretend, $"v{pretend}", $"https://github.com/{Updates.Repository}/releases/tag/v{pretend}");
            Callable.From(() => UpdateFound?.Invoke(Found)).CallDeferred();
            return;
        }
        if (!ShouldCheck) return;
        started = true;

        var http = new HttpRequest { Timeout = TimeoutSeconds };
        AddChild(http);
        http.RequestCompleted += (result, code, _, body) =>
        {
            http.QueueFree();
            if (result != (long)HttpRequest.Result.Success || code != 200)
            {
                GD.Print($"Update check: no answer ({(HttpRequest.Result)result}, HTTP {code}).");
                return;
            }
            var latest = Updates.Newer(CurrentVersion, Updates.ParseLatest(Encoding.UTF8.GetString(body)));
            GD.Print(latest is null ? $"Update check: {CurrentVersion} is up to date." : $"Update check: {latest.Version} is out.");
            if (latest is null) return;
            Found = latest;
            UpdateFound?.Invoke(latest);
        };

        // GitHub refuses API requests without a User-Agent.
        var error = http.Request(Updates.LatestReleaseApi,
            [$"User-Agent: TallTales/{CurrentVersion}", "Accept: application/vnd.github+json"]);
        if (error != Error.Ok) http.QueueFree();
    }

    static GameVersion ReadVersion()
    {
        var stamped = typeof(UpdateChecker).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        return GameVersion.TryParse(stamped, out var version) ? version : default;
    }
}
