using Godot;
using TallTales.Core.Dialogue;
using TallTales.Core.Maps;
using TallTales.Core.Quests;

namespace TallTales.Game;

/// <summary>
/// Loads every map and conversation from <c>res://data</c> at startup and checks them against each
/// other, and holds the world flags for the session. Problems are reported as errors at launch
/// rather than when someone walks into a broken exit.
/// </summary>
public partial class GameData : Node
{
    const string MapsDir = "res://data/maps";
    const string DialogueDir = "res://data/dialogue";

    static readonly Dictionary<string, MapLayout> Maps = new();

    public static DialogueBook Dialogue { get; private set; } = new();
    public static WorldFlags Flags { get; private set; } = new();

    public static MapLayout Map(string id) =>
        Maps.TryGetValue(id, out var map) ? map : throw new KeyNotFoundException($"No map called '{id}' in {MapsDir}.");

    public override void _EnterTree()
    {
        Maps.Clear();
        Dialogue = new DialogueBook();
        Flags = new WorldFlags();

        foreach (var (file, text) in ReadJson(DialogueDir))
            Report(file, () => Dialogue.Load(text, file));
        foreach (var (file, text) in ReadJson(MapsDir))
            Report(file, () =>
            {
                var map = MapLayout.Parse(text);
                Maps[map.Id] = map;
            });

        foreach (var problem in WorldCheck.Problems(Maps.Values, Dialogue))
            GD.PushError(problem);
        foreach (var look in Maps.Values.SelectMany(m => m.Entities).Select(e => e.Look).OfType<string>().Distinct())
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
