using UnityEngine;

// The chests being opened: one big one, or up to five side by side.
public sealed class ChestRowView : MonoBehaviour
{
    [SerializeField] private ChestSlotView[] slots;
    private ChestHaul haul;

    public void Show(ChestHaul chestHaul)
    {
        haul = chestHaul;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].gameObject.SetActive(i < haul.ChestCount);
            if (i < haul.ChestCount) slots[i].Place(i, haul.ChestCount);
        }
    }

    public void Animate(float time, ChestOpenTimeline timeline)
    {
        for (int i = 0; i < haul.ChestCount; i++)
            if (!haul.IsSkinChest(i)) slots[i].AnimateOrdinary(time);
        int skins = haul.SkinCount;
        for (int i = 0; i < skins; i++)
            slots[haul.SkinChest(i)].AnimateGolden(time, timeline,
                ChestLayout.Skin(i, skins), ChestLayout.GatheredChestSize(skins));
    }
}
