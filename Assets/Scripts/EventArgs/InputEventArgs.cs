using System;

public class InputEventArgs : EventArgs
{
    private EInputEvent inputEvent;

    public EInputEvent InputEvent
    {
        get { return inputEvent; }
    }

    /// <summary>Set by a handler that acted on the event (e.g. a move was played), so the sender can consume a swipe.</summary>
    public bool Handled { get; set; }

    public InputEventArgs(EInputEvent inputEvent)
    {
        this.inputEvent = inputEvent;
    }
}