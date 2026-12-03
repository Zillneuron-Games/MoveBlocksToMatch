using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Zillneuron.UILayout;

public class LevelPanel : AFragmentView
{
    private ILevelSelector levelSelector;

    [SerializeField]
    private int level;

    [SerializeField]
    private Image backgroundImage;

    [SerializeField]
    private Sprite normalSprite;

    [SerializeField]
    private Sprite nextToPlaySprite;

    [SerializeField]
    private Sprite lockedSprite;

    [SerializeField]
    private TMP_Text levelText;

    [SerializeField]
    private GameObject starsPanel;
    
    [SerializeField]
    private GameObject[] stars;

    [SerializeField]
    private Image lockImage;

    [SerializeField]
    private Button levelButton;

    public void Construct(ILevelSelector levelSelector)
    {
        base.Construct();

        this.levelSelector = levelSelector;

        // The number never changes; setting it here lets the pre-warmed Levels canvas build its final text meshes.
        levelText.text = level.ToString();
    }

    protected override void OnLaunch()
    {
        base.OnLaunch();

        levelSelector.Unlocked(level, out bool unlocked, out bool nextToPLay, out int starsCount);

        if(!unlocked)
        {
            backgroundImage.sprite = lockedSprite;
            levelButton.interactable = false;
            levelText.gameObject.SetActive(false);
            lockImage.gameObject.SetActive(true);
            starsPanel.gameObject.SetActive(false);
        }
        else if (nextToPLay)
        {
            backgroundImage.sprite = nextToPlaySprite;
            levelButton.interactable = true;
            levelText.gameObject.SetActive(true);
            lockImage.gameObject.SetActive(false);
            starsPanel.gameObject.SetActive(false);
        }
        else
        {
            backgroundImage.sprite = normalSprite;
            levelButton.interactable = true;
            levelText.gameObject.SetActive(true);
            lockImage.gameObject.SetActive(false);
            starsPanel.gameObject.SetActive(true);

            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].SetActive(i < starsCount);
            }
        }
    }

    protected override void SetTexts()
    {
        base.SetTexts();

        levelText.text = level.ToString();
    }

    public void Select_ButtonHandler()
    {
        levelSelector.Select(level);
    }
}
