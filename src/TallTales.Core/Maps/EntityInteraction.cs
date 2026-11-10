using TallTales.Core.Quests;

namespace TallTales.Core.Maps;

/// <param name="Dialogue">The conversation to show.</param>
/// <param name="Flag">The world flag that records this entity has been used.</param>
public readonly record struct InteractionResult(string Dialogue, string Flag);

public static class EntityInteraction
{
    /// <summary>The flag set once an entity has been talked to, read or opened.</summary>
    public static string FlagFor(string mapId, MapEntity entity) =>
        $"{(entity.Kind == EntityKind.Chest ? "opened" : "talked")}:{mapId}/{entity.Id}";

    /// <summary>
    /// What happens when the leader uses an entity: its first conversation the first time, and its
    /// repeat conversation (if it has one) every time after. Setting the flag is left to the caller.
    /// </summary>
    public static InteractionResult Resolve(string mapId, MapEntity entity, WorldFlags flags)
    {
        var flag = FlagFor(mapId, entity);
        var dialogue = flags.Has(flag) && entity.Repeat is { } repeat ? repeat : entity.Dialogue;
        return new InteractionResult(dialogue, flag);
    }
}
