using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The power-ups and hearts a chest gives: each pops out of the chest along an arc and floats
// in place with its amount. Pure functions of the time since the lid opened.
public sealed class ChestRewardDisplay : MonoBehaviour
{
    [SerializeField] private RectTransform[] slots;
    [SerializeField] private Image[] icons;
    [SerializeField] private TMP_Text[] amounts;
    [SerializeField] private float targetHeight = 330f;
    [SerializeField, Min(0f)] private float spacing = 300f;
    [SerializeField, Min(0f)] private float arcHeight = 180f;
    [SerializeField, Min(0f)] private float staggerSeconds = 0.16f;
    [SerializeField, Min(0.01f)] private float flightSeconds = 0.65f;
    private int count;
    private bool[] popped;

    public float TotalSeconds => 0.25f + staggerSeconds * (slots.Length - 1) + flightSeconds;

    public void Show(List<ChestReward> rewards, MenuCatalog catalog)
    {
        count = rewards.Count;
        popped = new bool[slots.Length];
        for (int i = 0; i < count; i++)
        {
            icons[i].sprite = IconFor(rewards[i], catalog);
            amounts[i].text = rewards[i].Kind == ChestRewardKind.Coin
                ? $"+{rewards[i].Amount}" : $"x{rewards[i].Amount}";
        }
        Animate(-1f, Vector2.zero);
    }

    public void Animate(float secondsSinceOpen, Vector2 origin)
    {
        for (int i = 0; i < slots.Length; i++)
        {
            float progress = i < count
                ? Mathf.Clamp01((secondsSinceOpen - 0.25f - staggerSeconds * i) / flightSeconds)
                : 0f;
            Vector2 target = new Vector2((i - (count - 1) * 0.5f) * spacing, targetHeight);
            float spread = 1f - (1f - progress) * (1f - progress);
            Vector2 position = Vector2.Lerp(origin, target, spread) + Vector2.up * (Mathf.Sin(progress * Mathf.PI) * arcHeight);
            position.y += Mathf.Sin(secondsSinceOpen * 5f + i) * 8f * progress;
            slots[i].anchoredPosition = position;
            slots[i].localScale = Vector3.one * (progress <= 0f ? 0f : PopScale(progress));
            slots[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(secondsSinceOpen * 6f + i) * 5f * progress);
            if (progress > 0f && !popped[i]) Pop(i);
        }
    }

    private static Sprite IconFor(ChestReward reward, MenuCatalog catalog)
    {
        if (reward.Kind == ChestRewardKind.Heart) return catalog.HeartIcon;
        return reward.Kind == ChestRewardKind.Coin
            ? catalog.CoinIcon : catalog.GetPowerUp(reward.PowerUp).Icon;
    }

    // Each reward pops with a sound that climbs with the one before it.
    private void Pop(int index)
    {
        popped[index] = true;
        SoundManager.Ins.PlaySound(GameConstants.REWARD_POP_SOUND, 1f + 0.07f * index, 1f);
    }

    private static float PopScale(float progress)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = progress - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
