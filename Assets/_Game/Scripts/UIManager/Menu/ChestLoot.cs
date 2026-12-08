using System;
using System.Collections.Generic;
using UnityEngine;

public enum ChestRewardKind
{
    PowerUp = 0,
    Heart = 1,
    Skin = 2,
    Coin = 3
}

public readonly struct ChestReward
{
    public ChestReward(ChestRewardKind kind, MenuPowerUpId powerUp, int amount, string skinId)
    {
        Kind = kind;
        PowerUp = powerUp;
        Amount = amount;
        SkinId = skinId;
    }

    public ChestRewardKind Kind { get; }
    public MenuPowerUpId PowerUp { get; }
    public int Amount { get; }
    public string SkinId { get; }
}

[Serializable]
public sealed class ChestLootEntry
{
    [Tooltip("PowerUp, Heart or Coin. Skins are rolled separately.")]
    [SerializeField] private ChestRewardKind kind;
    [SerializeField] private MenuPowerUpId powerUp = MenuPowerUpId.Hammer;
    [SerializeField, Min(0.01f)] private float weight = 1f;
    [SerializeField, Min(1)] private int minAmount = 1;
    [SerializeField, Min(1)] private int maxAmount = 3;

    public ChestRewardKind Kind => kind;
    public MenuPowerUpId PowerUp => powerUp;
    public float Weight => weight;
    public int MinAmount => minAmount;
    public int MaxAmount => maxAmount;
}

// What a gift chest can hold. A skin is rare and never one the player already has; otherwise
// the chest gives at least one thing, each pick drawn by weight from unlocked power-ups,
// hearts and coins. Full hearts get no more, and never more than there is room for.
[Serializable]
public sealed class ChestLootTable
{
    [SerializeField] private ChestLootEntry[] entries = new ChestLootEntry[0];
    [SerializeField, Min(1)] private int minRewards = 1;
    [SerializeField, Min(1)] private int maxRewards = 3;
    [SerializeField, Range(0f, 1f)] private float skinChance = 0.03f;

    public int MaxRewards => maxRewards;

    public List<ChestReward> Roll(MenuCatalog catalog)
    {
        List<ChestReward> rewards = new List<ChestReward>();
        if (TryRollSkin(catalog.Skins, rewards)) return rewards;
        int heartRoom = MenuPlayerProgress.MaxLives - MenuPlayerProgress.Lives;
        List<ChestLootEntry> pool = UnlockedEntries(catalog);
        int count = UnityEngine.Random.Range(minRewards, maxRewards + 1);
        for (int i = 0; i < count; i++)
        {
            // Hearts only join while there is room for them.
            ChestLootEntry entry = PickWeighted(pool,
                option => option.Kind != ChestRewardKind.Heart || heartRoom > 0);
            if (entry == null) break;
            pool.Remove(entry);
            int amount = UnityEngine.Random.Range(entry.MinAmount, entry.MaxAmount + 1);
            if (entry.Kind == ChestRewardKind.Heart)
            {
                amount = Mathf.Min(amount, heartRoom);
                heartRoom -= amount;
            }
            rewards.Add(new ChestReward(entry.Kind, entry.PowerUp, amount, null));
        }
        if (rewards.Count == 0) throw GameErrors.Create(GameError.ChestLootEmpty, "The chest loot table needs a power-up or coin entry.");
        return rewards;
    }

    private List<ChestLootEntry> UnlockedEntries(MenuCatalog catalog)
    {
        return new List<ChestLootEntry>(entries).FindAll(entry => entry.Kind != ChestRewardKind.PowerUp
            || PowerUpUnlocks.IsUnlocked(catalog.GetPowerUp(entry.PowerUp)));
    }

    private bool TryRollSkin(MenuSkinOffer[] skins, List<ChestReward> rewards)
    {
        List<MenuSkinOffer> unowned = new List<MenuSkinOffer>();
        for (int i = 0; i < skins.Length; i++)
        {
            if (!MenuPlayerProgress.IsSkinOwned(skins[i].Id)) unowned.Add(skins[i]);
        }
        if (unowned.Count == 0 || UnityEngine.Random.value >= skinChance) return false;
        MenuSkinOffer won = unowned[UnityEngine.Random.Range(0, unowned.Count)];
        rewards.Add(new ChestReward(ChestRewardKind.Skin, MenuPowerUpId.Undo, 1, won.Id));
        return true;
    }

    private static ChestLootEntry PickWeighted(List<ChestLootEntry> pool, Predicate<ChestLootEntry> allowed)
    {
        float total = 0f;
        for (int i = 0; i < pool.Count; i++)
        {
            if (allowed(pool[i])) total += pool[i].Weight;
        }
        float threshold = UnityEngine.Random.value * total;
        ChestLootEntry last = null;
        for (int i = 0; i < pool.Count; i++)
        {
            if (!allowed(pool[i])) continue;
            last = pool[i];
            threshold -= last.Weight;
            if (threshold <= 0f) return last;
        }
        return last;
    }
}
