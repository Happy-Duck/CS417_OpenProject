using UnityEngine;

// our money
public class Dubloons : MonoBehaviour
{
    public int dubloons;

    public void Add(int amount)
    {
        dubloons += amount;
    }

    public void Subtract(int amount)
    {
        dubloons -= amount;
    }
}
