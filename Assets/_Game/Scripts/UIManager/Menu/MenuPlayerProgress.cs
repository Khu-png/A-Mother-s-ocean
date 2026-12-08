using System;
using System.Collections.Generic;
using UnityEngine;

public static class MenuPlayerProgress
{
    public const string CoinsKey = "Coins";
    public const int MaxLives = 5;
    private const string CHESTS_KEY = "GiftChests";
    private const string EQUIPPED_SKIN_KEY = "EquippedSkin";
    private const string OWNED_SKIN_PREFIX = "OwnedSkin_";
    private const string POWER_UP_PREFIX = "PowerUp_";
    private const string CLAIMED_CHEST_PREFIX = "ClaimedGiftLevel_";
    private const string CHEST_MISSES_KEY = "ChestMissStreak";
    private const string NEW_SKIN_KEY = "HasNewSkin";
    private const string COMPLETED_KEY = "CompletedLevels";

    public static int Coins => Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0));
    public static int Chests => Mathf.Max(0, PlayerPrefs.GetInt(CHESTS_KEY, 0));
    public static string EquippedSkin => PlayerPrefs.GetString(EQUIPPED_SKIN_KEY);
    public static int Lives => HeartRegen.Lives;
    public static bool HasNewSkin => PlayerPrefs.GetInt(NEW_SKIN_KEY, 0) == 1;

    // The highest level beaten. Older saves only know the level they are on, one past it.
    public static int CompletedLevels => Mathf.Max(PlayerPrefs.GetInt(COMPLETED_KEY, 0),
        LevelManager.SavedLevelNumber - 1);

    public static void RecordCompletedLevel(int levelNumber)
    {
        if (levelNumber <= PlayerPrefs.GetInt(COMPLETED_KEY, 0)) return;
        PlayerPrefs.SetInt(COMPLETED_KEY, levelNumber);
        PlayerPrefs.Save();
    }

    public static void ForgetCompletedLevels()
    {
        PlayerPrefs.DeleteKey(COMPLETED_KEY);
    }

    public static void Initialize(string defaultSkinId)
    {
        if (!PlayerPrefs.HasKey(OwnedSkinKey(defaultSkinId)))
            PlayerPrefs.SetInt(OwnedSkinKey(defaultSkinId), 1);
        if (!PlayerPrefs.HasKey(EQUIPPED_SKIN_KEY))
            PlayerPrefs.SetString(EQUIPPED_SKIN_KEY, defaultSkinId);
        PlayerPrefs.Save();
    }

    public static bool IsSkinOwned(string skinId)
    {
        return PlayerPrefs.GetInt(OwnedSkinKey(skinId), 0) == 1;
    }

    public static bool TryBuySkin(MenuSkinOffer offer)
    {
        if (IsSkinOwned(offer.Id) || Coins < offer.Price) return false;
        SpendCoins(offer.Price);
        PlayerPrefs.SetInt(OwnedSkinKey(offer.Id), 1);
        PlayerPrefs.SetInt(NEW_SKIN_KEY, 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void MarkSkinsSeen()
    {
        PlayerPrefs.SetInt(NEW_SKIN_KEY, 0);
        PlayerPrefs.Save();
    }

    public static bool TryBuyPowerUp(MenuPowerUpOffer offer)
    {
        if (Coins < offer.Price) return false;
        SpendCoins(offer.Price);
        AddPowerUp(offer.Id, offer.Amount);
        PlayerPrefs.Save();
        return true;
    }

    public static bool TryBuyLife(int price)
    {
        if (Lives >= MaxLives || Coins < price) return false;
        SpendCoins(price);
        HeartRegen.Set(Lives + 1);
        return true;
    }

    public static int PowerUpCount(MenuPowerUpId id)
    {
        return Mathf.Max(0, PlayerPrefs.GetInt(POWER_UP_PREFIX + id, 0));
    }

    public static bool TryUsePowerUp(MenuPowerUpId id)
    {
        int count = PowerUpCount(id);
        if (count == 0) return false;
        PlayerPrefs.SetInt(POWER_UP_PREFIX + id, count - 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void EquipSkin(string skinId)
    {
        if (!IsSkinOwned(skinId)) throw GameErrors.Create(GameError.SkinNotOwned, "Cannot equip an unowned skin.");
        PlayerPrefs.SetString(EQUIPPED_SKIN_KEY, skinId);
        PlayerPrefs.Save();
    }

    // Opens one chest and keeps what was rolled, before any animation plays, so closing the
    // game halfway through cannot lose or repeat the reward.
    public static void OpenChest(List<ChestReward> rewards)
    {
        if (Chests <= 0) throw GameErrors.Create(GameError.NoChest, "No gift chest is available.");
        PlayerPrefs.SetInt(CHESTS_KEY, Chests - 1);
        for (int i = 0; i < rewards.Count; i++) Keep(rewards[i]);
        PlayerPrefs.Save();
    }

    // Used by the editor cheat to test the gift page.
    public static void SetChests(int count)
    {
        PlayerPrefs.SetInt(CHESTS_KEY, count);
        PlayerPrefs.Save();
    }

    // True when this level's fixed chest was newly granted.
    public static bool GrantChestForLevel(int levelNumber)
    {
        string claimKey = CLAIMED_CHEST_PREFIX + levelNumber;
        if (PlayerPrefs.GetInt(claimKey, 0) == 1) return false;
        PlayerPrefs.SetInt(claimKey, 1);
        PlayerPrefs.SetInt(CHESTS_KEY, Chests + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static bool IsLevelChestClaimed(int levelNumber)
    {
        return PlayerPrefs.GetInt(CLAIMED_CHEST_PREFIX + levelNumber, 0) == 1;
    }

    // Does this win drop a chest by chance? After guaranteeAfter wins in a row without one the
    // next win always does, so bad luck cannot run on. Only asks; RecordChestRoll keeps it.
    public static bool RollChestDrop(float chance, int guaranteeAfter)
    {
        return PlayerPrefs.GetInt(CHEST_MISSES_KEY, 0) >= guaranteeAfter || UnityEngine.Random.value < chance;
    }

    // Keeps the outcome of a roll once the win is claimed: the chest, or one more miss.
    public static void RecordChestRoll(bool dropped)
    {
        PlayerPrefs.SetInt(CHEST_MISSES_KEY, dropped ? 0 : PlayerPrefs.GetInt(CHEST_MISSES_KEY, 0) + 1);
        if (dropped) PlayerPrefs.SetInt(CHESTS_KEY, Chests + 1);
        PlayerPrefs.Save();
    }

    public static void GrantCompletionCoins(int amount)
    {
        PlayerPrefs.SetInt(CoinsKey, Coins + amount);
        PlayerPrefs.Save();
    }

    public static bool TrySpendLife()
    {
        if (Lives == 0) return false;
        HeartRegen.Set(Lives - 1);
        return true;
    }

    public static void ResetCoins()
    {
        PlayerPrefs.SetInt(CoinsKey, 0);
        PlayerPrefs.Save();
    }

    public static void RefillLives()
    {
        HeartRegen.Set(MaxLives);
    }

    private static void SpendCoins(int amount)
    {
        PlayerPrefs.SetInt(CoinsKey, Coins - amount);
    }

    private static void Keep(ChestReward reward)
    {
        switch (reward.Kind)
        {
            case ChestRewardKind.PowerUp:
                AddPowerUp(reward.PowerUp, reward.Amount);
                break;
            case ChestRewardKind.Heart:
                HeartRegen.Set(Lives + reward.Amount);
                break;
            case ChestRewardKind.Coin:
                PlayerPrefs.SetInt(CoinsKey, Coins + reward.Amount);
                break;
            default:
                PlayerPrefs.SetInt(OwnedSkinKey(reward.SkinId), 1);
                PlayerPrefs.SetInt(NEW_SKIN_KEY, 1);
                break;
        }
    }

    public static void GrantPowerUp(MenuPowerUpId id, int amount)
    {
        AddPowerUp(id, amount);
        PlayerPrefs.Save();
    }

    private static void AddPowerUp(MenuPowerUpId id, int amount)
    {
        string key = POWER_UP_PREFIX + id;
        PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key, 0) + amount);
    }

    // Back to a fresh inventory: only the default skin owned and equipped, no power-ups.
    public static void ResetInventory(MenuCatalog catalog)
    {
        foreach (MenuSkinOffer skin in catalog.Skins) PlayerPrefs.DeleteKey(OwnedSkinKey(skin.Id));
        foreach (MenuPowerUpId id in Enum.GetValues(typeof(MenuPowerUpId)))
        {
            PlayerPrefs.DeleteKey(POWER_UP_PREFIX + id);
            PowerUpUnlocks.Forget(id);
        }
        PlayerPrefs.DeleteKey(EQUIPPED_SKIN_KEY);
        PlayerPrefs.DeleteKey(NEW_SKIN_KEY);
        Initialize(catalog.DefaultSkinId);
    }

    private static string OwnedSkinKey(string skinId) => OWNED_SKIN_PREFIX + skinId;
}
