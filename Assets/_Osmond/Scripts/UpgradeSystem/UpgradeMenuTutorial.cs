using Alyssa;
using UnityEngine;

public class UpgradeMenuTutorial : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private ResearchTree researchTree;

    [SerializeField]
    private Transform menuAnchor;

    [SerializeField]
    private Transform fishingTier1Node;

    [SerializeField]
    private SO_Upgrade fishingTier1Upgrade;

    [Header("Popup 8: Upgrade Menu Intro")]
    [SerializeField]
    private string menuIntroTitle = "Upgrade Menu";

    [SerializeField]
    [TextArea]
    private string[] menuIntroPages = new[]
    {
        "Welcome to the Upgrade Menu! Here, you spend the doubloons earned during the day to buy upgrades.",
        "More advanced upgrades require previous, weaker upgrades."
    };

    [SerializeField]
    private Vector3 menuIntroOffset = new Vector3(0f, 0.4f, 0f);

    [Header("Popup 9: First Fishing Rod Upgrade")]
    [SerializeField]
    private string rodPromptTitle = "First Upgrade";

    [SerializeField]
    [TextArea]
    private string rodPromptMessage = "Select and buy the Intermediate Fishing Rod upgrade to enhance your fishing rod!";

    [SerializeField]
    private Vector3 rodPromptOffset = new Vector3(0f, 0.25f, 0f);

    [Header("Popup Display")]
    [SerializeField]
    private float characterSize = 0.008f;

    [SerializeField]
    private TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle { maxCharsPerLine = 38 };

    private static bool seenMenuIntro = false;
    private static bool seenRodPrompt = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        seenMenuIntro = false;
        seenRodPrompt = false;
    }

    private TutorialPanel activePanel;

    private void Awake()
    {
        if (researchTree == null)
            researchTree = GetComponent<ResearchTree>();

        if (researchTree == null)
            researchTree = GetComponentInParent<ResearchTree>();

        if (researchTree == null)
            researchTree = GetComponentInChildren<ResearchTree>(true);
    }

    private void OnEnable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.AddListener(HandleUpgradeUnlocked);

        if (!seenMenuIntro)
        {
            ShowMenuIntroPopup();
        }
        else if (!seenRodPrompt)
        {
            TryShowRodPromptPopup();
        }
    }

    private void OnDisable()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.RemoveListener(HandleUpgradeUnlocked);

        DismissActivePanel();
    }

    private void OnDestroy()
    {
        if (researchTree != null)
            researchTree.OnUpgradeNodeUnlocked.RemoveListener(HandleUpgradeUnlocked);

        DismissActivePanel();
    }

    private void ShowMenuIntroPopup()
    {
        DismissActivePanel();

        Transform target = menuAnchor != null ? menuAnchor : transform;
        string[] pages = (menuIntroPages != null && menuIntroPages.Length > 0)
            ? menuIntroPages
            : new[] { "Spend doubloons here to unlock upgrades." };

        activePanel = TutorialPanel.Create(
            menuIntroTitle,
            pages,
            target,
            menuIntroOffset,
            true,
            0f,
            characterSize,
            style,
            _ =>
            {
                activePanel = null;
                seenMenuIntro = true;
                TryShowRodPromptPopup();
            }
        );
    }

    private void TryShowRodPromptPopup()
    {
        if (seenRodPrompt) return;

        if (fishingTier1Upgrade != null && researchTree != null && researchTree.IsUnlocked(fishingTier1Upgrade))
        {
            seenRodPrompt = true;
            return;
        }

        DismissActivePanel();

        Transform target = fishingTier1Node != null
            ? fishingTier1Node
            : (menuAnchor != null ? menuAnchor : transform);

        activePanel = TutorialPanel.Create(
            rodPromptTitle,
            new[] { rodPromptMessage },
            target,
            rodPromptOffset,
            false,
            0f,
            characterSize,
            style,
            _ => activePanel = null
        );
    }

    private void HandleUpgradeUnlocked(SO_Upgrade unlockedUpgrade)
    {
        if (fishingTier1Upgrade == null || unlockedUpgrade != fishingTier1Upgrade) return;

        seenRodPrompt = true;
        DismissActivePanel();
    }

    private void DismissActivePanel()
    {
        if (activePanel == null) return;

        activePanel.Dismiss(true);
        activePanel = null;
    }
}
