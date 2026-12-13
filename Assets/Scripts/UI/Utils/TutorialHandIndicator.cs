using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class TutorialHandIndicator : MonoBehaviour
{
    [SerializeField] private Image handImage;
    [SerializeField] private RectTransform cellReference;
    [SerializeField, Min(0.1f)] private float handSizeInCells = 1.2f;
    [SerializeField, Min(0f)] private float swipeDistanceInCells = 1.05f;
    [SerializeField, Range(0f, 1f)] private float maximumOpacity = 0.87f;
    [SerializeField, Range(0.8f, 1f)] private float contactScale = 0.93f;
    [SerializeField, Min(0f)] private float appearanceDuration = 0.15f;
    [SerializeField, Min(0f)] private float contactDuration = 0.15f;
    [SerializeField, Min(0f)] private float swipeDuration = 0.65f;
    [SerializeField, Min(0f)] private float holdDuration = 0.20f;
    [SerializeField, Min(0f)] private float fadeDuration = 0.30f;
    [SerializeField, Min(0f)] private float interCycleDelay;
    [SerializeField] private float rotation;

    private Canvas canvas;
    private Vector2 travel;
    private float elapsed;
    private bool showing;
    private bool suspended;

    private float CycleDuration => appearanceDuration + contactDuration + swipeDuration + holdDuration + fadeDuration;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>(true);
        Clear();
    }

    private void OnEnable() => UpdateVisibility();

    private void OnDisable() => UpdateVisibility();

    private void Update() => Advance(Time.unscaledDeltaTime);

    internal void Show(Vector2 screenDirection)
    {
        if (handImage == null || cellReference == null || screenDirection == Vector2.zero || CycleDuration <= 0f)
        {
            Clear();
            return;
        }

        handImage.raycastTarget = false;
        var pose = handImage.rectTransform;
        float cell = cellReference.rect.width;
        pose.sizeDelta = Vector2.one * (cell * handSizeInCells);
        pose.localRotation = Quaternion.Euler(0f, 0f, rotation);
        travel = screenDirection.normalized * (cell * swipeDistanceInCells);
        elapsed = 0f;
        showing = true;
        ApplyPose();
        UpdateVisibility();
    }

    internal void SetSuspended(bool value)
    {
        suspended = value;
        UpdateVisibility();
    }

    internal void Clear()
    {
        showing = false;
        elapsed = 0f;
        if (handImage != null)
        {
            handImage.enabled = false;
            handImage.rectTransform.anchoredPosition = Vector2.zero;
            handImage.rectTransform.localScale = Vector3.one;
            SetAlpha(0f);
        }
    }

    internal void Advance(float seconds)
    {
        if (!UpdateVisibility())
        {
            return;
        }

        float duration = CycleDuration + interCycleDelay;
        if (duration <= 0f)
        {
            Clear();
            return;
        }

        elapsed = (elapsed + seconds) % duration;
        ApplyPose();
    }

    private bool UpdateVisibility()
    {
        bool visible = showing && !suspended && isActiveAndEnabled && (canvas == null || canvas.isActiveAndEnabled);
        if (handImage != null && handImage.enabled != visible)
        {
            handImage.enabled = visible;
        }

        return visible;
    }

    private void ApplyPose()
    {
        float swipeStart = appearanceDuration + contactDuration;
        float swipe = Ease(elapsed - swipeStart, swipeDuration);
        float contact = Ease(elapsed - appearanceDuration, contactDuration) * (1f - swipe);
        float fade = Ease(elapsed - swipeStart - swipeDuration - holdDuration, fadeDuration);
        var pose = handImage.rectTransform;
        pose.anchoredPosition = travel * (swipe - 0.5f);
        pose.localScale = Vector3.one * Mathf.Lerp(1f, contactScale, contact);
        SetAlpha(maximumOpacity * Ease(elapsed, appearanceDuration) * (1f - fade));
    }

    private void SetAlpha(float value)
    {
        Color color = handImage.color;
        color.a = value;
        handImage.color = color;
    }

    private static float Ease(float time, float duration)
    {
        return duration > 0f ? Mathf.SmoothStep(0f, 1f, time / duration) : time >= 0f ? 1f : 0f;
    }
}

