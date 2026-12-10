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

    // spending doesn't lower what was earned today
    public void Subtract(int amount, int tips = 0)
    {
        dubloons -= amount;
    }

    public void ResetDailyNumbers()
    {
        todaysDubloons = 0;
        todaysTips = 0;
    }
}
