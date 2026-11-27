using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Tactile press feedback for a uGUI Button: shrinks on press, springs back with a tiny overshoot on release,
/// optional hover grow for mouse pointers and optional paper tilt. Purely visual: it never touches onClick.
/// Also fades the button while it is not interactable (buttons use Transition = None, so Unity no longer greys them)
/// and clears the EventSystem selection after a press, so no button keeps focus after a click.
/// Runs on unscaled time, so it still animates while the game is paused.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Button))]
public class ButtonPressEffect : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float OvershootSplit = 0.45f;

    [Header("Press")]
    [SerializeField, Range(0.8f, 1f), Tooltip("Scale while the button is held down.")]
    private float pressScale = 0.94f;

    [SerializeField, Min(0.01f), Tooltip("Seconds to shrink into the press.")]
    private float pressDuration = 0.08f;

    [Header("Release")]
    [SerializeField, Range(1f, 1.1f), Tooltip("Peak scale of the soft spring-back after a release over the button.")]
    private float overshootScale = 1.03f;

    [SerializeField, Min(0.01f), Tooltip("Seconds for the whole spring-back, overshoot included.")]
    private float releaseDuration = 0.18f;

    [Header("Easing")]
    [SerializeField, Tooltip("Easing used for press, hover and the first half of the release. Ease-out by default.")]
    private AnimationCurve easing = new AnimationCurve(new Keyframe(0f, 0f, 0f, 2f), new Keyframe(1f, 1f, 0f, 0f));

    [Header("Paper tilt")]
    [SerializeField, Tooltip("Tilt slightly toward the pressed side while held.")]
    private bool tiltOnPress = false;

    [SerializeField, Range(0f, 5f), Tooltip("Tilt in degrees while held.")]
    private float tiltAngle = 1.5f;

    [Header("Hover (mouse only)")]
    [SerializeField, Tooltip("Grow slightly under a mouse pointer. Never applies to touches.")]
    private bool hoverEnabled = true;

    [SerializeField, Range(1f, 1.1f), Tooltip("Scale while hovered by a mouse.")]
    private float hoverScale = 1.03f;

    [SerializeField, Min(0.01f), Tooltip("Seconds to grow into or out of hover.")]
    private float hoverDuration = 0.12f;

    [Header("Disabled")]
    [SerializeField, Tooltip("Fade the whole button while it is not interactable.")]
    private bool fadeWhenDisabled = true;

    [SerializeField, Range(0f, 1f), Tooltip("Alpha of the button while it is not interactable.")]
    private float disabledAlpha = 0.5f;

    [SerializeField, Min(0f), Tooltip("Seconds to fade in or out of the disabled look. 0 = instant.")]
    private float fadeDuration = 0.12f;

    [Header("Selection")]
    [SerializeField, Tooltip("Deselect the button when it is released, so it never keeps focus (or answers Submit) after a click.")]
    private bool clearSelectionAfterClick = true;

    private Button button;
    private RectTransform target;
    private Vector3 restScale;
    private Quaternion restRotation;
    private float currentScale = 1f;
    private float currentAngle;
    private bool isPressed;
    private bool isMouseOver;
    private int pressPointerId;
    private float pressTilt;
    private Coroutine tween;
    private CanvasGroup canvasGroup;
    private bool wasInteractable = true;
    private Canvas rootCanvas;
    private bool wasHidden;

    private void Awake()
    {
        button = GetComponent<Button>();
        target = (RectTransform)transform;
        restScale = target.localScale;
        restRotation = target.localRotation;

        // Views hide by disabling their canvas, which leaves this component running; Update skips work while hidden.
        // GetComponentsInParent lists nearest first, so the last entry is the top-most canvas (the one views toggle).
        Canvas[] parentCanvases = GetComponentsInParent<Canvas>(true);
        rootCanvas = parentCanvases.Length > 0 ? parentCanvases[parentCanvases.Length - 1] : null;
    }

    private void OnEnable()
    {
        // Show the right disabled look immediately, without a fade, when the button appears.
        wasInteractable = CanAnimate();
        SetAlpha(TargetAlpha(), true);
    }

    private void Update()
    {
        if (rootCanvas != null && !rootCanvas.enabled)
        {
            wasHidden = true;
            return;
        }

        // Coming back from hidden: show the right disabled look at once, as OnEnable does.
        bool showInstantly = wasHidden;
        wasHidden = false;

        bool interactable = CanAnimate();
        if (interactable != wasInteractable)
        {
            wasInteractable = interactable;
            if (!interactable)
            {
                // Became disabled mid-press or mid-hover: drop back to normal.
                isPressed = false;
                if (currentScale != 1f || currentAngle != 0f)
                {
                    TweenTo(1f, 0f, hoverDuration, 0f);
                }
            }
        }

        SetAlpha(TargetAlpha(), showInstantly);
    }

    private void OnDisable()
    {
        // A button hidden mid-press must never come back shrunk or tilted.
        if (tween != null)
        {
            StopCoroutine(tween);
            tween = null;
        }

        isPressed = false;
        isMouseOver = false;
        Apply(1f, 0f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || isPressed || !CanAnimate())
        {
            return;
        }

        isPressed = true;
        pressPointerId = eventData.pointerId;
        pressTilt = tiltOnPress ? GetTiltTowards(eventData) : 0f;
        TweenTo(pressScale, pressTilt, pressDuration, 0f);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        ClearSelection();

        if (!isPressed || eventData.pointerId != pressPointerId)
        {
            return;
        }

        isPressed = false;

        bool releasedOver = eventData.pointerCurrentRaycast.gameObject != null &&
                            eventData.pointerCurrentRaycast.gameObject.transform.IsChildOf(transform);
        if (releasedOver)
        {
            // Spring back with a soft overshoot; this is the release that clicks.
            TweenTo(RestingScale(), 0f, releaseDuration, overshootScale);
        }
        else
        {
            TweenTo(1f, 0f, pressDuration, 0f);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (IsMouse(eventData))
        {
            isMouseOver = true;
        }

        if (!CanAnimate())
        {
            return;
        }

        if (isPressed && eventData.pointerId == pressPointerId)
        {
            // Dragged back onto the button while still held.
            TweenTo(pressScale, pressTilt, pressDuration, 0f);
        }
        else if (!isPressed && isMouseOver && hoverEnabled)
        {
            TweenTo(hoverScale, 0f, hoverDuration, 0f);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        bool isMouse = IsMouse(eventData);
        if (isMouse)
        {
            isMouseOver = false;
        }

        if (isPressed && eventData.pointerId == pressPointerId)
        {
            // Dragged off while held: back to normal, no overshoot; the Button won't click either.
            TweenTo(1f, 0f, pressDuration, 0f);
        }
        else if (!isPressed && isMouse && (currentScale != 1f || currentAngle != 0f))
        {
            // Hover ended. Allowed even when disabled, so a button never stays enlarged.
            // Touches also send an exit right after release; ignoring those keeps the release overshoot intact.
            TweenTo(1f, 0f, hoverDuration, 0f);
        }
    }

    private float RestingScale()
    {
        return hoverEnabled && isMouseOver && CanAnimate() ? hoverScale : 1f;
    }

    private float TargetAlpha()
    {
        return fadeWhenDisabled && !wasInteractable ? disabledAlpha : 1f;
    }

    private void SetAlpha(float alpha, bool instant)
    {
        if (canvasGroup == null)
        {
            if (alpha >= 1f)
            {
                return;
            }

            // Added only to buttons that actually get disabled; fades the button with its icon and label.
            canvasGroup = GetComponent<CanvasGroup>();
            if (canvasGroup == null)
            {
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            }
        }

        if (instant || fadeDuration <= 0f)
        {
            canvasGroup.alpha = alpha;
        }
        else if (canvasGroup.alpha != alpha)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, alpha, Time.unscaledDeltaTime / fadeDuration);
        }
    }

    private void ClearSelection()
    {
        EventSystem eventSystem = EventSystem.current;
        if (clearSelectionAfterClick && eventSystem != null && eventSystem.currentSelectedGameObject == gameObject)
        {
            eventSystem.SetSelectedGameObject(null);
        }
    }

    private bool CanAnimate()
    {
        return button != null && button.IsInteractable();
    }

    private static bool IsMouse(PointerEventData eventData)
    {
        // Mouse pointer ids are negative; touches are 0 and up.
        return eventData.pointerId < 0;
    }

    private float GetTiltTowards(PointerEventData eventData)
    {
        Vector2 localPoint;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(target, eventData.position, eventData.pressEventCamera, out localPoint))
        {
            // Pressing the right side dips that side, like pushing on one edge of a card.
            return localPoint.x >= target.rect.center.x ? -tiltAngle : tiltAngle;
        }

        return 0f;
    }

    private void TweenTo(float toScale, float toAngle, float duration, float peakScale)
    {
        if (tween != null)
        {
            StopCoroutine(tween);
            tween = null;
        }

        if (!isActiveAndEnabled)
        {
            Apply(toScale, toAngle);
            return;
        }

        tween = StartCoroutine(Animate(toScale, toAngle, duration, peakScale));
    }

    private IEnumerator Animate(float toScale, float toAngle, float duration, float peakScale)
    {
        float fromScale = currentScale;
        float fromAngle = currentAngle;
        bool overshoot = peakScale > toScale;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            // Unscaled, so buttons keep animating with Time.timeScale = 0.
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float scale;
            if (overshoot)
            {
                if (t < OvershootSplit)
                {
                    scale = Mathf.LerpUnclamped(fromScale, peakScale, easing.Evaluate(t / OvershootSplit));
                }
                else
                {
                    float settle = (t - OvershootSplit) / (1f - OvershootSplit);
                    scale = Mathf.Lerp(peakScale, toScale, settle * settle * (3f - 2f * settle));
                }
            }
            else
            {
                scale = Mathf.LerpUnclamped(fromScale, toScale, easing.Evaluate(t));
            }

            Apply(scale, Mathf.LerpUnclamped(fromAngle, toAngle, easing.Evaluate(t)));
            yield return null;
        }

        Apply(toScale, toAngle);
        tween = null;
    }

    private void Apply(float scale, float angle)
    {
        currentScale = scale;
        currentAngle = angle;

        if (target == null)
        {
            return;
        }

        target.localScale = restScale * scale;
        target.localRotation = restRotation * Quaternion.Euler(0f, 0f, angle);
    }
}
