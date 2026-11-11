using Godot;
using TallTales.Core.Combat;
using TallTales.Core.Dialogue;
using TallTales.Core.Maps;
using TallTales.Core.Party;
using TallTales.Core.Quests;
using TallTales.Core.Techs;

namespace TallTales.Game;

/// <summary>
/// Loads every map, conversation, playable character, enemy and tech from <c>res://data</c> at startup and checks them against each
/// other, and holds the world flags for the session. Problems are reported as errors at launch
/// rather than when someone walks into a broken exit.
/// </summary>
public partial class GameData : Node
{
    const string MapsDir = "res://data/maps";
    const string DialogueDir = "res://data/dialogue";
    const string CharactersFile = "res://data/characters.json";
    const string EnemiesFile = "res://data/enemies.json";
    const string TechsFile = "res://data/techs.json";

    static readonly Dictionary<string, MapLayout> Maps = new();

    public static DialogueBook Dialogue { get; private set; } = new();
    public static CharacterBook Characters { get; private set; } = new();
    public static EnemyBook Enemies { get; private set; } = new();
    public static TechBook Techs { get; private set; } = new();
    public static WorldFlags Flags { get; private set; } = new();

    public static MapLayout Map(string id) =>
        Maps.TryGetValue(id, out var map) ? map : throw new KeyNotFoundException($"No map called '{id}' in {MapsDir}.");

    public override void _EnterTree()
    {
        Maps.Clear();
        Dialogue = new DialogueBook();
        Flags = new WorldFlags();
        Characters = new CharacterBook();
        Enemies = new EnemyBook();
        Techs = new TechBook();

        Report("characters.json", () => Characters.Load(Godot.FileAccess.GetFileAsString(CharactersFile), "characters.json"));
        Report("enemies.json", () => Enemies.Load(Godot.FileAccess.GetFileAsString(EnemiesFile), "enemies.json"));
        Report("techs.json", () => Techs.Load(Godot.FileAccess.GetFileAsString(TechsFile), "techs.json"));
        foreach (var (file, text) in ReadJson(DialogueDir))
            Report(file, () => Dialogue.Load(text, file));
        foreach (var (file, text) in ReadJson(MapsDir))
            Report(file, () =>
            {
                var map = MapLayout.Parse(text);
                Maps[map.Id] = map;
            });

        foreach (var problem in WorldCheck.Problems(Maps.Values, Dialogue, Characters, Enemies, Techs))
            GD.PushError(problem);
        var looks = Maps.Values.SelectMany(m => m.Entities).Select(e => e.Look).OfType<string>().Concat(Characters.All.Select(c => c.Look)).Concat(Enemies.All.Select(e => e.Look));
        foreach (var look in looks.Distinct())
        {
            if (!ResourceLoader.Exists(CharacterSprite.SheetPath(look)))
                GD.PushError($"No character sheet for look '{look}' at {CharacterSprite.SheetPath(look)}.");
        }
    }

    static void Report(string file, Action load)
    {
        try
        {
            load();
        }
        catch (Exception e) when (e is FormatException or MapFormatException)
        {
            GD.PushError($"{file}: {e.Message}");
        }
    }

    static IEnumerable<(string File, string Text)> ReadJson(string dir)
    {
        using var access = DirAccess.Open(dir);
        if (access is null)
        {
            GD.PushError($"Can't open {dir}: {DirAccess.GetOpenError()}");
            yield break;
        }
        foreach (var name in access.GetFiles().Where(f => f.EndsWith(".json")).Order())
            yield return (name, Godot.FileAccess.GetFileAsString($"{dir}/{name}"));
    }
}
