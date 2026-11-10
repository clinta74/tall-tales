using Godot;
using TallTales.Core.Maps;

namespace TallTales.Game;

/// <summary>
/// Something on the map the leader can walk up to and use: an NPC, a sign, a chest. It only reacts
/// visually; what it says and what changes in the world is decided by whoever handles <see cref="Interacted"/>.
/// </summary>
public partial class FieldEntity : StaticBody2D
{
    /// <summary>Set before the entity enters the tree.</summary>
    public MapEntity Data { get; set; } = null!;

    public event Action<FieldEntity, PartyMember>? Interacted;

    public void Interact(PartyMember who)
    {
        OnInteract(who);
        Interacted?.Invoke(this, who);
    }

    protected virtual void OnInteract(PartyMember who) { }
}
