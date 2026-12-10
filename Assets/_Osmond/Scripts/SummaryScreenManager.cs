using UnityEngine;

public class SummaryScreenManager : MonoBehaviour
{
    [SerializeField]
    private GameObject UpgradeMenu;

    [SerializeField]
    private GameObject NextButton;

    [SerializeField]
    private EOD_StatsController eodStatsController;

    [SerializeField]
    private DayNightManager dayNightManager;

    [SerializeField]
    private bool hideSummaryOnOpen = false;

    private void Awake()
    {
        if (eodStatsController == null) eodStatsController = GetComponentInChildren<EOD_StatsController>(true);
        if (dayNightManager == null) dayNightManager = FindAnyObjectByType<DayNightManager>(FindObjectsInactive.Include);
    }

    private void OnEnable()
    {
        if (NextButton != null) NextButton.SetActive(false);

        if (UpgradeMenu != null) UpgradeMenu.SetActive(false);

        if (eodStatsController != null) eodStatsController.FinishedShowingGrade.AddListener(ShowNextButton);
    }

    private void OnDisable()
    {
        if (eodStatsController != null) eodStatsController.FinishedShowingGrade.RemoveListener(ShowNextButton);
    }

    public void OpenUpgradeMenu()
    {
        if (UpgradeMenu != null) UpgradeMenu.SetActive(true);

        if (hideSummaryOnOpen) gameObject.SetActive(false);
    }

    public void ShowNextButton()
    {
        if (NextButton != null) NextButton.SetActive(true);
    }

    public void EndSummary()
    {
        if (UpgradeMenu != null) UpgradeMenu.SetActive(false);

        if (dayNightManager != null)
        {
            dayNightManager.StartDay();
            return;
        }

        gameObject.SetActive(false);
    }
}
