using UnityEngine;

// our money
public class Dubloons : MonoBehaviour
{
    public int dubloons;

    // Added by Osmond for tracking purposes
    public int todaysDubloons = 0;
    public int todaysTips = 0;

    public void Add(int amount, int tips = 0)
    {
        dubloons += amount;
        todaysDubloons += amount;
        todaysTips += tips;
    }

    public void Subtract(int amount, int tips = 0)
    {
        dubloons -= amount;
        todaysDubloons -= amount;
        todaysTips -= tips;
    }

    public void ResetDailyNumbers()
    {
        todaysDubloons = 0;
        todaysTips = 0;
    }
}
