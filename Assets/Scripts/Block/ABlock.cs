using UnityEngine;
using UnityEngine.UI;

public abstract class ABlock
{
    #region Variables

    private const string ShadowObjectName = "Shadow";

    protected int id;
    protected bool isMovable;
    protected bool isInTransit;
    protected RectTransform rectTransform;
    protected GameObject blockObject;
    protected Tile tile;

    // Rest pose, captured when the block is created for a level (the block is at rest then).
    private Quaternion restRotation;
    private Vector3 restScale;
    private RectTransform shadowTransform;
    private Graphic shadowGraphic;
    private Vector2 restShadowPosition;
    private Color restShadowColor;

    // Current slide.
    private Vector2 motionStart;
    private Vector2 motionEnd;
    private float motionTiltSign;

    #endregion Variables

    #region Properties

    public int Id
    {
        get { return id; }
    }

    public bool IsInTransit
    {
        get { return isInTransit; }
    }

    public Tile CurrentTile
    {
        get { return tile; }
    }

    public Vector3 AnchoredPosition
    {
        get { return rectTransform.anchoredPosition; }
        set { rectTransform.anchoredPosition = value; }
    }

    #endregion Properties

    public ABlock(int id, GameObject blockObject, Tile tile)
    {
        this.id = id;
        this.blockObject = blockObject;
        this.tile = tile;
        this.rectTransform = blockObject.GetComponent<RectTransform>();
        this.isInTransit = false;

        CaptureRestPose();
    }

    public void Show()
    {
        blockObject.SetActive(true);
    }

    public void Hide()
    {
        blockObject.SetActive(false);
    }

    #region Methods

    public abstract void ChangePoint(Tile nextTile);

    public abstract void TransitTransform();

    public abstract void FinalTransform();

    #endregion Methods

    #region Motion

    /// <summary>Prepares a slide from the current position to the current tile. Returns the distance in anchored units.</summary>
    public float BeginMotion()
    {
        if (rectTransform == null)
        {
            return 0f;
        }

        motionStart = rectTransform.anchoredPosition;
        motionEnd = tile.AnchoredPosition;

        Vector2 delta = motionEnd - motionStart;
        float distance = delta.magnitude;
        if (distance <= Mathf.Epsilon)
        {
            return 0f;
        }

        // Lean into the direction of travel, like the leading edge of a sheet catching air.
        motionTiltSign = Mathf.Abs(delta.x) >= Mathf.Abs(delta.y) ? -Mathf.Sign(delta.x) : Mathf.Sign(delta.y);
        return distance;
    }

    /// <summary>Applies the pose for normalized time t (0..1) of the current slide.</summary>
    public void ApplyMotion(float t, float cellSize, BlockMotionSettings settings)
    {
        if (rectTransform == null || settings == null)
        {
            return;
        }

        Vector2 delta = motionEnd - motionStart;
        float distance = delta.magnitude;
        float settleStart = Mathf.Clamp01(1f - settings.SettleFraction);
        float overshoot = distance > 0f ? settings.Overshoot * cellSize / distance : 0f;

        // Glide to slightly past the target, then settle back onto it.
        float progress;
        float glide = settleStart > 0f ? Mathf.Clamp01(t / settleStart) : 1f;
        float settle = 0f;
        if (t < settleStart)
        {
            progress = settings.MovementCurve.Evaluate(glide) * (1f + overshoot);
        }
        else
        {
            settle = settleStart < 1f ? Mathf.Clamp01((t - settleStart) / (1f - settleStart)) : 1f;
            float eased = settle * settle * (3f - 2f * settle);
            progress = 1f + overshoot * (1f - eased);
        }

        float lift = Mathf.Clamp01(settings.LiftCurve.Evaluate(t));

        Vector2 position = motionStart + delta * progress;
        position.y += settings.LiftHeight * cellSize * lift;
        rectTransform.anchoredPosition = position;

        rectTransform.localScale = restScale * (1f + settings.LiftScale * lift);

        float tilt = settings.TiltAngle * Mathf.Sin(Mathf.PI * glide);
        float wobble = -settings.WobbleAngle * Mathf.Sin(2f * Mathf.PI * settle) * (1f - settle);
        rectTransform.localRotation = restRotation * Quaternion.Euler(0f, 0f, motionTiltSign * (tilt + wobble));

        if (shadowTransform != null)
        {
            shadowTransform.anchoredPosition = restShadowPosition + Vector2.down * (settings.ShadowDrop * lift);
        }

        if (shadowGraphic != null)
        {
            Color color = restShadowColor;
            color.a *= 1f - settings.ShadowFade * lift;
            shadowGraphic.color = color;
        }
    }

    /// <summary>Snaps exactly onto the current tile with the rest rotation, scale and shadow.</summary>
    public void CompleteMotion()
    {
        if (rectTransform == null)
        {
            return;
        }

        rectTransform.anchoredPosition = tile.AnchoredPosition;
        ResetPose();
    }

    /// <summary>Restores rest rotation, scale and shadow without moving the block.</summary>
    public void ResetPose()
    {
        if (rectTransform != null)
        {
            rectTransform.localRotation = restRotation;
            rectTransform.localScale = restScale;
        }

        if (shadowTransform != null)
        {
            shadowTransform.anchoredPosition = restShadowPosition;
        }

        if (shadowGraphic != null)
        {
            shadowGraphic.color = restShadowColor;
        }
    }

    private void CaptureRestPose()
    {
        if (rectTransform == null)
        {
            return;
        }

        restRotation = rectTransform.localRotation;
        restScale = rectTransform.localScale;

        shadowTransform = rectTransform.Find(ShadowObjectName) as RectTransform;
        if (shadowTransform != null)
        {
            restShadowPosition = shadowTransform.anchoredPosition;
            shadowGraphic = shadowTransform.GetComponent<Graphic>();
            if (shadowGraphic != null)
            {
                restShadowColor = shadowGraphic.color;
            }
        }
    }

    #endregion Motion
}