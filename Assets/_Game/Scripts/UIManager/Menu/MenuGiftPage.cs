using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Opening a chest rolls what is inside and keeps it at once, then ChestOpenEffect shows it.
public sealed class MenuGiftPage : MonoBehaviour
{
    [SerializeField] private GameObject[] rewardStateElements;
    [SerializeField] private GameObject noRewardState;
    [SerializeField] private Button openButton;
    [SerializeField] private TMP_Text openButtonLabel;
    [SerializeField] private ChestOpenEffect openEffect;
    private MenuCatalog catalog;

    public void Initialize(MenuCatalog menuCatalog)
    {
        catalog = menuCatalog;
        openButton.onClick.AddListener(OpenGift);
        Refresh();
    }

    public void Refresh()
    {
        bool available = MenuPlayerProgress.Chests > 0;
        for (int i = 0; i < rewardStateElements.Length; i++)
            rewardStateElements[i].SetActive(available);
        noRewardState.SetActive(!available);
        openButton.interactable = available && catalog.GiftRewardsEnabled;
        openButtonLabel.text = catalog.GiftRewardsEnabled
            ? $"Open x{MenuPlayerProgress.Chests}"
            : "Unavailable";
    }

    void OnDestroy()
    {
        openButton.onClick.RemoveListener(OpenGift);
    }

    private void OpenGift()
    {
        List<ChestReward> rewards = catalog.ChestLoot.Roll(catalog.Skins);
        MenuPlayerProgress.OpenChest(rewards);
        StartCoroutine(PlayOpening(rewards));
    }

    private IEnumerator PlayOpening(List<ChestReward> rewards)
    {
        openButton.interactable = false;
        openButtonLabel.text = "Opening...";
        openEffect.Play(rewards, catalog);
        while (openEffect.IsPlaying) yield return null;
        Refresh();
    }
}
