using System;
using System.Collections.Generic;
using Alyssa;
using Osmond;
using UnityEngine;
using UnityEngine.UI;

namespace Osmond
{
    [System.Serializable]
    public struct StatTutorialEntry
    {
        public StatType statType;
        public string title;
        [TextArea]
        public string[] pages;
    }
}

public class EODStatTutorial : MonoBehaviour
{
    [Header("References")]
    [SerializeField]
    private EOD_StatsController eodStatsController;

    [SerializeField]
    private GameObject NextButton;

    [Header("Next Button Popup (7)")]
    [SerializeField]
    private string nextButtonTitle = "Upgrades Ready";

    [SerializeField]
    [TextArea]
    private string nextButtonMessage = "Press this button to open the Upgrade Menu and spend your doubloons!";

    [SerializeField]
    private Vector3 nextButtonOffset = new Vector3(0f, 0.2f, 0f);

    [Header("Stat Popups (1 - 6)")]
    [SerializeField]
    private StatTutorialEntry[] statTutorials = new StatTutorialEntry[]
    {
        new StatTutorialEntry
        {
            statType = StatType.DoubloonsEarned,
            title = "Doubloons Earned",
            pages = new[] { "Total doubloons you earned today from serving dishes" }
        },
        new StatTutorialEntry
        {
            statType = StatType.FishCaught,
            title = "Fish Caught",
            pages = new[] { "Total number of ranked fish you reeled in today (Perfect and Good catches)." }
        },
        new StatTutorialEntry
        {
            statType = StatType.CatchQuality,
            title = "Catch Quality",
            pages = new[] { "Today's ranked catches: Perfect (gold), Good (blue), and Failed (grey)" }
        },
        new StatTutorialEntry
        {
            statType = StatType.DishesPrepared,
            title = "Dishes Prepared",
            pages = new[] { "Total number of dishes you prepared in the kitchen today." }
        },
        new StatTutorialEntry
        {
            statType = StatType.CustomersServedLost,
            title = "Customers Served / Lost",
            pages = new[] { "Customers you served (blue) versus customers who lost left (grey)." }
        },
        new StatTutorialEntry
        {
            statType = StatType.TipsEarned,
            title = "Tips Earned",
            pages = new[] { "Bonus doubloons earned from happy customers, Serving customers quickly increases your tips." }
        },
    };

    [Header("Popup Display")]
    [SerializeField]
    private Vector3 offset = new Vector3(0f, 0.25f, 0f);

    [SerializeField]
    private float characterSize = 0.008f;

    [SerializeField]
    private TutorialPanel.PanelStyle style = new TutorialPanel.PanelStyle { maxCharsPerLine = 38 };

    private static readonly HashSet<StatType> seenStats = new HashSet<StatType>();
    private static bool seenNextButton = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        seenStats.Clear();
        seenNextButton = false;
    }

    private TutorialPanel activePanel;
    private Button nextButtonComponent;

    private void Awake()
    {
        if (eodStatsController == null)
            eodStatsController = GetComponent<EOD_StatsController>();

        if (eodStatsController == null)
            eodStatsController = GetComponentInChildren<EOD_StatsController>(true);

        if (eodStatsController == null)
            eodStatsController = GetComponentInParent<EOD_StatsController>();

        if (NextButton != null)
            nextButtonComponent = NextButton.GetComponent<Button>();
    }

    private void OnEnable()
    {
        if (eodStatsController != null)
        {
            eodStatsController.OnStatRowFinished += HandleStatRowFinished;
            eodStatsController.FinishedShowingGrade.AddListener(ShowNextButtonTutorial);
        }

        if (nextButtonComponent != null)
            nextButtonComponent.onClick.AddListener(HandleNextButtonClicked);
    }

    private void OnDisable()
    {
        if (eodStatsController != null)
        {
            eodStatsController.OnStatRowFinished -= HandleStatRowFinished;
            eodStatsController.FinishedShowingGrade.RemoveListener(ShowNextButtonTutorial);
        }

        if (nextButtonComponent != null)
            nextButtonComponent.onClick.RemoveListener(HandleNextButtonClicked);

        DismissActivePanel();
    }

    private void OnDestroy()
    {
        if (eodStatsController != null)
        {
            eodStatsController.OnStatRowFinished -= HandleStatRowFinished;
            eodStatsController.FinishedShowingGrade.RemoveListener(ShowNextButtonTutorial);
        }

        if (nextButtonComponent != null)
            nextButtonComponent.onClick.RemoveListener(HandleNextButtonClicked);

        DismissActivePanel();
    }

    public void ShowNextButtonTutorial()
    {
        if (seenNextButton) return;

        seenNextButton = true;
        DismissActivePanel();

        Transform target = NextButton != null ? NextButton.transform : transform;
        activePanel = TutorialPanel.Create(
            nextButtonTitle,
            new[] { nextButtonMessage },
            target,
            nextButtonOffset,
            false,
            0f,
            characterSize,
            style,
            _ => activePanel = null
        );
    }

    private void HandleNextButtonClicked()
    {
        seenNextButton = true;
        DismissActivePanel();
    }

    private bool HandleStatRowFinished(StatRow row, Action onTutorialClosed)
    {
        if (seenStats.Contains(row.type)) return false;
        if (!TryGetTutorial(row.type, out StatTutorialEntry entry)) return false;

        DismissActivePanel();

        Transform target = row.statDisplay != null ? row.statDisplay.transform : transform;
        activePanel = TutorialPanel.Create(
            entry.title,
            entry.pages,
            target,
            offset,
            true,
            0f,
            characterSize,
            style,
            _ =>
            {
                activePanel = null;
                seenStats.Add(row.type);
                onTutorialClosed?.Invoke();
            }
        );

        return true;
    }

    private bool TryGetTutorial(StatType statType, out StatTutorialEntry result)
    {
        foreach (StatTutorialEntry entry in statTutorials)
        {
            if (entry.statType == statType && entry.pages != null && entry.pages.Length > 0)
            {
                result = entry;
                return true;
            }
        }

        result = default;
        return false;
    }

    private void DismissActivePanel()
    {
        if (activePanel == null) return;

        activePanel.Dismiss(true);
        activePanel = null;
    }
}
