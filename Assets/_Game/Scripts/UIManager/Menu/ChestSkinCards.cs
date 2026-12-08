using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The skins won, as cards in the summary, arranged and sized by how many there are.
public sealed class ChestSkinCards : MonoBehaviour
{
    private const float POP_SECONDS = 0.35f;
    private const float POP_GAP = 0.08f;

    [SerializeField] private RectTransform[] cards;
    [SerializeField] private Image[] portraits;
    [SerializeField] private TMP_Text[] names;
    [SerializeField, Min(1f)] private float cardWidth = 420f;
    private int count;

    public void Show(ChestHaul haul, MenuCatalog catalog)
    {
        count = haul.SkinCount;
        for (int i = 0; i < cards.Length; i++)
        {
            cards[i].gameObject.SetActive(i < count);
            if (i >= count) continue;
            MenuSkinOffer skin = catalog.GetSkin(haul.SkinId(i));
            portraits[i].sprite = skin.Portrait;
            portraits[i].color = skin.Tint;
            names[i].text = skin.DisplayName;
            cards[i].anchoredPosition = ChestLayout.Card(i, count);
        }
    }

    public void Animate(float sinceSummary)
    {
        for (int i = 0; i < count; i++)
        {
            float pop = Mathf.Clamp01((sinceSummary - 0.2f - POP_GAP * i) / POP_SECONDS);
            float scale = pop * (1f + 0.25f * Mathf.Sin(pop * Mathf.PI));
            cards[i].localScale = Vector3.one * (scale * ChestLayout.CardSize(count) / cardWidth);
        }
    }
}
