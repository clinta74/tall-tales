using Godot;
using TallTales.Core.Save;

namespace TallTales.Game;

/// <summary>
/// The save slots on disk: <c>user://saves/slotN.json</c>. Pass <c>--save-dir=path</c> after
/// <c>--</c> to keep saves somewhere else (for tests). A game started from a checkpoint
/// (<c>--checkpoint=id</c>) saves to <c>user://checkpoint-saves</c>, apart from the player's own.
/// </summary>
public static class SaveFiles
{
    public const int Slots = 3;

    static string Folder =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--save-dir="))?["--save-dir=".Length..]
        ?? (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--checkpoint=")) || GameRoot.CheckpointArg is not null ? "user://checkpoint-saves" : "user://saves");

    static string PathOf(int slot) => $"{Folder}/slot{slot}.json";

    public static Error Write(int slot, SaveData save)
    {
        var made = DirAccess.MakeDirRecursiveAbsolute(Folder);
        if (made != Error.Ok && made != Error.AlreadyExists) return made;
        using var file = Godot.FileAccess.Open(PathOf(slot), Godot.FileAccess.ModeFlags.Write);
        if (file is null) return Godot.FileAccess.GetOpenError();
        file.StoreString(SaveGame.Write(save));
        return Error.Ok;
    }

    /// <summary>The save in a slot; null with no problem for an empty slot, null with a problem for a broken one.</summary>
    public static (SaveData? Save, string? Problem) Read(int slot)
    {
        var path = PathOf(slot);
        if (!Godot.FileAccess.FileExists(path)) return (null, null);
        try
        {
            return (SaveGame.Read(Godot.FileAccess.GetFileAsString(path)), null);
        }
        catch (FormatException e)
        {
            return (null, e.Message);
        }
    }
}
