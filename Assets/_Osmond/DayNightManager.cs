using _Sharyq;
using Osmond;
using Shared;
using UnityEngine;

public class DayNightManager : MonoBehaviour
{
    [Tooltip("Used for doubloon and tips")]
    [SerializeField]
    private Dubloons dubloons;

    [SerializeField]
    private CountCatches countCatches;

    [SerializeField]
    private CustomerSpawner customerSpawner;

    [SerializeField]
    private CookingEvents cookingEvents;

    private void Start()
    {
        cookingEvents.OnCompleted.AddListener(IncrementDishes);
    }

    public int CompletedDishes = 0;

    private void IncrementDishes()
    {
        CompletedDishes++;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public void StartDay()
    {
        return;
    }

    public void EndDay()
    {
        return;
    }

    /// <summary>
    /// Begins the cooking and serving portion of the game
    /// </summary>
    public void StartNight()
    {
        return;
    }

    /// <summary>
    /// Ends the cooking segment, begins End-of-Day Summary Screen showing.
    /// </summary>
    public void EndNight()
    {
        return;
    }

    public void ResetDailyStats()
    {
        CompletedDishes = 0;
        if (dubloons != null) dubloons.ResetDailyNumbers();
        if (countCatches != null) countCatches.ResetCounts();
        if (customerSpawner != null)
        {
            customerSpawner.served = 0;
            customerSpawner.left = 0;
        }
    }
}
