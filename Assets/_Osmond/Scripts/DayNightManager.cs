using _Sharyq;
using Dylan;
using Osmond;
using Shared;
using UnityEngine;
using UnityEngine.Events;

public class DayNightManager : MonoBehaviour
{
    public UnityEvent OnDayStarted;
    public UnityEvent OnNightStarted;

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
        if (!cookingEvents) return;
        cookingEvents.OnCompleted.AddListener(IncrementDishes);
    }

    public int CompletedDishes = 0;

    private void IncrementDishes()
    {
        CompletedDishes++;
    }

    /// <summary>
    /// Sets the skybox to daytime, undocks the ship
    /// </summary>
    public void StartDay()
    {
        if (summaryScreenManager != null) summaryScreenManager.gameObject.SetActive(false);
        if (steeringController)
            steeringController.enabled = true;

        RenderSettings.skybox = dayBox;
        DynamicGI.UpdateEnvironment();
        OnDayStarted.Invoke();
        ResetDailyStats();
    }

    /// <summary>
    /// Ship should be docked by now
    /// </summary>
    public void EndDay()
    {
        if (shipAutopilot)
            shipAutopilot.CancelAutopilot();
        if (steeringController)
            steeringController.enabled = false;
        OnNightStarted.Invoke();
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

    public void NavigateToPort()
    {

    }

    /// <summary>
    /// Resets daily stats (shocker)
    /// </summary>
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
