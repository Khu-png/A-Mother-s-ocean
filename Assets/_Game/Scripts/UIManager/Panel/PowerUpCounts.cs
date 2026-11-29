// What a power-up button says about how many the player has.
public static class PowerUpCounts
{
    private const string EMPTY_LABEL = "+";

    public static bool CanUse(MenuPowerUpId id)
    {
        return MenuPlayerProgress.PowerUpCount(id) > 0;
    }

    public static string Label(MenuPowerUpId id)
    {
        int count = MenuPlayerProgress.PowerUpCount(id);
        return count > 0 ? count.ToString() : EMPTY_LABEL;
    }
}
