using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Rendering;

[System.Serializable]
public struct StatToDisplay
{
    public float targetNum;
    public Color color;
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

    private float currentAmount = 0;
    //private float TargetNumber = 0;
    //private float amountPerTick = 0;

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

    public void StartStatTicking(StatToDisplay[] stats)
    {
        StartCoroutine(TickBoxText(stats));
    }

    private IEnumerator TickBoxText(StatToDisplay[] stats)
    {
        string toText = "";

        for (int i = 0; i < stats.Length - 1; i++)
        {
            string hexCode = ColorUtility.ToHtmlStringRGB(stats[i].color);
            float amountPerTick = (stats[i].targetNum / (maxTickingDuration / secondTickDelay)) / stats.Length;

            while (currentAmount < amountPerTick)
            {
                currentAmount += amountPerTick;
                TextBox.text = Mathf.Round(currentAmount).ToString();
                yield return new WaitForSeconds(secondTickDelay);
            }
        }
    }
}
