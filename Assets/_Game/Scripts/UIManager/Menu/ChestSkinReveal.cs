using TMPro;
using UnityEngine;
using UnityEngine.UI;

// A rare skin rises out of the chest as a dark silhouette, flashes into colour, and its
// name is announced. Pure functions of the time since the lid opened.
public sealed class ChestSkinReveal : MonoBehaviour
{
    [SerializeField] private RectTransform root;
    [SerializeField] private Image silhouette;
    [SerializeField] private Image portrait;
    [SerializeField] private RectTransform titleRect;
    [SerializeField] private TMP_Text nameLabel;
    [SerializeField] private Color silhouetteColor = new Color(0.02f, 0.07f, 0.14f, 1f);
    [SerializeField, Min(0.01f)] private float riseSeconds = 1.1f;
    [SerializeField, Min(0.01f)] private float revealSeconds = 0.25f;
    [SerializeField] private float startHeight = -120f;
    [SerializeField] private float endHeight = 200f;

    public float TotalSeconds => riseSeconds + revealSeconds + 1.4f;

    public void Show(MenuSkinOffer skin)
    {
        silhouette.sprite = skin.Portrait;
        portrait.sprite = skin.Portrait;
        portrait.color = skin.Tint;
        nameLabel.text = skin.DisplayName;
        Animate(-1f);
    }

    public void Animate(float secondsSinceOpen)
    {
        float rise = Mathf.Clamp01(secondsSinceOpen / riseSeconds);
        float eased = 1f - (1f - rise) * (1f - rise);
        float reveal = Mathf.Clamp01((secondsSinceOpen - riseSeconds + 0.05f) / revealSeconds);
        root.anchoredPosition = new Vector2(0f, Mathf.Lerp(startHeight, endHeight, eased));
        float punch = 1f + 0.18f * Mathf.Sin(reveal * Mathf.PI);
        root.localScale = Vector3.one * (secondsSinceOpen < 0f ? 0f : Mathf.Lerp(0.3f, 1.1f, eased) * punch);
        silhouette.color = new Color(silhouetteColor.r, silhouetteColor.g, silhouetteColor.b, 1f - reveal);
        Color tint = portrait.color;
        tint.a = reveal;
        portrait.color = tint;
        titleRect.localScale = Vector3.one * Pop((secondsSinceOpen - riseSeconds - 0.3f) / 0.45f);
        Color label = nameLabel.color;
        label.a = Mathf.Clamp01((secondsSinceOpen - riseSeconds - 0.7f) / 0.4f);
        nameLabel.color = label;
    }

    private static float Pop(float t)
    {
        if (t <= 0f) return 0f;
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = Mathf.Clamp01(t) - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
