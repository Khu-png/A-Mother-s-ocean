using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The skins won, all at once: each rises as a dark shape in its own light, flashes into
// colour and shows its name.
public sealed class ChestSkinShowcase : MonoBehaviour
{
    private const float RISE_SECONDS = 0.7f;
    private const float REVEAL_FROM = 0.65f;
    private const float REVEAL_SECONDS = 0.25f;

    [SerializeField] private RectTransform[] entries;
    [SerializeField] private Image[] halos;
    [SerializeField] private RectTransform[] figures;
    [SerializeField] private Image[] silhouettes;
    [SerializeField] private Image[] portraits;
    [SerializeField] private TMP_Text[] names;
    [SerializeField] private Color silhouetteColor = new Color(0.02f, 0.07f, 0.14f, 1f);
    private int count;

    public void Show(ChestHaul haul, MenuCatalog catalog)
    {
        count = haul.SkinCount;
        for (int i = 0; i < entries.Length; i++)
        {
            entries[i].gameObject.SetActive(i < count);
            if (i >= count) continue;
            MenuSkinOffer skin = catalog.GetSkin(haul.SkinId(i));
            silhouettes[i].sprite = skin.Portrait;
            portraits[i].sprite = skin.Portrait;
            portraits[i].color = skin.Tint;
            names[i].text = skin.DisplayName;
            entries[i].anchoredPosition = ChestLayout.Skin(i, count);
            entries[i].localScale = Vector3.one * (ChestLayout.SkinSize(count) / ChestLayout.SkinSize(1));
        }
    }

    public void Animate(float since)
    {
        float rise = Mathf.Clamp01(since / RISE_SECONDS);
        float eased = 1f - (1f - rise) * (1f - rise);
        float reveal = Mathf.Clamp01((since - REVEAL_FROM) / REVEAL_SECONDS);
        float grow = Mathf.Clamp01(since / 0.4f);
        for (int i = 0; i < count; i++) Animate(i, eased, reveal, grow, since);
    }

    private void Animate(int index, float eased, float reveal, float grow, float since)
    {
        halos[index].color = new Color(1f, 1f, 1f, grow);
        halos[index].rectTransform.localScale = Vector3.one * (0.4f + 0.6f * grow);
        halos[index].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -since * 40f);
        figures[index].anchoredPosition = new Vector2(0f, -90f * (1f - eased));
        figures[index].localScale = Vector3.one * (0.3f + 0.7f * eased + 0.18f * Mathf.Sin(reveal * Mathf.PI));
        silhouettes[index].color = new Color(silhouetteColor.r, silhouetteColor.g, silhouetteColor.b, 1f - reveal);
        Color tint = portraits[index].color;
        tint.a = reveal;
        portraits[index].color = tint;
        names[index].alpha = Mathf.Clamp01((since - 1.2f) / 0.4f);
    }
}
