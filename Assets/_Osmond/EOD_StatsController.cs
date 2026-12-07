using Osmond;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace Osmond
{
    [System.Serializable]
    public struct StatRow
    {
        public EOD_StatDisplay statDisplay;
        [Tooltip("Note: For multi-number fields, enter values from left to right.For edxample, 5 perfect, 2 good, and 3 failed catches would need to be entered as stats = [{5, Color=Green}, {2, Color=Yellow}, {Color=Red}]")]
        public StatToDisplay[] stats;
    }

}

public class EOD_StatsController : MonoBehaviour
{
    [SerializeField]
    private Osmond.StatRow[] rowsToFill;

    [SerializeField]
    private Dubloons dubloons;

    [SerializeField]
    private CustomerSpawner cSpawner;

    /// <summary>
    /// Target Numbers are, in order:
    /// 1. Doubloons Earned                 (Dubloon.cs)
    /// 2. # Fish Caught                    (CountCatches.cs)
    /// 3. Catches (Perfect, Good, Failed)  (CountCatches.cs)
    /// 4. Dishes Prepared                  (Plate.cs)
    /// 5. Customers Served/Lost            (CustomerSpawner.cs)
    /// 6. Tips Earned                      (Customer.cs)
    /// Last: Day Evaluation
    /// 
    /// Note: For multi-number fields, enter values from left to right. For edxample, 5 perfect, 2 good, and 3 failed
    ///       catches would need to be entered as stats = [{5, Color=Green}, {2, Color=Yellow}, {Color=Red}]
    /// </summary>
    private int currentBox = 0;

    /// <summary>
    /// 
    /// </summary>
    private void Start()
    {
        PopulateRows();
        StartNextStatTicking();
    }

    private void PopulateRows()
    {
        for (int i = 0; i < rowsToFill.Length; i++)
        {
            Osmond.StatToDisplay displayInfo = new Osmond.StatToDisplay();
            switch (i)
            {
                case 0:
                    displayInfo.color = new Color(1f, 1f, 1f, 1f);
                    displayInfo.targetNum = dubloons.todaysDubloons;
                    rowsToFill[0].stats.Append(displayInfo);
                    break;
            }
        }
    }

    public void StartNextStatTicking()
    {
        if (currentBox >= rowsToFill.Length)
        {
            CalcScore();
            return;
        }


        int boxTickTarget = currentBox;
        currentBox++;
        rowsToFill[boxTickTarget].statDisplay.StartStatTicking(rowsToFill[boxTickTarget].stats);

    }

    private void CalcScore()
    {
        Debug.Log("Calculating Grade!");
    }
}
