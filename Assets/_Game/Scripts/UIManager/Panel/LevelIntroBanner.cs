using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public sealed class LevelIntroStyle
{
    [SerializeField] private string title = "HARD";
    [SerializeField] private Color band = Color.white;
    [SerializeField] private Color dim = Color.black;
    [SerializeField] private Color titleShadow = Color.black;
    [SerializeField, Min(0f)] private float intensity = 1f;
    [SerializeField] private AudioClip sound;

    public AudioClip Sound => sound;
    public string Title => title;
    public Color Band => band;
    public Color Dim => dim;
    public Color TitleShadow => titleShadow;
    public float Intensity => intensity;
}

// The "HARD LEVEL" banner: the board dims, a slanted banner with a worried mother shark
// slides in and lands with a flash and a shake, holds, and fades out. One master alpha on
// the root hides the dim, the banner and every effect in a single even beat. Wind streaks
// blow across the banner the whole time. It starts once the loading cover is gone and
// calls back when it has faded, so the tutorial pages come after it. Its sound plays on a
// source on this object, so closing the banner early also silences it.
public sealed class LevelIntroBanner : MonoBehaviour
{
    [SerializeField] private CanvasGroup rootGroup;
    [SerializeField] private Image dim;
    [SerializeField] private Image flash;
    [SerializeField] private RectTransform slide;
    [SerializeField] private CanvasGroup slideGroup;
    [SerializeField] private Image glow;
    [SerializeField] private Image band;
    [SerializeField] private RectTransform streak;
    [SerializeField] private RectTransform mascot;
    [SerializeField] private RectTransform titleGroup;
    [SerializeField] private TextMeshProUGUI title;
    [SerializeField] private TextMeshProUGUI titleShadow;
    [SerializeField] private BannerAmbient ambient;
    [SerializeField] private BannerWind wind;
    [SerializeField] private AudioSource voice;
    [SerializeField] private LevelIntroStyle hardStyle;
    [SerializeField] private LevelIntroStyle superHardStyle;
    [SerializeField, Min(0.01f)] private float dimSeconds = 0.25f;
    [SerializeField, Min(0.01f)] private float slideInSeconds = 0.4f;
    [SerializeField, Min(0f)] private float holdSeconds = 1.4f;
    [SerializeField, Min(0.01f)] private float fadeOutSeconds = 0.45f;
    [SerializeField] private float slantDegrees = 3f;
    [SerializeField, Min(0f)] private float flutterPixels = 4f;
    [SerializeField, Min(0f)] private float trembleDegrees = 2f;
    [SerializeField, Min(0f)] private float trembleSpeed = 26f;
    [SerializeField, Min(0f)] private float shakePixels = 9f;
    [SerializeField, Min(0f)] private float flashAlpha = 0.5f;
    [SerializeField, Min(0f)] private float titlePop = 0.22f;
    [SerializeField, Min(0.01f)] private float streakSeconds = 0.6f;
    private LevelIntroStyle style;
    private Action finished;
    private bool running;
    private bool started;
    private float elapsed;

    void Update()
    {
        if (!running) return;
        if (!started)
        {
            if (LoadingManager.Ins.IsLoading || !GameManager.IsState(GameState.Gameplay)) return;
            started = true;
            PlaySound();
        }
        elapsed += Time.unscaledDeltaTime;
        Apply(elapsed);
        if (elapsed >= TotalSeconds) Complete();
    }

    void OnDisable()
    {
        Hide();
    }

    private float Landing => dimSeconds + slideInSeconds;
    private float SlideOutStart => Landing + holdSeconds;
    private float TotalSeconds => SlideOutStart + fadeOutSeconds;
    private float Fade(float time) => 1f - Mathf.Clamp01((time - SlideOutStart) / fadeOutSeconds);

    // Waits for the loading cover to go, plays once, then calls onFinished.
    public void Play(LevelDifficulty difficulty, Action onFinished)
    {
        style = difficulty == LevelDifficulty.SuperHard ? superHardStyle : hardStyle;
        band.color = style.Band;
        title.text = style.Title;
        titleShadow.text = style.Title;
        titleShadow.color = style.TitleShadow;
        finished = onFinished;
        running = true;
        started = false;
        elapsed = 0f;
        gameObject.SetActive(true);
        Apply(0f);
    }

    // Stops at once without calling back.
    public void Hide()
    {
        running = false;
        finished = null;
        gameObject.SetActive(false);
    }

    private void PlaySound()
    {
        if (SoundManager.Ins.IsSoundEnabled) voice.PlayOneShot(style.Sound);
    }

    private void Complete()
    {
        Action done = finished;
        Hide();
        done();
    }

    private void Apply(float time)
    {
        float afterLanding = time - Landing;
        float impact = afterLanding < 0f ? 0f : Mathf.Exp(-10f * afterLanding);
        rootGroup.alpha = Fade(time);
        SetDim(time);
        SetFlash(afterLanding);
        SetSlide(time, impact, afterLanding);
        SetMascot(time);
        SetTitle(afterLanding);
        SetStreak(afterLanding);
        ambient.Animate(time);
        wind.Animate(time, 1f);
    }

    private void SetDim(float time)
    {
        float fadeIn = Mathf.Clamp01(time / dimSeconds);
        Color color = style.Dim;
        color.a *= fadeIn;
        dim.color = color;
    }

    private void SetFlash(float afterLanding)
    {
        float alpha = afterLanding < 0f ? 0f : flashAlpha * style.Intensity * Mathf.Exp(-12f * afterLanding);
        flash.color = new Color(1f, 1f, 1f, Mathf.Min(alpha, 0.85f));
    }

    private void SetSlide(float time, float impact, float afterLanding)
    {
        float shake = impact * shakePixels * style.Intensity * Mathf.Sin(afterLanding * 70f);
        float flutter = Mathf.Sin(time * 4.5f) * flutterPixels;
        slide.anchoredPosition = new Vector2(SlideX(time), shake + flutter);
        slide.localRotation = Quaternion.Euler(0f, 0f, slantDegrees + Mathf.Sin(time * 3f) * 0.7f);
        slideGroup.alpha = time >= dimSeconds ? 1f : 0f;
        Color glowColor = style.Band;
        glowColor.a = 0.45f + 0.15f * Mathf.Sin(time * 6f);
        glow.color = glowColor;
    }

    private void SetMascot(float time)
    {
        float popIn = Mathf.Clamp01((time - dimSeconds - 0.12f) / 0.4f);
        mascot.localScale = Vector3.one * EaseOutBack(popIn);
        float tremble = Mathf.Sin(time * trembleSpeed) * trembleDegrees * style.Intensity;
        mascot.localRotation = Quaternion.Euler(0f, 0f, tremble);
    }

    // The title pops like a spring when the banner lands.
    private void SetTitle(float afterLanding)
    {
        float pop = afterLanding < 0f
            ? 0f
            : titlePop * style.Intensity * Mathf.Exp(-9f * afterLanding) * Mathf.Cos(24f * afterLanding);
        titleGroup.localScale = Vector3.one * (1f + pop);
    }

    // A slanted light streak crosses the banner right after it lands.
    private void SetStreak(float afterLanding)
    {
        float progress = Mathf.Clamp01((afterLanding - 0.1f) / streakSeconds);
        float half = band.rectTransform.rect.width * 0.5f + streak.rect.width;
        streak.anchoredPosition = new Vector2(Mathf.Lerp(-half, half, progress), 0f);
    }

    // Slides in from the left with a small overshoot; it leaves by fading, not by sliding.
    private float SlideX(float time)
    {
        float travel = slide.rect.width * 1.3f;
        float intoView = Mathf.Clamp01((time - dimSeconds) / slideInSeconds);
        return -travel * (1f - EaseOutBack(intoView));
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
