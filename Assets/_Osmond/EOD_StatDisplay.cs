using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Osmond
{
    [System.Serializable]
    public struct StatToDisplay
    {
        public float targetNum;
        public Color color;
    }
}


public class EOD_StatDisplay : MonoBehaviour
{
    public UnityEvent FinishedTicking;

    [SerializeField]
    private TMP_Text TextBox;

    [SerializeField]
    private float maxNumSpeedThreshold = 100000;

    [SerializeField]
    private float secondTickDelay = 0.01f;

    [SerializeField]
    private float maxTickingDuration = 5f;

    private void Start()
    {
        // Goal: Display 10k Doubloons in 2.5 seconds
        // That's 4000 doubloons per second
        // Which, with 0.1s per tick, is 400 doubloons per tick
        // So we do 10k / (2.5 / 0.1) = 10k / 25 = 400

        //float amountPerTick = TargetNumber / (maxTickingDuration / secondTickDelay);
        //StartCoroutine(TickBoxText(secondTickDelay, amountPerTick));
        //StartStatTicking(10000);
    }

    public void StartStatTicking(List<Osmond.StatToDisplay> stats)
    {
        StartCoroutine(TickBoxText(stats));
    }

    private IEnumerator TickBoxText(List<Osmond.StatToDisplay> stats)
    {
        if (stats == null || stats.Count == 0)
        {
            TextBox.text = "";
            FinishedTicking.Invoke();
            yield break;
        }

        string completedText = "";
        float durationPerStat = maxTickingDuration / stats.Count;

        for (int i = 0; i < stats.Count; i++)
        {
            float currentAmount = 0f;
            string hexCode = ColorUtility.ToHtmlStringRGB(stats[i].color);
            float amountPerTick = (stats[i].targetNum / (durationPerStat / secondTickDelay));

            do
            {
                currentAmount += amountPerTick;
                currentAmount = Mathf.Clamp(currentAmount, 0f, stats[i].targetNum);
                TextBox.text = $"{completedText}<color=#{hexCode}>{Mathf.Round(currentAmount)}</color>";
                yield return new WaitForSeconds(secondTickDelay);
            }
            while (currentAmount < stats[i].targetNum);

            completedText += $"<color=#{hexCode}>{Mathf.Round(stats[i].targetNum)}</color>";

            if (i < stats.Count - 1)
            {
                completedText += " / ";
            }

            TextBox.text = completedText;
        }

        FinishedTicking.Invoke();
    }
}
