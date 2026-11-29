using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The tank page: shows one swimming baby for each earned (as many as there is room for),
// the coins waiting to be collected and the Collect button.
public sealed class TankView : MonoBehaviour
{
    [SerializeField] private RectTransform swimArea;
    [SerializeField] private TankFish[] fish;
    [SerializeField] private GameObject emptyState;
    [SerializeField] private TMP_Text readyText;
    [SerializeField] private Button collectButton;
    [SerializeField] private TankCoinFlight coinFlight;
    [SerializeField] private CanvasGroup newBabyToast;
    [SerializeField, Min(0.1f)] private float toastSeconds = 1.8f;
    private const float REFRESH_SECONDS = 0.5f;
    private readonly List<Vector3> sources = new List<Vector3>();
    private RectTransform coinTarget;
    private Action<int> showWallet;
    private float nextRefresh;
    private float toastStart = float.NegativeInfinity;
    private int shown;

    // The coin bar lives outside this page, so the menu hands it over.
    public void Connect(RectTransform walletTarget, Action<int> wallet)
    {
        coinTarget = walletTarget;
        showWallet = wallet;
    }

    void Awake()
    {
        collectButton.onClick.AddListener(Collect);
    }

    void OnDestroy()
    {
        collectButton.onClick.RemoveListener(Collect);
    }

    void OnEnable()
    {
        newBabyToast.alpha = 0f;
        Refresh();
    }

    void Update()
    {
        float time = Time.unscaledTime;
        if (time >= nextRefresh) Refresh();
        Vector2 area = swimArea.rect.size;
        for (int i = 0; i < shown; i++) fish[i].Swim(time, area);
        AnimateToast(time);
    }

    private void Refresh()
    {
        float time = Time.unscaledTime;
        nextRefresh = time + REFRESH_SECONDS;
        shown = Mathf.Min(BabyTank.Babies, fish.Length);
        int ready = BabyTank.ReadyCoins;
        int share = shown > 0 ? ready / shown : 0;
        for (int i = 0; i < fish.Length; i++)
        {
            fish[i].SetVisible(i < shown);
            if (i < shown) fish[i].ShowCoins(share);
        }
        WelcomeNewBabies(time);
        emptyState.SetActive(shown == 0);
        readyText.text = ready.ToString();
        collectButton.interactable = ready > 0 && !coinFlight.IsPlaying;
    }

    // Babies not seen before swim in from the side, with a short message.
    private void WelcomeNewBabies(float time)
    {
        int seen = BabyTank.SeenBabies;
        if (shown <= seen) return;
        for (int i = seen; i < shown; i++) fish[i].Enter(time);
        toastStart = time;
        BabyTank.SeenBabies = shown;
    }

    private void AnimateToast(float time)
    {
        float progress = (time - toastStart) / toastSeconds;
        bool showing = progress >= 0f && progress < 1f;
        newBabyToast.alpha = showing ? Mathf.Clamp01(Mathf.Min(progress, 1f - progress) * 5f) : 0f;
    }

    private void Collect()
    {
        SoundManager.Ins.PlayButtonSound();
        int walletBefore = MenuPlayerProgress.Coins;
        int collected = BabyTank.Collect();
        if (collected == 0) return;
        sources.Clear();
        for (int i = 0; i < shown; i++) sources.Add(fish[i].WorldPosition);
        coinFlight.Play(sources, coinTarget, collected, walletBefore, showWallet);
        Refresh();
    }
}
