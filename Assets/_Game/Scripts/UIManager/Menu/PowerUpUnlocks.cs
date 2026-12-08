using UnityEngine;

// Each power-up opens at a level set in the menu catalog. Until then it cannot be used,
// bought or found in a chest. The first time it is open, it is introduced with free ones.
public static class PowerUpUnlocks
{
    private const string INTRODUCED_PREFIX = "AMothersOcean.PowerUpIntroduced.";

    public static bool IsUnlocked(MenuPowerUpOffer offer)
    {
        return LevelManager.SavedLevelNumber >= offer.UnlockLevel;
    }

    public static bool NeedsIntro(MenuPowerUpOffer offer)
    {
        return IsUnlocked(offer) && PlayerPrefs.GetInt(INTRODUCED_PREFIX + offer.Id, 0) == 0;
    }

    public static void Introduce(MenuPowerUpOffer offer)
    {
        PlayerPrefs.SetInt(INTRODUCED_PREFIX + offer.Id, 1);
        MenuPlayerProgress.GrantPowerUp(offer.Id, offer.FreeOnUnlock);
    }

    public static void Forget(MenuPowerUpId id)
    {
        PlayerPrefs.DeleteKey(INTRODUCED_PREFIX + id);
    }
}
