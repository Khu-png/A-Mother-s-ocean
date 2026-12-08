using System;
using UnityEngine;

public enum MenuPowerUpId
{
    Undo = 0,
    Hint = 1,
    Shuffle = 2,
    Freeze = 3,
    Hammer = 4
}

[Serializable]
public sealed class MenuSkinOffer
{
    [SerializeField] private string id;
    [SerializeField] private string displayName;
    [SerializeField, Min(0)] private int price;
    [SerializeField] private Sprite portrait;
    [SerializeField] private Color tint = Color.white;

    public string Id => id;
    public string DisplayName => displayName;
    public int Price => price;
    public Sprite Portrait => portrait;
    public Color Tint => tint;
}

[Serializable]
public sealed class MenuPowerUpOffer
{
    [SerializeField] private MenuPowerUpId id;
    [SerializeField, Min(1)] private int amount = 1;
    [SerializeField, Min(0)] private int price;
    [SerializeField] private Sprite icon;
    [SerializeField, Min(1)] private int unlockLevel = 1;
    [SerializeField, Min(0)] private int freeOnUnlock = 2;

    public MenuPowerUpId Id => id;
    public int UnlockLevel => unlockLevel;
    public int FreeOnUnlock => freeOnUnlock;
    public int Amount => amount;
    public int Price => price;
    public Sprite Icon => icon;
}

[CreateAssetMenu(fileName = "MenuCatalog", menuName = "A Mother's Ocean/Menu Catalog")]
public sealed class MenuCatalog : ScriptableObject
{
    [SerializeField] private bool purchasesEnabled;
    [SerializeField] private bool giftRewardsEnabled;
    [SerializeField] private MenuSkinOffer[] skins;
    [SerializeField] private MenuPowerUpOffer[] powerUps;
    [SerializeField, Min(0)] private int heartPrice = 250;
    [SerializeField] private Sprite heartIcon;
    [SerializeField] private ChestLootTable chestLoot;
    [SerializeField] private Sprite coinIcon;

    public bool PurchasesEnabled => purchasesEnabled;
    public bool GiftRewardsEnabled => giftRewardsEnabled;
    public MenuSkinOffer[] Skins => skins;
    public MenuPowerUpOffer[] PowerUps => powerUps;
    public int HeartPrice => heartPrice;
    public Sprite HeartIcon => heartIcon;
    public Sprite CoinIcon => coinIcon;
    public ChestLootTable ChestLoot => chestLoot;
    public string DefaultSkinId => skins[0].Id;
    public MenuPowerUpOffer GetPowerUp(MenuPowerUpId id)
    {
        for (int i = 0; i < powerUps.Length; i++)
        {
            if (powerUps[i].Id == id) return powerUps[i];
        }
        throw GameErrors.Create(GameError.PowerUpUnknown, $"Power-up '{id}' is absent from the catalog.");
    }
    public MenuSkinOffer GetSkin(string skinId)
    {
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i].Id == skinId) return skins[i];
        }
        throw GameErrors.Create(GameError.SkinUnknown, $"Skin '{skinId}' is absent from the catalog.");
    }
}
