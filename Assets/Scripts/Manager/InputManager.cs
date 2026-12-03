using System;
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
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);
            if (touch.phase == TouchPhase.Began)
            {
                TouchFirstPosX = touch.position.x;
                TouchFirstPosY = touch.position.y;
                swipeConsumed = false;
            }
            else if (touch.phase == TouchPhase.Moved && !swipeConsumed)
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