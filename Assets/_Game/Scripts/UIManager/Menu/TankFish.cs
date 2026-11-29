using System;
using TMPro;
using UnityEngine;

// One baby shark in the tank with the coin tag above its head. It swims a lazy figure around
// its home spot, faces the way it is going and can swim in from the side when it is new.
// The tail wag and the moving eyes come from the UI Fish Idle material on its image.
[Serializable]
public sealed class TankFish
{
    [SerializeField] private RectTransform body;
    [SerializeField] private RectTransform tag;
    [SerializeField] private TMP_Text tagAmount;
    [SerializeField, Min(0.01f)] private float speed = 0.45f;
    [SerializeField] private float phase;
    // How far it travels, as shares of the swimming area.
    private const float TRAVEL_X = 0.128f;
    private const float TRAVEL_Y = 0.037f;
    private const float TILT_DEGREES = 5f;
    private const float ENTER_SECONDS = 1.1f;
    private const float TAG_GAP = 18f;
    private float enteredAt = float.NegativeInfinity;

    public Vector3 WorldPosition => body.position;

    public void SetVisible(bool visible)
    {
        body.gameObject.SetActive(visible);
        if (!visible) tag.gameObject.SetActive(false);
    }

    public void Enter(float time)
    {
        enteredAt = time;
    }

    public void ShowCoins(int amount)
    {
        tag.gameObject.SetActive(amount > 0);
        tagAmount.text = amount.ToString();
    }

    public void Swim(float time, Vector2 area)
    {
        float angle = time * speed + phase;
        float entering = Mathf.Clamp01((time - enteredAt) / ENTER_SECONDS);
        float arrived = 1f - Mathf.Pow(1f - entering, 3f);
        float homeX = body.anchorMin.x * area.x;
        float half = body.rect.width * 0.5f;
        // Kept inside the water on both sides once it has arrived.
        float swimX = Mathf.Clamp(homeX + Mathf.Sin(angle) * TRAVEL_X * area.x, half, area.x - half) - homeX;
        float x = Mathf.Lerp(-homeX - body.rect.width, swimX, arrived);
        float y = Mathf.Sin(angle * 1.7f) * TRAVEL_Y * area.y;
        body.anchoredPosition = new Vector2(x, y);
        float facing = entering < 1f || Mathf.Cos(angle) >= 0f ? 1f : -1f;
        body.localScale = new Vector3(facing, 1f, 1f);
        float tilt = -Mathf.Cos(angle * 1.7f) * TILT_DEGREES * facing;
        body.localRotation = Quaternion.Euler(0f, 0f, tilt);
        tag.anchoredPosition = new Vector2(x, y + body.rect.height * 0.5f + TAG_GAP);
    }
}
