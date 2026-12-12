using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class DirectionalHintIndicator : MonoBehaviour
{
    [SerializeField] private Image arrowImage;
    [SerializeField] private RectTransform cellReference;
    [SerializeField, Min(0.1f)] private float arrowSizeInCells = 1.5f;
    [SerializeField, Min(0f)] private float movementDistanceInCells = 0.75f;
    [SerializeField, Range(0f, 1f)] private float minimumOpacity = 0.25f;
    [SerializeField, Range(0f, 1f)] private float maximumOpacity = 0.85f;
    [SerializeField, Min(0f)] private float fadeInDuration = 0.15f;
    [SerializeField, Min(0f)] private float movementDuration = 0.65f;
    [SerializeField, Min(0f)] private float holdDuration = 0.25f;
    [SerializeField, Min(0f)] private float fadeOutDuration = 0.30f;
    [SerializeField] private bool loopContinuously = true;
    [SerializeField, Min(1)] private int cycles = 2;
    [SerializeField, Min(0f)] private float interCycleDelay;

    private Canvas canvas;
    private Vector2 travel;
    private float cycleTime;
    private int remainingCycles;
    private bool firstCycle;
    private bool presenting;
    private bool suspended;

    private float CycleDuration => fadeInDuration + movementDuration + holdDuration + fadeOutDuration;

    private void Awake()
    {
        canvas = GetComponentInParent<Canvas>(true);
        if (arrowImage != null)
        {
            arrowImage.raycastTarget = false;
        }

        Clear();
    }

    private void OnEnable()
    {
        RefreshVisibility();
    }

    public void Show(Vector2 screenDirection)
    {
        if (arrowImage == null || cellReference == null ||
            screenDirection == Vector2.zero || !(CycleDuration > 0f))
        {
            Clear();
            return;
        }

        float cellWidth = cellReference.rect.width;
        if (!(cellWidth > 0f) || !float.IsFinite(cellWidth))
        {
            Clear();
            return;
        }

        RectTransform arrow = arrowImage.rectTransform;
        arrow.sizeDelta = Vector2.one * (cellWidth * arrowSizeInCells);
        // ArrowIcon faces left in the source texture. The board container is in screen orientation.
        arrow.localRotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(Vector2.left, screenDirection));
        arrowImage.raycastTarget = false;
        travel = screenDirection.normalized * (cellWidth * movementDistanceInCells);
        cycleTime = 0f;
        remainingCycles = Mathf.Max(1, cycles);
        firstCycle = true;
        presenting = true;
        ApplyPose(0f);
        RefreshVisibility();
    }

    public void Suspend()
    {
        suspended = true;
        RefreshVisibility();
    }

    public void Resume()
    {
        suspended = false;
        RefreshVisibility();
    }

    public void Clear()
    {
        presenting = false;
        cycleTime = 0f;
        if (arrowImage != null)
        {
            arrowImage.enabled = false;
            arrowImage.rectTransform.anchoredPosition = Vector2.zero;
            SetOpacity(0f);
        }
    }

    private void OnDisable()
    {
        RefreshVisibility();
    }

    private void Update()
    {
        Advance(Time.unscaledDeltaTime);
    }

    internal void Advance(float deltaTime)
    {
        if (!presenting || !RefreshVisibility())
        {
            return;
        }

        float cycleDuration = CycleDuration;
        float stride = cycleDuration + interCycleDelay;
        cycleTime += deltaTime;
        if (!(cycleDuration > 0f) ||
            (!loopContinuously && cycleTime >= cycleDuration + stride * (remainingCycles - 1)))
        {
            Clear();
            return;
        }

        if (cycleTime >= stride)
        {
            if (!loopContinuously)
            {
                remainingCycles -= Mathf.FloorToInt(cycleTime / stride);
            }

            firstCycle = false;
            cycleTime %= stride;
        }

        ApplyPose(cycleTime);
    }

    private bool RefreshVisibility()
    {
        bool visible = presenting && !suspended && isActiveAndEnabled &&
            (canvas == null || canvas.isActiveAndEnabled);
        if (arrowImage != null && arrowImage.enabled != visible)
        {
            arrowImage.enabled = visible;
        }

        return visible;
    }

    private void ApplyPose(float time)
    {
        float movement = Ease(time - fadeInDuration, movementDuration);
        arrowImage.rectTransform.anchoredPosition = travel * (movement - 0.5f);

        float fadeOutStart = fadeInDuration + movementDuration + holdDuration;
        float opacityFloor = loopContinuously ? Mathf.Min(minimumOpacity, maximumOpacity) : 0f;
        float startOpacity = firstCycle ? 0f : opacityFloor;
        float fadeIn = Mathf.Lerp(startOpacity, maximumOpacity, Ease(time, fadeInDuration));
        SetOpacity(Mathf.Lerp(fadeIn, opacityFloor, Ease(time - fadeOutStart, fadeOutDuration)));
    }

    private void SetOpacity(float opacity)
    {
        Color color = arrowImage.color;
        color.a = opacity;
        arrowImage.color = color;
    }

    private static float Ease(float time, float duration)
    {
        return duration > 0f ? Mathf.SmoothStep(0f, 1f, time / duration) : time >= 0f ? 1f : 0f;
    }
}

