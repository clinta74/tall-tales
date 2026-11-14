using Godot;

namespace TallTales.Game;

/// <summary>An attack landing on someone. The target works out the damage from its own defense.</summary>
/// <param name="Power">The move's base damage.</param>
/// <param name="Attack">The attacker's attack stat.</param>
/// <param name="Knockback">How hard the target is pushed away, in pixels per second.</param>
/// <param name="From">Where the attacker stands; the target is pushed away from it.</param>
/// <param name="Breaks">Seconds it leaves the target's armour cracked (Polly Ann's hammer); 0 for none.</param>
/// <param name="Pulls">Hauls the target in to <paramref name="From"/> instead of knocking it away (Sue's lasso).</param>
/// <param name="Stuns">Seconds it holds the target still, if longer than a hit usually does; 0 for the usual.</param>
/// <param name="Blinds">Seconds the target can't see anyone (fog); 0 for none.</param>
public readonly record struct Hit(int Power, int Attack, float Knockback, Vector2 From, float Breaks = 0,
    bool Pulls = false, float Stuns = 0, float Blinds = 0);
