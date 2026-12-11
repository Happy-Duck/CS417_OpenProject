using Osmond;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;
using _Sharyq;
using System;
using TMPro;
using UnityEngine.Events;


namespace Osmond
{
    [System.Serializable]
    public struct StatRow
    {
        public EOD_StatDisplay statDisplay;
        [Tooltip("Note: For multi-number fields, enter values from left to right. For example, 5 perfect, 2 good, and 3 failed catches would need to be entered as stats = [{5, Color=Yellow}, {2, Color=Blue {Color=Dark Grey}]")]
        public List<StatToDisplay> stats;
        public StatType type;
        [Tooltip("Optional: the row's title, for rows whose wording changes (Discoveries shows the next goal under it).")]
        public TMP_Text title;
    } 

    [System.Serializable]
    public struct GradeTier
    {
        public float minScore;
        public string letter;
        public Color color;
    }

    public enum StatType
    {
        DoubloonsEarned, 
        FishCaught, 
        CatchQuality, 
        DishesPrepared, 
        CustomersServedLost,
        TipsEarned,
        // Rishi's exploration: discoveries charted / total, with the next goal under the title. Not graded.
        IslandsCharted
    }
}

public class EOD_StatsController : MonoBehaviour
{
    public UnityEvent FinishedShowingGrade;
    public event Func<StatRow, Action, bool> OnStatRowFinished;

    [Header("Boxes to fill w/ Text")]
    [SerializeField]
    private TMP_Text gradeBox;

    [SerializeField]
    private Osmond.StatRow[] rowsToFill;

    [Header("References for Statistics Retrieval")]
    [SerializeField]
    private DayNightManager dayNightManager;

    [SerializeField]
    private Dubloons dubloons;

    [SerializeField]
    private CountCatches countCatches;

    [SerializeField]
    private CustomerSpawner customerSpawner;

    /// <summary>
    /// Target Numbers are, in order:
    /// 1. Doubloons Earned                 (Dubloon.cs)
    /// 2. # Fish Caught                    (CountCatches.cs)
    /// 3. Catches (Perfect, Good, Failed)  (CountCatches.cs)
    /// 4. Dishes Prepared                  (DayNightManager.cs)
    /// 5. Customers Served/Lost            (CustomerSpawner.cs)
    /// 6. Tips Earned                      (Dubloon.cs)
    /// Last: Day Evaluation
    /// 
    /// Note: For multi-number fields, enter values from left to right. For edxample, 5 perfect, 2 good, and 3 failed
    ///       catches would need to be entered as stats = [{5, Color=Green}, {2, Color=Yellow}, {Color=Red}]
    /// </summary>
    private int currentBox = 0;
    private bool waitingForTutorial = false;

    [Header("Thresholds for S Rank")]
    [SerializeField]
    private int targetDoubloons = 100;

    [SerializeField]
    private int targetFish = 10;

    [SerializeField]
    private int targetDishes = 5;

    [SerializeField]
    private int targetTips = 3;

    [Header("Weights for Final End of Day Grade. Must Sum up to 100")]
    [SerializeField]
    private int dubloonWeight = 25;

    [SerializeField]
    private int fishWeight = 15;

    [SerializeField]
    private int catchRankWeight = 20;

    [SerializeField]
    private int dishWeight = 15;

    [SerializeField]
    private int customersWeight = 15;

    [SerializeField]
    private int tipsWeight = 10;

    [SerializeField]
    private GradeTier[] gradeDistribution = new GradeTier[]
    {
        new GradeTier { minScore = 90f, letter = "S", color = new Color(0.980f, 0.800f, 0.082f, 1f) },
        new GradeTier { minScore = 75f, letter = "A", color = new Color(0.980f, 0.800f, 0.082f, 1f) },
        new GradeTier { minScore = 55f, letter = "B", color = new Color(0.231f, 0.510f, 0.965f, 1f) },
        new GradeTier { minScore = 40f, letter = "C", color = new Color(0.231f, 0.510f, 0.965f, 1f) },
        new GradeTier { minScore = 20f, letter = "D", color = new Color(0.278f, 0.333f, 0.412f, 1f) },
    };

    private static readonly GradeTier FallbackGrade = new GradeTier
    {
        minScore = 0f,
        letter = "F",
        color = new Color(0.278f, 0.333f, 0.412f, 1f),
    };


    private void Awake()
    {
        AddReferences();
    }

    private void OnEnable()
    {
        AddReferences();
        currentBox = 0;
        waitingForTutorial = false;
        if (gradeBox != null) gradeBox.text = "";
        PopulateRows();
        StartNextStatTicking();
    }

    private void AddReferences()
    {
        if (dayNightManager == null) dayNightManager = FindAnyObjectByType<DayNightManager>(FindObjectsInactive.Include);

        if (dubloons == null) dubloons = FindAnyObjectByType<Dubloons>(FindObjectsInactive.Include);

        if (countCatches == null) countCatches = FindAnyObjectByType<CountCatches>(FindObjectsInactive.Include);

        if (customerSpawner == null) customerSpawner = FindAnyObjectByType<CustomerSpawner>(FindObjectsInactive.Include);
    }

    /// <summary>
    /// Populates statistic rows with current daily totals and display colors.
    /// </summary>
    private void PopulateRows()
    {
        foreach (StatRow row in rowsToFill)
        {
            row.stats.Clear();
            Osmond.StatToDisplay displayInfo = new Osmond.StatToDisplay();
            displayInfo.color = new Color(1f, 1f, 1f, 1f);
            switch (row.type)
            {
                case StatType.DoubloonsEarned:
                    displayInfo.targetNum = dubloons != null ? dubloons.todaysDubloons : 0;
                    row.stats.Add(displayInfo);
                    break;

                case StatType.FishCaught:
                    displayInfo.targetNum = countCatches != null ? countCatches.GetTotalFish() : 0;
                    row.stats.Add(displayInfo);
                    break;

                case StatType.CatchQuality:
                    // Ignores unranked items since I don't really think it's fair to 
                    Dictionary<CatchRank, int> catchRanks = countCatches != null
                        ? countCatches.GetTotalCatchRanks()
                        : new Dictionary<CatchRank, int>();
                    (CatchRank rank, Color color)[] rankDisplayOrder =
                    {
                        (CatchRank.Perfect, new Color(0.980f, 0.800f, 0.082f, 1f)),
                        (CatchRank.Good,    new Color(0.231f, 0.510f, 0.965f, 1f)),
                        (CatchRank.Failure, new Color(0.278f, 0.333f, 0.412f, 1f)),
                    };

                    foreach (var entry in rankDisplayOrder)
                    {
                        displayInfo.color = entry.color;
                        displayInfo.targetNum = catchRanks.GetValueOrDefault(entry.rank, 0);
                        row.stats.Add(displayInfo);
                    }
                    break;

                case StatType.DishesPrepared:

                    // We track completed dishes in the Day-Night Manager
                    displayInfo.targetNum = dayNightManager != null ? dayNightManager.CompletedDishes : 0;
                    row.stats.Add(displayInfo);
                    break;

                case StatType.CustomersServedLost:
                    // Add first BLUE text for served customers
                    displayInfo.color = new Color(0.231f, 0.510f, 0.965f, 1f);
                    displayInfo.targetNum = customerSpawner != null ? customerSpawner.served : 0;

                    // Add second GREY text for customers that left
                    Osmond.StatToDisplay displayInfo2 = new Osmond.StatToDisplay();
                    displayInfo2.color = new Color(0.278f, 0.333f, 0.412f, 1f);
                    displayInfo2.targetNum = customerSpawner != null ? customerSpawner.left : 0;

                    row.stats.Add(displayInfo);
                    row.stats.Add(displayInfo2);
                    break;

                case StatType.TipsEarned:
                    displayInfo.targetNum = dubloons != null ? dubloons.todaysTips : 0;
                    row.stats.Add(displayInfo);
                    break;

                case StatType.IslandsCharted:
                    displayInfo.color = new Color(0.980f, 0.800f, 0.082f, 1f);
                    displayInfo.targetNum = Rishi.ExplorationSummary.Charted;
                    Osmond.StatToDisplay total = new Osmond.StatToDisplay();
                    total.color = new Color(0.278f, 0.333f, 0.412f, 1f);
                    total.targetNum = Rishi.ExplorationSummary.Total;
                    row.stats.Add(displayInfo);
                    row.stats.Add(total);
                    if (row.title != null)
                    {
                        string next = Rishi.ExplorationSummary.NextGoal;
                        row.title.text = string.IsNullOrEmpty(next) ? "Discoveries" : "Discoveries\n<size=55%>Next: " + next + "</size>";
                    }
                    break;
            }
        }
    }

    public void StartNextStatTicking()
    {
        if (waitingForTutorial) return;

        if (currentBox > 0 && OnStatRowFinished != null)
        {
            StatRow finishedRow = rowsToFill[currentBox - 1];
            if (OnStatRowFinished.Invoke(finishedRow, ContinueAfterTutorial))
            {
                waitingForTutorial = true;
                return;
            }
        }

        AdvanceToNextRow();
    }

    private void ContinueAfterTutorial()
    {
        waitingForTutorial = false;
        AdvanceToNextRow();
    }

    private void AdvanceToNextRow()
    {
        if (currentBox >= rowsToFill.Length)
        {
            CalcScore();
            FinishedShowingGrade.Invoke();
            return;
        }

        int boxTickTarget = currentBox;
        currentBox++;
        rowsToFill[boxTickTarget].statDisplay.StartStatTicking(rowsToFill[boxTickTarget].stats);
    }

    private void CalcScore()
    {
        float weightedSum = 0;
        float totalWeight = 0;

        foreach (StatRow row in rowsToFill)
        {
            float scoreRatio = 0f;
            float currentWeight = 0f;

            switch (row.type)
            {
                case StatType.DoubloonsEarned:
                    scoreRatio = Mathf.Clamp01(row.stats[0].targetNum / Mathf.Max(1, targetDoubloons));
                    currentWeight = dubloonWeight;
                    break;

                case StatType.FishCaught:
                    scoreRatio = Mathf.Clamp01(row.stats[0].targetNum / Mathf.Max(1, targetFish));
                    currentWeight = fishWeight;
                    break;

                case StatType.CatchQuality:
                    int perfectCatches = (int)row.stats[0].targetNum;
                    int goodCatches    = (int)row.stats[1].targetNum;
                    int failCatches    = (int)row.stats[2].targetNum;
                    int totalAttempts = perfectCatches + goodCatches + failCatches;

                    scoreRatio = (totalAttempts > 0) ? (perfectCatches + (goodCatches * 0.5f)) / totalAttempts : 0f;
                    currentWeight = catchRankWeight;
                    break;

                case StatType.DishesPrepared:
                    scoreRatio = Mathf.Clamp01(row.stats[0].targetNum / Mathf.Max(1, targetDishes));
                    currentWeight = dishWeight;
                    break;

                case StatType.CustomersServedLost:
                    int served = (int)row.stats[0].targetNum;
                    int left   = (int)row.stats[1].targetNum;

                    scoreRatio = (served > 0 && served + left > 0) ? (float)served / (served + left) : 0f;
                    currentWeight = customersWeight;
                    break;

                case StatType.TipsEarned:
                    scoreRatio = Mathf.Clamp01(row.stats[0].targetNum / Mathf.Max(1, targetTips));
                    currentWeight = tipsWeight;
                    break;
            }

            weightedSum += scoreRatio * currentWeight;
            totalWeight += currentWeight;
        }

        float finalGrade = (totalWeight > 0) ? (weightedSum / totalWeight) * 100f : 0f;
        GradeTier grade = GetGradeFromWeights(finalGrade);

        if (gradeBox != null)
        {
            string hexCode = ColorUtility.ToHtmlStringRGB(grade.color);
            gradeBox.text = $"<color=#{hexCode}>{grade.letter}</color>";
        }
    }

    private GradeTier GetGradeFromWeights(float weightedScore)
    {
        foreach (GradeTier tier in gradeDistribution)
        {
            if (weightedScore >= tier.minScore)
            {
                return tier;
            }
        }

        return FallbackGrade;
    }
}
