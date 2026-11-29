// The gift chest a win may bring: decided when the level is won, so the win screen can show
// it, and kept only when the reward is claimed.
public sealed class WinChest
{
    private bool fixedChest;
    private bool randomChest;

    public bool Pending => fixedChest || randomChest;

    public void Decide(LevelData level, int levelNumber, LevelDifficultyConfig config)
    {
        fixedChest = level.GrantsGiftChest && !MenuPlayerProgress.IsLevelChestClaimed(levelNumber);
        randomChest = MenuPlayerProgress.RollChestDrop(config.GetChestChance(levelNumber),
            config.ChestGuaranteeAfter);
    }

    public void Keep(int levelNumber)
    {
        if (fixedChest) MenuPlayerProgress.GrantChestForLevel(levelNumber);
        MenuPlayerProgress.RecordChestRoll(randomChest);
    }
}
