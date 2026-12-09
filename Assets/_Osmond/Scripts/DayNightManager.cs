using _Sharyq;
using Dylan;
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

    [SerializeField]
    private BucketBuddy bucketBuddy;

    [SerializeField]
    private Material dayBox;

    [SerializeField]
    private Material nightBox;

    [SerializeField]
    private SummaryScreenManager summaryScreenManager;

    [SerializeField]
    private ShipControl shipControl;

    [SerializeField]
    private SteeringController steeringController;

    [SerializeField]
    private ShipAutopilot shipAutopilot;

    private void Start()
    {
        cookingEvents.OnCompleted.AddListener(IncrementDishes);
    }

    public int CompletedDishes = 0;

    private void IncrementDishes()
    {
        CompletedDishes++;
    }

    /// <summary>
    /// Sets the skybox to daytime, undocks the ship, and enables bucket buddy
    /// </summary>
    public void StartDay()
    {
        if (summaryScreenManager != null) summaryScreenManager.gameObject.SetActive(false);
        if (bucketBuddy != null) bucketBuddy.enabled = true;
        steeringController.enabled = true;

        RenderSettings.skybox = dayBox;
        DynamicGI.UpdateEnvironment();
        ResetDailyStats();
    }

    /// <summary>
    /// Ship should be docked by now
    /// For now, only disable bucket buddy's passive collection
    /// </summary>

    public void EndDay()
    {
        if (bucketBuddy != null) bucketBuddy.enabled = false;

        shipAutopilot.CancelAutopilot();
        steeringController.enabled = false;
    }

    /// <summary>
    /// Skybox turns to nighttime
    /// </summary>
    public void StartNight()
    {
        RenderSettings.skybox = nightBox;
        DynamicGI.UpdateEnvironment();
    }

    /// <summary>
    /// Begins End-of-Day Summary Screen showing.
    /// </summary>
    public void EndNight()
    {
        if (summaryScreenManager != null) summaryScreenManager.gameObject.SetActive(true);
        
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
