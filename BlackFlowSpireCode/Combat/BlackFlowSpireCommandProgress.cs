namespace BlackFlowSpire.Combat;

public readonly record struct BlackFlowSpireHope(int Balance, int Maximum)
{
    public static BlackFlowSpireHope Initial { get; } = new(6, 6);

    public bool TryChange(int delta, out BlackFlowSpireHope result)
    {
        var balance = (long)Balance + delta;
        var maximum = (long)Maximum + Math.Max(delta, 0);
        result = this;
        if (balance < 0 || maximum > int.MaxValue) return false;
        result = new((int)balance, (int)maximum);
        return true;
    }
}

internal readonly record struct BlackFlowSpireCommandLevel(int Level, int Experience, int ExperienceToNext, int HopeEarned,
    int HandSizeBonus)
{
    // Indexed by the level being reached, starting at level 2.
    private static readonly (int Experience, int Hope, int HandSize)[] LevelUps =
    [
        (10, 4, 0), (24, 4, 0), (36, 5, 1), (40, 5, 0), (55, 6, 1),
        (65, 6, 0), (75, 6, 0), (90, 6, 1), (95, 8, 0)
    ];
    public static readonly int MaximumExperience = LevelUps.Sum(step => step.Experience);

    public static BlackFlowSpireCommandLevel FromExperience(int totalExperience)
    {
        var experience = Math.Max(0, totalExperience);
        var hope = 0;
        var handSize = 0;
        for (var index = 0; index < LevelUps.Length; index++)
        {
            var step = LevelUps[index];
            if (experience < step.Experience) return new(index + 1, experience, step.Experience, hope, handSize);
            experience -= step.Experience;
            hope += step.Hope;
            handSize += step.HandSize;
        }
        return new(LevelUps.Length + 1, 0, 0, hope, handSize);
    }
}
