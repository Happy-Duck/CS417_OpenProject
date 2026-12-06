using UnityEngine;

// our money
public class Dubloons : MonoBehaviour
{
    public int dubloons;

    // Added by Osmond for tracking purposes
    public int todaysDubloons = 0;

    public void Add(int amount)
    {
        dubloons += amount;
    }

    public void Subtract(int amount)
    {
        dubloons -= amount;
    }
}
