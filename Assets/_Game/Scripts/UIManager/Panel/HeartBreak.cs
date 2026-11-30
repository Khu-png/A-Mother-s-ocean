using System;
using UnityEngine;
using UnityEngine.UI;

// Replaying costs a heart: it pops in above the button, shudders, cracks and falls apart,
// then the screen closes to black and the caller goes on. The black cover also swallows taps
// while it plays. Unscaled time.
public sealed class HeartBreak : MonoBehaviour
{
    [SerializeField] private RectTransform whole;
    [SerializeField] private Image crack;
    [SerializeField] private CanvasGroup halvesGroup;
    [SerializeField] private RectTransform leftHalf;
    [SerializeField] private RectTransform rightHalf;
    [SerializeField] private CanvasGroup sparkGroup;
    [SerializeField] private RectTransform[] sparks;
    [SerializeField] private Image cover;
    [Header("Timing, in seconds from the button press")]
    [SerializeField, Min(0f)] private float appearAt = 0.12f;
    [SerializeField, Min(0.01f)] private float popSeconds = 0.35f;
    [SerializeField, Min(0f)] private float shudderAt = 0.57f;
    [SerializeField, Min(0f)] private float crackAt = 0.87f;
    [SerializeField, Min(0f)] private float breakAt = 1.07f;
    [SerializeField, Min(0.01f)] private float fallSeconds = 0.9f;
    [SerializeField, Min(0f)] private float coverAt = 1.7f;
    [SerializeField, Min(0.01f)] private float coverSeconds = 0.35f;
    [SerializeField, Min(0f)] private float doneAt = 2.15f;
    [Header("Movement, in canvas pixels")]
    [SerializeField, Min(0f)] private float shudderPixels = 7f;
    [SerializeField] private Vector2 splitSpeed = new Vector2(120f, 40f);
    [SerializeField, Min(0f)] private float gravity = 260f;
    [SerializeField, Min(0f)] private float spinDegrees = 75f;
    [SerializeField, Min(0f)] private float sparkDistance = 190f;
    [Header("Sound")]
    // The game's cracking and breaking sounds, pitched up so they ring thinner than ice.
    [SerializeField, Range(0f, 1f)] private float soundVolume = 0.85f;
    [SerializeField, Range(0.5f, 2f)] private float crackPitch = 1.2f;
    [SerializeField, Range(0.5f, 2f)] private float breakPitch = 1.12f;
    private Vector2[] sparkDirections;
    private Action finished;
    private float elapsed;

    void Awake()
    {
        sparkDirections = new Vector2[sparks.Length];
        for (int i = 0; i < sparks.Length; i++) sparkDirections[i] = sparks[i].anchoredPosition;
    }

    // Plays once and then calls onFinished.
    public void Play(Action onFinished)
    {
        finished = onFinished;
        elapsed = 0f;
        gameObject.SetActive(true);
        Apply();
    }

    // Closes at once without calling back.
    public void Hide()
    {
        gameObject.SetActive(false);
    }

    void Update()
    {
        float before = elapsed;
        elapsed += Time.unscaledDeltaTime;
        PlayDueSounds(before);
        Apply();
        if (elapsed < doneAt) return;
        Hide();
        finished();
    }

    // Each sound plays in the frame the clock passes its moment.
    private void PlayDueSounds(float before)
    {
        if (before < crackAt && elapsed >= crackAt)
            SoundManager.Ins.PlaySound(GameConstants.ICE_CRACK_SOUND, crackPitch, soundVolume);
        if (before < breakAt && elapsed >= breakAt)
            SoundManager.Ins.PlaySound(GameConstants.ICE_BREAK_SOUND, breakPitch, soundVolume);
    }

    private void Apply()
    {
        bool broken = elapsed >= breakAt;
        whole.gameObject.SetActive(elapsed >= appearAt && !broken);
        halvesGroup.gameObject.SetActive(broken);
        sparkGroup.gameObject.SetActive(broken);
        if (broken) FallApart();
        else Shudder();
        Color color = cover.color;
        color.a = Mathf.Clamp01((elapsed - coverAt) / coverSeconds);
        cover.color = color;
    }

    private void Shudder()
    {
        float pop = Mathf.Clamp01((elapsed - appearAt) / popSeconds);
        whole.localScale = Vector3.one * EaseOutBack(pop);
        float strength = Mathf.InverseLerp(shudderAt, breakAt, elapsed);
        float shake = Mathf.Sin(elapsed * 80f) * shudderPixels * strength;
        whole.anchoredPosition = Vector2.right * shake;
        crack.fillAmount = Mathf.InverseLerp(crackAt, breakAt, elapsed);
    }

    private void FallApart()
    {
        float time = elapsed - breakAt;
        float fade = 1f - Mathf.Clamp01(time / fallSeconds);
        halvesGroup.alpha = fade;
        Throw(leftHalf, -1f, time);
        Throw(rightHalf, 1f, time);
        sparkGroup.alpha = 1f - Mathf.Clamp01(time / (fallSeconds * 0.55f));
        float reach = 50f + sparkDistance * time;
        for (int i = 0; i < sparks.Length; i++)
            sparks[i].anchoredPosition = sparkDirections[i].normalized * reach;
    }

    // side is -1 for the left half and 1 for the right one.
    private void Throw(RectTransform half, float side, float time)
    {
        float drop = splitSpeed.y * time + gravity * time * time;
        half.anchoredPosition = new Vector2(side * (12f + splitSpeed.x * time), -drop);
        half.localRotation = Quaternion.Euler(0f, 0f, -side * spinDegrees * time);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
