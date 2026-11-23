using System;
using UnityEngine;

// A stream of coins flying from the reward to the wallet, one after another. It is the one
// clock for the whole payout: `launched` is called as each coin leaves the reward (the number
// goes down and the coin sounds) and `landed` as it reaches the wallet (the wallet goes up).
// It drives the seven flying coins itself each frame, over what the claim animation writes.
[Serializable]
public sealed class WinCoinStream
{
    [SerializeField] private RectTransform[] coins;
    [SerializeField] private CanvasGroup[] groups;
    [SerializeField] private Vector2 launchPoint = new Vector2(0.386f, 0.284f);
    [SerializeField] private Vector2 landingPoint = new Vector2(0.755f, 0.953f);
    [SerializeField, Min(0.1f)] private float flightSeconds = 0.7f;
    [SerializeField, Min(0f)] private float firstLaunch;
    [SerializeField] private float arcWidth = 90f;
    [SerializeField, Range(0.01f, 0.2f)] private float edgeFade = 0.04f;

    private Action<int> launched;
    private Action<int> landed;
    private float clock;
    private int totalCoins;
    private int launchedCount;
    private int landedCount;
    private bool isActive;

    // Whether any coin is still to land.
    public bool IsFlying => isActive && landedCount < totalCoins;

    // The seven coin objects take turns, so a new coin leaves every flight / 7 seconds.
    public float LaunchGap => flightSeconds / coins.Length;

    // Coin number n leaves at firstLaunch + n * gap and lands a flight later.
    public void Begin(int coinCount, Action<int> launchedCallback, Action<int> landedCallback)
    {
        clock = 0f;
        totalCoins = coinCount;
        launchedCount = 0;
        landedCount = 0;
        launched = launchedCallback;
        landed = landedCallback;
        isActive = true;
    }

    public void Reset()
    {
        isActive = false;
        foreach (CanvasGroup group in groups) group.alpha = 0f;
    }

    public void Advance(float deltaTime)
    {
        if (!isActive) return;
        clock += deltaTime;
        while (launchedCount < totalCoins && clock >= firstLaunch + launchedCount * LaunchGap) launched(launchedCount++);
        while (landedCount < totalCoins && clock >= LandingTime(landedCount)) landed(landedCount++);
        float sinceFirst = clock - firstLaunch;
        int inFlight = sinceFirst < 0f ? 0 : Mathf.Min(totalCoins, Mathf.FloorToInt(sinceFirst / LaunchGap) + 1);
        for (int i = 0; i < coins.Length; i++) Place(i, sinceFirst, inFlight);
    }

    private float LandingTime(int coinNumber)
    {
        return firstLaunch + coinNumber * LaunchGap + flightSeconds;
    }

    // Coin object i carries coin numbers i, i + 7, i + 14 ...; the latest one launched is in the air.
    private void Place(int index, float sinceFirst, int launched)
    {
        if (launched <= index)
        {
            groups[index].alpha = 0f;
            return;
        }
        int coinNumber = index + coins.Length * ((launched - 1 - index) / coins.Length);
        float progress = (sinceFirst - coinNumber * LaunchGap) / flightSeconds;
        if (progress >= 1f)
        {
            groups[index].alpha = 0f;
            return;
        }
        Vector2 anchor = Vector2.Lerp(launchPoint, landingPoint, progress);
        coins[index].anchorMin = anchor;
        coins[index].anchorMax = anchor;
        Vector2 offset = coins[index].anchoredPosition;
        offset.x = Mathf.Sin(progress * Mathf.PI) * arcWidth;
        coins[index].anchoredPosition = offset;
        groups[index].alpha = Mathf.Min(1f, progress / edgeFade, (1f - progress) / edgeFade);
    }
}
