using System.Collections.Generic;
using UnityEngine;

public class DialogBackgroundController : MonoBehaviour
{
    private static readonly Stack<DialogBackgroundController> dialogs;
    private static bool isQuitting;

    [SerializeField]
    private GameObject background;

    [SerializeField]
    private int siblingIndex;

    public int SiblingIndex => siblingIndex;

    static DialogBackgroundController()
    {
        dialogs = new Stack<DialogBackgroundController>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        // Also covers Enter Play Mode without domain reload.
        isQuitting = false;
        dialogs.Clear();
        Application.quitting -= HandleApplicationQuitting;
        Application.quitting += HandleApplicationQuitting;
    }

    private static void HandleApplicationQuitting()
    {
        isQuitting = true;
        dialogs.Clear();
    }

    private void OnEnable()
    {
        dialogs.Push(this);

        background.SetActive(true);
        background.transform.SetSiblingIndex(SiblingIndex);      
    }

    private void OnDisable()
    {
        // During teardown the hierarchy is being deactivated and Unity refuses sibling changes.
        if (isQuitting || dialogs.Count == 0)
        {
            return;
        }

        if (dialogs.Peek() == this)
        {
            dialogs.Pop();

            while (dialogs.Count > 0)
            {
                DialogBackgroundController dialog = dialogs.Peek();

                if (dialog.gameObject.activeSelf)
                {
                    background.transform.SetSiblingIndex(dialog.SiblingIndex);
                    return;
                }
                else
                {
                    dialogs.Pop();
                }
            }

            background.transform.SetSiblingIndex(0);
            background.transform.gameObject.SetActive(false);
        }
    }
}
