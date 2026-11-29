using UnityEngine;
using UnityEngine.UI;

// Brings the chest on the gift page to life without moving it much: it only floats very
// gently. While there is a chest to open, a halo turns behind it and sparkles twinkle around
// it; with none the halo stays faint. Runs on unscaled time.
public sealed class GiftChestIdle : MonoBehaviour
{
    [SerializeField] private RectTransform chest;
    [SerializeField] private Image halo;
    [SerializeField] private BannerAmbient ambient;
    [SerializeField] private GameObject sparkleRoot;
    [SerializeField, Min(0f)] private float bobPixels = 5f;
    [SerializeField, Min(0.1f)] private float bobPeriod = 3.6f;
    [SerializeField, Range(0f, 0.05f)] private float breathe = 0.006f;
    [SerializeField, Range(0f, 1f)] private float haloAlpha = 0.8f;
    [SerializeField, Range(0f, 1f)] private float quietHaloAlpha = 0.25f;
    [SerializeField] private float haloSpinDegrees = 18f;
    private const float CHECK_SECONDS = 0.4f;
    private Vector2 restPosition;
    private float nextCheck;
    private bool hasChest;

    void Awake()
    {
        restPosition = chest.anchoredPosition;
    }

    void OnEnable()
    {
        nextCheck = 0f;
        hasChest = false;
        sparkleRoot.SetActive(false);
    }

    void Update()
    {
        float time = Time.unscaledTime;
        if (time >= nextCheck) CheckChests(time);
        ApplyChest(time);
        ApplyHalo(time);
        ambient.Animate(time);
    }

    private void CheckChests(float time)
    {
        nextCheck = time + CHECK_SECONDS;
        bool available = MenuPlayerProgress.Chests > 0;
        if (available == hasChest) return;
        hasChest = available;
        sparkleRoot.SetActive(available);
    }

    private void ApplyChest(float time)
    {
        float wave = Mathf.Sin(time * Mathf.PI * 2f / bobPeriod);
        chest.anchoredPosition = restPosition + Vector2.up * (wave * bobPixels);
        chest.localScale = Vector3.one * (1f + wave * breathe);
    }

    private void ApplyHalo(float time)
    {
        halo.color = new Color(1f, 1f, 1f, hasChest ? haloAlpha : quietHaloAlpha);
        halo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -time * haloSpinDegrees);
        float size = (hasChest ? 1f : 0.8f) + 0.03f * Mathf.Sin(time * 1.8f);
        halo.rectTransform.localScale = Vector3.one * size;
    }
}
