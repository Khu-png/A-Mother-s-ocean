using UnityEngine;

// The picture and the amount label of an ordinary chest reward.
public static class ChestRewardArt
{
    public static string LabelFor(ChestRewardKind kind, int amount)
    {
        return kind == ChestRewardKind.Coin ? $"+{amount}" : $"x{amount}";
    }

    public static Sprite IconFor(ChestReward reward, MenuCatalog catalog)
    {
        if (reward.Kind == ChestRewardKind.Heart) return catalog.HeartIcon;
        return reward.Kind == ChestRewardKind.Coin
            ? catalog.CoinIcon : catalog.GetPowerUp(reward.PowerUp).Icon;
    }
}
