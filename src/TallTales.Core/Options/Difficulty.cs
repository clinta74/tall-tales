namespace TallTales.Core.Options;

public enum Difficulty { Story, Normal, Hard }

/// <summary>What a difficulty changes.</summary>
/// <param name="EnemyDamage">How much harder enemy hits land than their stats say.</param>
/// <param name="Poise">How much more it takes to stagger an enemy (see <see cref="Combat.EnemyDef.Poise"/>).</param>
public readonly record struct DifficultyRules(float EnemyDamage, float Poise)
{
    public static DifficultyRules For(Difficulty difficulty) => difficulty switch
    {
        // Story: hits as the numbers say and enemies stagger easily, for the tale more than the fight.
        Difficulty.Story => new(1.0f, 0.5f),
        Difficulty.Hard => new(1.8f, 1.4f),
        _ => new(1.4f, 1.0f),
    };

    public static string Describe(Difficulty difficulty) => difficulty switch
    {
        Difficulty.Story => "Story",
        Difficulty.Hard => "Hard",
        _ => "Normal",
    };
}
