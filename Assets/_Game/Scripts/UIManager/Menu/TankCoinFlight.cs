using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Collected coins burst out around the babies and fade away while the coin bar counts up.
// The coins are already in the wallet; this only shows it. Runs on unscaled time.
public sealed class TankCoinFlight : MonoBehaviour
{
    [SerializeField] private Image[] coins;
    [SerializeField, Min(0.1f)] private float burstSeconds = 0.65f;
    [SerializeField, Min(0f)] private float burstRadius = 150f;
    [SerializeField, Min(0f)] private float dropDistance = 70f;
    [SerializeField, Min(0.01f)] private float countGapSeconds = 0.055f;
    private const int COINS_PER_FISH = 3;
    private const int MIN_COINS = 8;
    // Turning each coin by the golden angle spreads them evenly around a baby.
    private const float SPREAD_DEGREES = 137.5f;
    private const float STAGGER_SECONDS = 0.01f;
    private const float FADE_START = 0.6f;
    private Vector3[] starts;
    private Vector3[] throws;
    private Action<int> showWallet;
    private int count;
    private int ticks;
    private int walletBefore;
    private int amount;
    private float elapsed;

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        starts = new Vector3[coins.Length];
        throws = new Vector3[coins.Length];
        for (int i = 0; i < coins.Length; i++) coins[i].gameObject.SetActive(false);
    }

    // Leaving the page mid-burst shows the final wallet at once.
    void OnDisable()
    {
        if (IsPlaying) Finish();
    }

    public void Play(List<Vector3> sources, int collected, int walletStart, Action<int> wallet)
    {
        showWallet = wallet;
        amount = collected;
        walletBefore = walletStart;
        count = Mathf.Min(Mathf.Clamp(sources.Count * COINS_PER_FISH, MIN_COINS, coins.Length), collected);
        ticks = 0;
        elapsed = 0f;
        IsPlaying = true;
        showWallet(walletBefore);
        for (int i = 0; i < count; i++) Aim(i, sources[i % sources.Count]);
    }

    private void Aim(int index, Vector3 source)
    {
        Vector3 direction = Quaternion.Euler(0f, 0f, index * SPREAD_DEGREES) * Vector3.up;
        float distance = burstRadius * UnityEngine.Random.Range(0.6f, 1f);
        starts[index] = source;
        throws[index] = transform.TransformVector(direction * distance);
    }

    void Update()
    {
        if (!IsPlaying) return;
        elapsed += Time.unscaledDeltaTime;
        for (int i = 0; i < count; i++) Move(i);
        while (ticks < count && elapsed >= ticks * countGapSeconds) Tick();
        bool burstDone = elapsed >= burstSeconds + count * STAGGER_SECONDS;
        if (burstDone && ticks >= count) Finish();
    }

    // Out fast and slowing down, then sinking a little as it fades.
    private void Move(int index)
    {
        float progress = Mathf.Clamp01((elapsed - index * STAGGER_SECONDS) / burstSeconds);
        Image coin = coins[index];
        coin.gameObject.SetActive(progress > 0f && progress < 1f);
        float rest = 1f - progress;
        float spread = 1f - rest * rest * rest;
        Vector3 sink = transform.TransformVector(Vector3.down * (dropDistance * progress * progress));
        coin.rectTransform.position = starts[index] + throws[index] * spread + sink;
        coin.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, progress * 4f);
        coin.canvasRenderer.SetAlpha(1f - Mathf.InverseLerp(FADE_START, 1f, progress));
    }

    private void Tick()
    {
        ticks++;
        showWallet(walletBefore + Mathf.RoundToInt(amount * (ticks / (float)count)));
        SoundManager.Ins.PlaySound(GameConstants.COIN_SOUND, 1f + 0.02f * ticks, 0.6f);
    }

    private void Finish()
    {
        IsPlaying = false;
        for (int i = 0; i < coins.Length; i++) coins[i].gameObject.SetActive(false);
        showWallet(walletBefore + amount);
    }
}
