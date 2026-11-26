using UnityEngine;

// How one piece of debris moves: units are board units and seconds; scale is in board units.
public readonly struct DebrisMotion
{
    public DebrisMotion(Vector3 velocity, float gravity, float drag, float spin,
        float startScale, float endScale, float lifetime, float fadeStart,
        float wobbleSize, float wobbleSpeed)
    {
        Velocity = velocity;
        Gravity = gravity;
        Drag = drag;
        Spin = spin;
        StartScale = startScale;
        EndScale = endScale;
        Lifetime = lifetime;
        FadeStart = fadeStart;
        WobbleSize = wobbleSize;
        WobbleSpeed = wobbleSpeed;
    }

    public Vector3 Velocity { get; }
    // Positive falls, negative rises (smoke).
    public float Gravity { get; }
    public float Drag { get; }
    public float Spin { get; }
    public float StartScale { get; }
    public float EndScale { get; }
    public float Lifetime { get; }
    // Share of the lifetime after which it fades out.
    public float FadeStart { get; }
    public float WobbleSize { get; }
    public float WobbleSpeed { get; }
}

// One pooled piece of debris: a rock chunk, a puff of silt or a torn leaf.
public sealed class DebrisPiece : MonoBehaviour
{
    private const float APPEAR_SECONDS = 0.06f;
    private SpriteRenderer spriteRenderer;
    private Transform cachedTransform;
    private DebrisMotion motion;
    private Vector3 velocity;
    private Vector3 position;
    private Color color;
    private float angle;
    private float age;
    private float wobblePhase;

    public void Setup(SpriteRenderer setupRenderer)
    {
        spriteRenderer = setupRenderer;
        cachedTransform = transform;
    }

    public void Launch(Sprite sprite, Vector3 localPosition, DebrisMotion launchMotion, Color tint, int sortingOrder)
    {
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingOrder = sortingOrder;
        motion = launchMotion;
        velocity = launchMotion.Velocity;
        position = localPosition;
        color = tint;
        angle = Random.value * 360f;
        age = 0f;
        wobblePhase = Random.value * Mathf.PI * 2f;
        gameObject.SetActive(true);
        Apply(0f);
    }

    void Update()
    {
        float deltaTime = Time.deltaTime;
        age += deltaTime;
        float progress = age / motion.Lifetime;
        if (progress >= 1f)
        {
            gameObject.SetActive(false);
            return;
        }
        velocity *= Mathf.Max(0f, 1f - motion.Drag * deltaTime);
        velocity += Vector3.down * (motion.Gravity * deltaTime);
        position += velocity * deltaTime;
        position.x += Mathf.Cos(age * motion.WobbleSpeed + wobblePhase) * motion.WobbleSize * motion.WobbleSpeed * deltaTime;
        angle += motion.Spin * deltaTime;
        Apply(progress);
    }

    private void Apply(float progress)
    {
        cachedTransform.localPosition = position;
        cachedTransform.localRotation = Quaternion.Euler(0f, 0f, angle);
        float appear = Mathf.Clamp01(age / APPEAR_SECONDS);
        cachedTransform.localScale = Vector3.one * (Mathf.Lerp(motion.StartScale, motion.EndScale, progress) * appear);
        float fade = progress <= motion.FadeStart ? 1f
            : 1f - Mathf.SmoothStep(0f, 1f, (progress - motion.FadeStart) / (1f - motion.FadeStart));
        Color tint = color;
        tint.a *= fade;
        spriteRenderer.color = tint;
    }
}
