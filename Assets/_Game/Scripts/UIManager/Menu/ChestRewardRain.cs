using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The ordinary rewards: each drops out of its chest, falls to the slot of its kind with one
// small bounce, and adds to that slot's amount. For the summary the slots glide up.
public sealed class ChestRewardRain : MonoBehaviour
{
    private const float FALL_SECONDS = 0.65f;
    private const float BOUNCE_SECONDS = 0.25f;
    private const float REWARD_GAP = 0.12f;
    private const float CHEST_GAP = 0.03f;
    private const float TOSS_HEIGHT = 220f;
    private const float BOUNCE_HEIGHT = 55f;
    private const float GLIDE_SECONDS = 0.45f;

    private struct Drop
    {
        public Vector2 From;
        public int Item;
        public int Amount;
        public float Start;
    }

    [SerializeField] private Image[] fallers;
    [SerializeField] private RectTransform[] slots;
    [SerializeField] private Image[] icons;
    [SerializeField] private TMP_Text[] amounts;
    [SerializeField, Min(0f)] private float spacing = 240f;
    [SerializeField] private float floorY = -390f;
    [SerializeField] private float summaryY = 160f;
    [SerializeField] private float summaryWithSkinsY = 430f;
    private readonly List<Drop> drops = new List<Drop>();
    private ChestHaul haul;
    private int[] shown;
    private int landed;

    public void Show(ChestHaul chestHaul, MenuCatalog catalog)
    {
        haul = chestHaul;
        shown = new int[haul.Items.Count];
        landed = 0;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].gameObject.SetActive(false);
            if (i < haul.Items.Count) icons[i].sprite = ChestRewardArt.IconFor(haul.Items[i], catalog);
        }
        PlanDrops(catalog);
    }

    // Returns true only when the first reward lands: the rest follow within hundredths of a
    // second, and a sound for each would pile up into an echo.
    public bool Animate(float time, float sinceSummary)
    {
        int before = landed;
        landed = 0;
        System.Array.Clear(shown, 0, shown.Length);
        for (int i = 0; i < fallers.Length; i++) Fall(i, time - ChestOpenTimeline.OPEN);
        float y = SlotY(sinceSummary);
        for (int i = 0; i < shown.Length; i++) ShowSlot(i, y);
        return before == 0 && landed > 0;
    }

    private void PlanDrops(MenuCatalog catalog)
    {
        drops.Clear();
        for (int chest = 0; chest < haul.ChestCount; chest++)
        {
            if (haul.IsSkinChest(chest)) continue;
            IReadOnlyList<ChestReward> content = haul.ContentOf(chest);
            for (int i = 0; i < content.Count; i++) AddDrop(chest, i, content[i]);
        }
        for (int i = 0; i < fallers.Length; i++)
        {
            fallers[i].gameObject.SetActive(false);
            if (i < drops.Count) fallers[i].sprite = ChestRewardArt.IconFor(haul.Items[drops[i].Item], catalog);
        }
    }

    private void AddDrop(int chest, int order, ChestReward reward)
    {
        drops.Add(new Drop
        {
            From = ChestLayout.Chest(chest, haul.ChestCount),
            Item = haul.ItemIndex(reward),
            Amount = reward.Amount,
            Start = REWARD_GAP * order + CHEST_GAP * chest
        });
    }

    private void Fall(int index, float since)
    {
        if (index >= drops.Count) return;
        Drop drop = drops[index];
        float k = Mathf.Clamp01((since - drop.Start) / FALL_SECONDS);
        float bounce = Mathf.Clamp01((since - drop.Start - FALL_SECONDS) / BOUNCE_SECONDS);
        if (k >= 1f)
        {
            shown[drop.Item] += drop.Amount;
            landed++;
        }
        fallers[index].gameObject.SetActive(k > 0f && bounce < 1f);
        float x = Mathf.Lerp(drop.From.x, SlotX(drop.Item), k);
        float toss = TOSS_HEIGHT * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.4f)) * (1f - k);
        float y = Mathf.Lerp(drop.From.y, floorY, k * k) + toss + BOUNCE_HEIGHT * Mathf.Sin(Mathf.PI * bounce);
        fallers[index].rectTransform.anchoredPosition = new Vector2(x, y);
        fallers[index].rectTransform.localScale = Vector3.one * (0.7f + 0.3f * k);
    }

    private void ShowSlot(int index, float y)
    {
        slots[index].gameObject.SetActive(shown[index] > 0);
        slots[index].anchoredPosition = new Vector2(SlotX(index), y);
        amounts[index].text = ChestRewardArt.LabelFor(haul.Items[index].Kind, shown[index]);
    }

    private float SlotY(float sinceSummary)
    {
        float target = haul.SkinCount > 0 ? summaryWithSkinsY : summaryY;
        return Mathf.SmoothStep(floorY, target, sinceSummary / GLIDE_SECONDS);
    }

    private float SlotX(int index) => (index - (haul.Items.Count - 1) * 0.5f) * spacing;
}
