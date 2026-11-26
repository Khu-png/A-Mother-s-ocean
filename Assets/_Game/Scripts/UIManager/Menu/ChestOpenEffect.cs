using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Opening a gift chest. The chest pops up and shakes harder and harder;
// then the chest bursts in a flash of light, swelling and fading away, and either power-ups and hearts pop out and float (common),
// or a rare skin rises out of a pillar of light. Everything fades away together under one
// master alpha. Runs on unscaled time so it also works while the game is paused.
public sealed class ChestOpenEffect : MonoBehaviour
{
    // The recording peaks about this long after it starts, so it starts this early.
    private const float OPEN_SOUND_LEAD = 0.08f;
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image dim;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.6f;
    [SerializeField] private RectTransform stage;
    [SerializeField] private RectTransform chest;
    [SerializeField] private Image chestImage;
    [SerializeField] private Image glow;
    [SerializeField] private Image halo;
    [SerializeField] private Image beam;
    [SerializeField] private Image flash;
    [SerializeField] private Image[] sparkles;
    [SerializeField] private ChestRewardDisplay rewardDisplay;
    [SerializeField] private ChestSkinReveal skinReveal;
    [SerializeField, Min(0f)] private float burstScale = 0.35f;
    [SerializeField, Min(0.01f)] private float burstSeconds = 0.3f;
    [SerializeField, Min(0f)] private float sparkleDistance = 340f;
    [SerializeField, Min(0.01f)] private float appearSeconds = 0.3f;
    [SerializeField, Min(0.01f)] private float windUpSeconds = 0.25f;
    [SerializeField, Min(0.05f)] private float tickSeconds = 0.14f;
    [SerializeField, Min(0f)] private float openPunch = 0.06f;
    [SerializeField, Min(0.1f)] private float shakeSeconds = 1f;
    [SerializeField, Min(0.1f)] private float rareShakeSeconds = 1.7f;
    [SerializeField, Min(0f)] private float holdSeconds = 1.2f;
    [SerializeField, Min(0.01f)] private float fadeSeconds = 0.5f;
    private float elapsed;
    private bool rare;
    private bool opened;
    private int lastTick;

    public bool IsPlaying { get; private set; }

    private float ShakeLength => rare ? rareShakeSeconds : shakeSeconds;
    private float ShakeStart => appearSeconds + windUpSeconds;
    private float OpenTime => ShakeStart + ShakeLength;
    private float FadeStart => OpenTime + (rare ? skinReveal.TotalSeconds : rewardDisplay.TotalSeconds) + holdSeconds;

    void Update()
    {
        if (!IsPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        Apply(elapsed);
        if (elapsed >= FadeStart + fadeSeconds) Stop();
    }

    void OnDisable()
    {
        Stop();
    }

    // The rewards are already kept; this only shows them.
    public void Play(List<ChestReward> rewards, MenuCatalog catalog)
    {
        rare = rewards[0].Kind == ChestRewardKind.Skin;
        if (rare) skinReveal.Show(catalog.GetSkin(rewards[0].SkinId));
        else rewardDisplay.Show(rewards, catalog);
        rewardDisplay.gameObject.SetActive(!rare);
        skinReveal.gameObject.SetActive(rare);
        elapsed = 0f;
        opened = false;
        lastTick = -1;
        IsPlaying = true;
        gameObject.SetActive(true);
        Apply(0f);
    }

    public void Stop()
    {
        IsPlaying = false;
        gameObject.SetActive(false);
    }

    private void Apply(float time)
    {
        float sinceOpen = time - OpenTime;
        rootGroup.alpha = 1f - Mathf.Clamp01((time - FadeStart) / fadeSeconds);
        SetDim(time);
        ApplyChest(time, sinceOpen);
        ApplyLight(time, sinceOpen);
        stage.localScale = Vector3.one * (1f + (sinceOpen < 0f ? 0f : openPunch * Mathf.Exp(-9f * sinceOpen) * Mathf.Cos(26f * sinceOpen)));
        TickWhileShaking(time, sinceOpen);
        SparkleBurst.Apply(sparkles, sinceOpen, sparkleDistance, Vector2.zero);
        if (rare) skinReveal.Animate(sinceOpen);
        else rewardDisplay.Animate(sinceOpen, Vector2.zero);
        if (!opened && sinceOpen >= -OPEN_SOUND_LEAD) Open();
    }

    // A tick for every beat of the shake, climbing in pitch as it gets wilder.
    private void TickWhileShaking(float time, float sinceOpen)
    {
        if (time < ShakeStart || sinceOpen >= 0f) return;
        int tick = Mathf.FloorToInt((time - ShakeStart) / tickSeconds);
        if (tick <= lastTick) return;
        lastTick = tick;
        float wild = Mathf.Clamp01((time - ShakeStart) / ShakeLength);
        SoundManager.Ins.PlaySound(GameConstants.BUTTON_SOUND, 0.8f + 0.8f * wild, 0.5f);
    }

    private void Open()
    {
        opened = true;
        SoundManager.Ins.PlaySound(GameConstants.CHEST_OPEN_SOUND, rare ? 0.9f : 1f, 1f);
    }

    private void SetDim(float time)
    {
        Color color = dim.color;
        color.a = dimAlpha * (rare ? 1.3f : 1f) * Mathf.Clamp01(time / appearSeconds);
        dim.color = color;
    }

    // Pops up, shakes harder and harder, then bursts: it swells and fades as the light breaks out.
    private void ApplyChest(float time, float sinceOpen)
    {
        float appear = Mathf.Clamp01(time / appearSeconds);
        float shake = Mathf.Clamp01((time - ShakeStart) / ShakeLength);
        float strength = (2f + shake * (rare ? 10f : 7f)) * (sinceOpen < 0f ? 1f : 0f);
        float crouch = Mathf.Sin(Mathf.Clamp01((time - appearSeconds) / windUpSeconds) * Mathf.PI);
        Vector3 windUp = new Vector3(1f + 0.06f * crouch, 1f - 0.14f * crouch, 1f);
        chest.localScale = windUp * (EaseOutBack(appear) * (1f + 0.06f * shake)) * BurstScale(sinceOpen);
        chest.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 38f) * strength);
        chest.anchoredPosition = new Vector2(Mathf.Sin(time * 47f) * strength * 0.6f, 0f);
        float vanish = sinceOpen < 0f ? 0f : Mathf.Clamp01(sinceOpen / burstSeconds);
        chestImage.color = new Color(1f, 1f, 1f, 1f - vanish);
    }

    private float BurstScale(float sinceOpen)
    {
        if (sinceOpen < 0f) return 1f;
        float swell = Mathf.Clamp01(sinceOpen / burstSeconds);
        return 1f + burstScale * (1f - (1f - swell) * (1f - swell));
    }

    private void ApplyLight(float time, float sinceOpen)
    {
        float burstGlow = sinceOpen < 0f ? 0f : Mathf.Exp(-1.6f * sinceOpen);
        glow.color = new Color(1f, 0.95f, 0.65f, burstGlow * (0.9f + 0.1f * Mathf.Sin(time * 9f)));
        float flashAlpha = sinceOpen < 0f ? 0f : (rare ? 1f : 0.85f) * Mathf.Exp(-sinceOpen * (rare ? 4f : 8f));
        flash.color = new Color(1f, 1f, 1f, flashAlpha);
        float grow = sinceOpen < 0f ? 0f : Mathf.SmoothStep(0f, 1f, sinceOpen / 0.5f);
        halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, grow);
        halo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -time * 40f);
        halo.color = new Color(1f, 1f, 1f, grow);
        float pillar = sinceOpen < 0f ? 0f : (rare ? 0.45f : 0.28f) * grow * (0.85f + 0.15f * Mathf.Sin(time * 11f));
        beam.color = new Color(1f, 0.93f, 0.62f, pillar);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
