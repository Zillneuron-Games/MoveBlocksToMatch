using System;
using UnityEngine;
using TMPro;
using Zillneuron.UILayout;

public class GameOverDialog : ADialog
{
    private const float BodyHorizontalPadding = 96f;

    protected string message;
    protected Action onClickOk;

    [SerializeField]
    protected TMP_Text messageText;

    [SerializeField]
    protected TMP_Text okButtonText;

    private (Vector2 min, Vector2 max, Vector2 size, Vector2 position)? ordinaryMessageLayout;

    public string Message => message;

    public static ADialogParameters CreateDialogParameters(string message, string okButtonName, Action onClickOk,
        bool useInsetBody = false)
    {
        return new GameOverDialogParameters(message, okButtonName, onClickOk, useInsetBody);
    }

    public override void SetUp(ADialogParameters parameters)
    {
        GameOverDialogParameters currentParameters = parameters as GameOverDialogParameters;

        message = currentParameters.Message;
        onClickOk = currentParameters.OnClickOk;

        SetMessageLayout(currentParameters.UseInsetBody);
        messageText.text = message;
        okButtonText.text = currentParameters.OkButtonName;
    }

    private void SetMessageLayout(bool useInsetBody)
    {
        RectTransform rect = messageText.rectTransform;
        ordinaryMessageLayout ??= (rect.anchorMin, rect.anchorMax, rect.sizeDelta, rect.anchoredPosition);
        var ordinary = ordinaryMessageLayout.Value;
        rect.anchorMin = useInsetBody ? new Vector2(0f, ordinary.min.y) : ordinary.min;
        rect.anchorMax = useInsetBody ? new Vector2(1f, ordinary.max.y) : ordinary.max;
        rect.sizeDelta = useInsetBody ? new Vector2(-2f * BodyHorizontalPadding, ordinary.size.y) : ordinary.size;
        rect.anchoredPosition = ordinary.position;
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        gameObject.SetActive(true);
    }

    protected override void OnFinish()
    {
        base.OnFinish();

        gameObject.SetActive(false);
    }

    public void OnClick_Ok()
    {
        onClickOk();
    }
}
