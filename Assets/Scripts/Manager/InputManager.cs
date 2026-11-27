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

    private void ThrowInputEvent(EInputEvent inputState)
    {
        EventHandler<InputEventArgs> tempInput = eventInput;

        if (tempInput != null)
        {
            tempInput(this, new InputEventArgs(inputState));
        }
    }

    private void InputListener()
    {
        if (Input.touchCount > 0)
        {
            if (Input.GetTouch(0).phase == TouchPhase.Began)
            {
                TouchFirstPosX = Input.GetTouch(0).position.x;
                TouchFirstPosY = Input.GetTouch(0).position.y;
            }
            else if (Input.GetTouch(0).phase == TouchPhase.Moved)
            {
                TouchSecondPosX = Input.GetTouch(0).position.x;
                TouchSecondPosY = Input.GetTouch(0).position.y;

                float swipeThreshold = SettingsManager.Instance.Settings.SwipeThreshold;
                if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) > swipeThreshold || Mathf.Abs(TouchFirstPosY - TouchSecondPosY) > swipeThreshold)
                {
                    if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) > Mathf.Abs(TouchFirstPosY - TouchSecondPosY))
                    {
                        if (TouchFirstPosX - TouchSecondPosX < 0)
                        {
                            ThrowInputEvent(EInputEvent.Right);
                            return;
                        }
                        else if (TouchFirstPosX - TouchSecondPosX > 0)
                        {
                            ThrowInputEvent(EInputEvent.Left);
                            return;
                        }

                    }
                    else if (Mathf.Abs(TouchFirstPosX - TouchSecondPosX) < Mathf.Abs(TouchFirstPosY - TouchSecondPosY))
                    {
                        if (TouchFirstPosY - TouchSecondPosY < 0)
                        {
                            ThrowInputEvent(EInputEvent.Up);
                            return;
                        }
                        else if (TouchFirstPosY - TouchSecondPosY > 0)
                        {
                            ThrowInputEvent(EInputEvent.Down);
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