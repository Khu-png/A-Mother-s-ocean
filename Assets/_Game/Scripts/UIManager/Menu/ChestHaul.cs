using System.Collections.Generic;

// What the chests opened together gave, chest by chest in the order they were rolled, and the
// ordinary rewards added up per kind.
public sealed class ChestHaul
{
    private readonly List<List<ChestReward>> chests = new List<List<ChestReward>>();
    private readonly List<ChestReward> items = new List<ChestReward>();
    private readonly List<int> skinChests = new List<int>();

    public int ChestCount => chests.Count;
    public int SkinCount => skinChests.Count;
    public int OrdinaryCount => chests.Count - skinChests.Count;
    public IReadOnlyList<ChestReward> Items => items;

    // Rolls and keeps one chest at a time, before anything is shown: the next roll then sees
    // the skins just won and the hearts just filled, and closing the game loses nothing.
    public static ChestHaul Open(MenuCatalog catalog, int count)
    {
        ChestHaul haul = new ChestHaul();
        for (int i = 0; i < count; i++)
        {
            List<ChestReward> rewards = catalog.ChestLoot.Roll(catalog);
            MenuPlayerProgress.OpenChest(rewards);
            haul.Add(rewards);
        }
        return haul;
    }

    // A skin chest holds the skin alone.
    public bool IsSkinChest(int chest) => chests[chest][0].Kind == ChestRewardKind.Skin;
    public IReadOnlyList<ChestReward> ContentOf(int chest) => chests[chest];
    public int SkinChest(int skin) => skinChests[skin];
    public string SkinId(int skin) => chests[skinChests[skin]][0].SkinId;
    public int ItemIndex(ChestReward reward) => items.FindIndex(item => IsSame(item, reward));

    private void Add(List<ChestReward> rewards)
    {
        chests.Add(rewards);
        if (rewards[0].Kind == ChestRewardKind.Skin)
        {
            skinChests.Add(chests.Count - 1);
            return;
        }
        foreach (ChestReward reward in rewards) AddUp(reward);
    }

    private void AddUp(ChestReward reward)
    {
        int index = ItemIndex(reward);
        if (index < 0)
        {
            items.Add(reward);
            return;
        }
        items[index] = new ChestReward(reward.Kind, reward.PowerUp, items[index].Amount + reward.Amount, null);
    }

    private static bool IsSame(ChestReward first, ChestReward second)
    {
        return first.Kind == second.Kind
            && (first.Kind != ChestRewardKind.PowerUp || first.PowerUp == second.PowerUp);
    }
}
