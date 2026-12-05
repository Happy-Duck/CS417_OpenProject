using System.Collections.Generic;
using UnityEngine;

public class EOD_StatsController : MonoBehaviour
{
    public EOD_StatDisplay[] StatDisplays;

    /// <summary>
    /// Target Numbers are, in order:
    /// 1. Doubloons Earned
    /// 2. # Fish Caught
    /// 3. Catches (Perfect, Good, Failed)
    /// 4. Dishes Prepared
    /// 5. Customers Served/Lost
    /// 6. Tips Earned
    /// Last: Day Evaluation
    /// </summary>
    public float[] DisplayTargetNumbers;
    //public Dictionary<EOD_StatDisplay, float> DisplayToTargetNumberMapping;

    private int currentBox = 0;

    private void Start()
    {
        StartNextStatTicking();
    }

    public void StartNextStatTicking()
    {
        if (currentBox >= StatDisplays.Length)
        {
            return;
        }
        StatDisplays[currentBox].StartStatTicking(DisplayTargetNumbers[currentBox]);
        currentBox++;
    }
}
