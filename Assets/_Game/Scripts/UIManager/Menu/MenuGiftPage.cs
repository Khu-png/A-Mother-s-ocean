using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The chest and how many there are always show; with none, a message says how to get more.
// Opening one chest or up to five rolls what is inside and keeps it at once, then
// ChestOpenEffect shows it.
public sealed class MenuGiftPage : MonoBehaviour
{
    private const int BATCH_SIZE = 5;
    [SerializeField] private GameObject[] rewardStateElements;
    [SerializeField] private GameObject noRewardState;
    [SerializeField] private Button openButton;
    [SerializeField] private TMP_Text openButtonLabel;
    [SerializeField] private TMP_Text chestCountLabel;
    [SerializeField] private ChestOpenEffect openEffect;
    [SerializeField] private Button openBatchButton;
    [SerializeField] private TMP_Text openBatchLabel;
    private MenuCatalog catalog;
    private Action rewardsShown;

    // onRewardsShown lets the other pages catch up with what the chest gave.
    public void Initialize(MenuCatalog menuCatalog, Action onRewardsShown)
    {
        catalog = menuCatalog;
        rewardsShown = onRewardsShown;
        openButton.onClick.AddListener(OpenGift);
        openBatchButton.onClick.AddListener(OpenBatch);
        Refresh();
    }

    public void Refresh()
    {
        int chests = MenuPlayerProgress.Chests;
        bool available = chests > 0;
        chestCountLabel.text = $"x{chests}";
        for (int i = 0; i < rewardStateElements.Length; i++)
            rewardStateElements[i].SetActive(available);
        noRewardState.SetActive(!available);
        openButton.interactable = available && catalog.GiftRewardsEnabled;
        openButtonLabel.text = catalog.GiftRewardsEnabled ? "Open x1" : "Unavailable";
        openBatchButton.interactable = chests > 1 && catalog.GiftRewardsEnabled;
        openBatchLabel.text = $"Open x{(chests > 1 ? Mathf.Min(chests, BATCH_SIZE) : BATCH_SIZE)}";
    }

    void OnDestroy()
    {
        openButton.onClick.RemoveListener(OpenGift);
        openBatchButton.onClick.RemoveListener(OpenBatch);
    }

    private void OpenGift() => Open(1);

    private void OpenBatch() => Open(Mathf.Min(MenuPlayerProgress.Chests, BATCH_SIZE));

    private void Open(int count)
    {
        ChestHaul haul = ChestHaul.Open(catalog, count);
        LockButtons();
        openEffect.Play(haul, catalog);
        StartCoroutine(AfterOpening());
    }

    private void LockButtons()
    {
        openButton.interactable = false;
        openBatchButton.interactable = false;
    }

    private IEnumerator AfterOpening()
    {
        while (openEffect.IsPlaying) yield return null;
        Refresh();
        rewardsShown();
    }
}
