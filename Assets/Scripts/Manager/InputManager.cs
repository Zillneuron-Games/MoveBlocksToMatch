using System;
using System.Collections.Generic;
using UnityEngine;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private float TouchFirstPosX;
    private float TouchFirstPosY;
    private float TouchSecondPosX;
    private float TouchSecondPosY;

    private bool isActive;

    // Set once the current swipe has played a move; cleared when a new touch begins.
    private bool swipeConsumed;

    private RectTransform tutorialSkipArea;
    private Canvas tutorialSkipCanvas;
    private bool tutorialTouchGuard;
    private int? tutorialSwipeFinger;
    private readonly HashSet<int> tutorialSkipFingers = new();

    public event EventHandler<InputEventArgs> eventInput;

    /// <summary>
    /// Raised when Escape / Android Back is pressed while input is disabled (a dialog is open),
    /// so the owner of the dialog can close it the same way its close button does.
    /// </summary>
    public event Action eventEscapeWhileDisabled;

    private void Awake()
    {
        // If there is an instance, and it's not me, delete myself.

        if (Instance != null && Instance != this)
        {
            Destroy(this);
        }
        else
        {
            Instance = this;
        }
    }

    private void Start()
    {
        isActive = true;
    }

    private void Update()
    {
        if (!isActive)
        {
            // Swipes and keys must not reach gameplay behind an open dialog; only Escape/Back is forwarded.
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                eventEscapeWhileDisabled?.Invoke();
            }

            return;
        }

        InputListener();
    }

    public void Enable()
    {
        isActive = true;
    }

    public void Disable()
    {
        isActive = false;
    }

    internal void SetTutorialSkipArea(RectTransform area, Canvas canvas)
    {
        tutorialSkipArea = area;
        tutorialSkipCanvas = canvas;
        tutorialTouchGuard |= area != null;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && tutorialTouchGuard)
        {
            tutorialSkipFingers.Clear();
            tutorialSwipeFinger = null;
        }
    }

    internal void TrackTutorialTouch(int fingerId, TouchPhase phase, bool startsOnSkip, bool primary)
    {
        if (phase == TouchPhase.Began)
        {
            tutorialSkipFingers.Remove(fingerId);
            if (startsOnSkip)
            {
                tutorialSkipFingers.Add(fingerId);
            }

            if (primary)
            {
                tutorialSwipeFinger = startsOnSkip ? null : fingerId;
            }
        }
        else if (phase == TouchPhase.Ended || phase == TouchPhase.Canceled)
        {
            tutorialSkipFingers.Remove(fingerId);
            if (tutorialSwipeFinger == fingerId)
            {
                tutorialSwipeFinger = null;
            }
        }
    }

    internal bool IsTutorialSwipeFinger(int fingerId) =>
        tutorialSwipeFinger == fingerId && !tutorialSkipFingers.Contains(fingerId);

    private void UpdateTutorialTouchOwnership()
    {
        int count = Input.touchCount;
        if (count == 0)
        {
            tutorialSkipFingers.Clear();
            tutorialSwipeFinger = null;
            tutorialTouchGuard = tutorialSkipArea != null;
            return;
        }

        bool skipVisible = tutorialSkipArea != null && tutorialSkipArea.gameObject.activeInHierarchy &&
            tutorialSkipCanvas != null && tutorialSkipCanvas.isActiveAndEnabled;
        Camera camera = skipVisible && tutorialSkipCanvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? tutorialSkipCanvas.worldCamera : null;
        for (int i = 0; i < count; i++)
        {
            Touch touch = Input.GetTouch(i);
            bool startsOnSkip = touch.phase == TouchPhase.Began && skipVisible &&
                RectTransformUtility.RectangleContainsScreenPoint(tutorialSkipArea, touch.position, camera);
            TrackTutorialTouch(touch.fingerId, touch.phase, startsOnSkip, i == 0);
        }
    }

    /// <summary>Raises the event; returns true when a handler reports that it acted on it.</summary>
    private bool ThrowInputEvent(EInputEvent inputState)
    {
        EventHandler<InputEventArgs> tempInput = eventInput;

        if (tempInput != null)
        {
            InputEventArgs args = new InputEventArgs(inputState);
            tempInput(this, args);
            return args.Handled;
        }

        return false;
    }

    // One swipe plays at most one move. A swipe that arrives mid-slide is not handled, so it keeps
    // being offered each frame and still plays once the slide ends, as before; it just never plays twice.
    private void ThrowSwipeEvent(EInputEvent inputState)
    {
        if (ThrowInputEvent(inputState))
        {
            swipeConsumed = true;
        }
    }

    private void InputListener()
    {
        if (tutorialTouchGuard)
        {
            UpdateTutorialTouchOwnership();
        }

        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            bool maySwipe = !tutorialTouchGuard || IsTutorialSwipeFinger(touch.fingerId);
            if (maySwipe && touch.phase == TouchPhase.Began)
            {
                TouchFirstPosX = touch.position.x;
                TouchFirstPosY = touch.position.y;
                swipeConsumed = false;
            }
            else if (maySwipe && touch.phase == TouchPhase.Moved && !swipeConsumed)
            {
                TouchSecondPosX = touch.position.x;
                TouchSecondPosY = touch.position.y;

                float swipeThreshold = SettingsManager.Instance.Settings.SwipeThreshold;
                if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) > swipeThreshold || Mathf.Abs(TouchFirstPosY - TouchSecondPosY) > swipeThreshold)
                {
                    if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) > Mathf.Abs(TouchFirstPosY - TouchSecondPosY))
                    {
                        if (TouchFirstPosX - TouchSecondPosX < 0)
                        {
                            ThrowSwipeEvent(EInputEvent.Right);
                            return;
                        }
                        else if (TouchFirstPosX - TouchSecondPosX > 0)
                        {
                            ThrowSwipeEvent(EInputEvent.Left);
                            return;
                        }

                    }
                    else if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) < Mathf.Abs(TouchFirstPosY - TouchSecondPosY))
                    {
                        if (TouchFirstPosY - TouchSecondPosY < 0)
                        {
                            ThrowSwipeEvent(EInputEvent.Up);
                            return;
                        }
                        else if (TouchFirstPosY - TouchSecondPosY > 0)
                        {
                            ThrowSwipeEvent(EInputEvent.Down);
                            return;
                        }
                    }
                }
            }
        }


        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            ThrowInputEvent(EInputEvent.Up);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            ThrowInputEvent(EInputEvent.Down);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
        {
            ThrowInputEvent(EInputEvent.Left);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
        {
            ThrowInputEvent(EInputEvent.Right);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.Escape))
        {
            ThrowInputEvent(EInputEvent.Escape);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.N))
        {
            ThrowInputEvent(EInputEvent.Next);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.M))
        {
            ThrowInputEvent(EInputEvent.Menu);
            return;
        }
        else if (Input.GetKeyDown(KeyCode.G))
        {
            ThrowInputEvent(EInputEvent.Play);
            return;
        }
    }

    public void ButtonPressed(object sender, InputEventArgs args)
    {
        ThrowInputEvent(args.InputEvent);
    }
}
