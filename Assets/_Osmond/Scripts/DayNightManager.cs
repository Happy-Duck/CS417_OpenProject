using System.Collections;
using _Sharyq;
using Dylan;
using Osmond;
using Rishi;
using Shared;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.UI;

public class DayNightManager : MonoBehaviour
{
    private enum Phase { 
        Day, 
        Returning, 
        FallbackReturning, 
        Docked, 
        Night, 
        Summary 
    }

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
    private CallBell callBell;

    [SerializeField] private CookingEvents cookingEvents;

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

    [SerializeField] 
    private Stat shipSpeed;


    [Header("Sea Timer & Return-to-Port Prompt")]
    [Tooltip("Seconds out at sea before showing the EndDay return-to-port prompt (900s = 15 minutes).")]
    [SerializeField] private float maxSeaDurationSeconds = 900f;
    [SerializeField] private GameObject endDayPrefab;
    [SerializeField] private float endDayPromptDistance = 2.2f;
    [SerializeField] private float endDayPromptHeightOffset = -0.1f;

    public int CompletedDishes = 0;

    private Phase phase = Phase.Day;
    private float seaTimer;
    private bool endDayPromptShown;
    private Coroutine endNightRoutine;
    private GameObject endDayInstance;
    private Button endDayButton;
    private NavMeshAgent shipAgent;

    private void OnEnable()
    {
        if (callBell == null)
            callBell = customerSpawner != null && customerSpawner.bell != null
                ? customerSpawner.bell
                : FindAnyObjectByType<CallBell>(FindObjectsInactive.Include);

        if (callBell != null)
        {
            callBell.Rung -= HandleBellRung;
            callBell.Rung += HandleBellRung;
        }
    }

    private void OnDisable()
    {
        if (callBell != null) callBell.Rung -= HandleBellRung;
    }

    private void Start()
    {
        if (shipAutopilot == null) shipAutopilot = FindAnyObjectByType<ShipAutopilot>();
        if (steeringController == null) steeringController = FindAnyObjectByType<SteeringController>(FindObjectsInactive.Include);
        if (cookingEvents != null) cookingEvents.OnCompleted.AddListener(IncrementDishes);
    }

    private void OnDestroy()
    {
        if (endDayButton != null) endDayButton.onClick.RemoveListener(NavigateToPort);
    }

    private void Update()
    {
        if (phase == Phase.Returning)
        {
            if (shipAutopilot == null || !shipAutopilot.IsAutopilot) EndDay();
            return;
        }

        if (phase == Phase.FallbackReturning)
        {
            if (FallbackArrived()) EndDay();
            return;
        }

        if (phase != Phase.Day || endDayPromptShown) return;
        if (summaryScreenManager != null && summaryScreenManager.gameObject.activeInHierarchy) return;

        seaTimer += Time.deltaTime;
        if (seaTimer >= maxSeaDurationSeconds)
        {
            endDayPromptShown = true;
            ShowEndDayPrompt();
        }
    }

    private void IncrementDishes() => CompletedDishes++;

    /// <summary>
    /// Sets the skybox to daytime, undocks the ship
    /// </summary>
    public void StartDay()
    {
        TransitionTo(Phase.Day);
        seaTimer = 0f;
        endDayPromptShown = false;

        if (customerSpawner != null) customerSpawner.nightShift = false;
        if (summaryScreenManager != null) summaryScreenManager.gameObject.SetActive(false);
        if (steeringController != null) steeringController.enabled = true;

        SetSkybox(dayBox);
        OnDayStarted.Invoke();
        ResetDailyStats();
    }

    /// <summary>
    /// Ship should be docked by now
    /// </summary>
    public void EndDay()
    {
        TransitionTo(Phase.Docked);
        if (shipAutopilot != null) shipAutopilot.CancelAutopilot();
        if (steeringController != null) steeringController.enabled = false;
        OnNightStarted.Invoke();
    }

    /// <summary>
    /// Skybox turns to nighttime
    /// </summary>
    public void StartNight()
    {
        TransitionTo(Phase.Night);
        SetSkybox(nightBox);
        if (customerSpawner != null) customerSpawner.nightShift = true;
    }

    /// <summary>
    /// Begins End-of-Day Summary Screen showing.
    /// </summary>
    public void EndNight()
    {
        bool waitShift = customerSpawner != null && customerSpawner.nightShift;
        TransitionTo(Phase.Summary);
        if (customerSpawner != null) customerSpawner.nightShift = false;

        if (waitShift && gameObject.activeInHierarchy)
            endNightRoutine = StartCoroutine(ShowSummaryNextFrame());
        else if (summaryScreenManager != null)
            summaryScreenManager.gameObject.SetActive(true);
    }

    private IEnumerator ShowSummaryNextFrame()
    {
        // CustomerSpawner processes nightShift changes in Update(), including collecting leftover seat coins.
        yield return null;
        endNightRoutine = null;
        if (summaryScreenManager != null) summaryScreenManager.gameObject.SetActive(true);
    }

    private void HandleBellRung()
    {
        if (phase != Phase.Docked) return;
        if (customerSpawner != null && customerSpawner.nightShift) return;
        if (summaryScreenManager != null && summaryScreenManager.gameObject.activeInHierarchy) return;
        StartNight();
    }

    public void NavigateToPort()
    {
        if (endDayInstance != null) endDayInstance.SetActive(false);
        if (ShipLink.Active != null && !ShipLink.Active.Aboard) ShipLink.Active.Board();
        if (steeringController != null) steeringController.enabled = false;

        PortDiscovery port = FindNearestPort(discoveredOnly: true);
        if (shipAutopilot != null && port != null)
        {
            if (port.transform != shipAutopilot.ActivePort) shipAutopilot.SelectPort(port);
            if (shipAutopilot.IsAutopilot) { TransitionTo(Phase.Returning); return; }
        }

        // Fallback if no port has been discovered yet: drive the ship's NavMeshAgent directly.
        if (port == null) port = FindNearestPort(discoveredOnly: false);
        if (shipAgent == null && shipAutopilot != null) shipAgent = shipAutopilot.GetComponent<NavMeshAgent>();

        var route = new NavMeshPath();
        if (port != null && shipAgent != null && shipAgent.isOnNavMesh
            && shipAgent.CalculatePath(port.Berth.position, route)
            && route.status == NavMeshPathStatus.PathComplete && shipAgent.SetPath(route))
        {
            if (shipSpeed != null) shipSpeed.SetValue(0f);
            shipAgent.updateRotation = true;
            TransitionTo(Phase.FallbackReturning);
            return;
        }

        Debug.LogWarning("[DayNightManager] Cannot force return to port: no reachable port or NavMeshAgent found.", this);
        EndDay();
    }

    private PortDiscovery FindNearestPort(bool discoveredOnly)
    {
        Vector3 shipPos = shipAutopilot != null ? shipAutopilot.transform.position : transform.position;
        PortDiscovery nearest = null;
        float bestSqr = float.MaxValue;
        WorldGenerator world = WorldGenerator.Instance;

        foreach (PortDiscovery port in FindObjectsByType<PortDiscovery>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (port == null || (discoveredOnly && !port.IsDiscovered)) continue;
            float sqr = world != null ? world.WrapDelta(shipPos, port.Berth.position).sqrMagnitude : (port.Berth.position - shipPos).sqrMagnitude;
            if (sqr < bestSqr) { bestSqr = sqr; nearest = port; }
        }

        return nearest;
    }

    private bool FallbackArrived()
    {
        if (shipAgent == null || !shipAgent.isOnNavMesh) return true;
        if (shipAgent.pathPending) return false;
        return !shipAgent.hasPath || (shipAgent.velocity.sqrMagnitude <= 0.0025f && shipAgent.remainingDistance <= shipAgent.stoppingDistance + 0.01f);
    }

    private void ShowEndDayPrompt()
    {
        if (endDayPrefab == null) return;

        // Toggling off invokes SteeringController.OnDisable(), exiting helm/map and re-enabling XR raycasters.
        if (steeringController != null && steeringController.enabled)
        {
            steeringController.enabled = false;
            steeringController.enabled = true;
        }

        if (endDayInstance == null)
        {
            endDayInstance = endDayPrefab.scene.IsValid() ? endDayPrefab : Instantiate(endDayPrefab);
            endDayButton = endDayInstance.GetComponentInChildren<Button>(true);
            if (endDayButton != null) endDayButton.onClick.AddListener(NavigateToPort);
        }

        if (Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            Transform ui = endDayInstance.transform;
            ui.SetParent(null, false);
            ui.localScale = endDayPrefab.transform.localScale;
            Vector3 flatFwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            ui.position = cam.position + (flatFwd.sqrMagnitude > 0.0001f ? flatFwd.normalized : cam.forward) * endDayPromptDistance + Vector3.up * endDayPromptHeightOffset;
            ui.rotation = Quaternion.LookRotation(ui.position - cam.position, Vector3.up);

            Transform ship = ShipLink.Active != null && ShipLink.Active.Ship != null ? ShipLink.Active.Ship
                : shipAutopilot != null ? shipAutopilot.transform
                : shipControl != null ? shipControl.transform : null;
            if ((ShipLink.Active == null || ShipLink.Active.Aboard) && ship != null)
                ui.SetParent(ship, true);
        }

        endDayInstance.SetActive(true);
    }

    private void TransitionTo(Phase next)
    {
        if (endNightRoutine != null) { StopCoroutine(endNightRoutine); endNightRoutine = null; }
        if (phase == Phase.FallbackReturning && next != Phase.FallbackReturning && shipAgent != null)
        {
            if (shipAgent.isOnNavMesh) { shipAgent.ResetPath(); shipAgent.velocity = Vector3.zero; }
            shipAgent.updateRotation = false;
        }
        if (endDayInstance != null) endDayInstance.SetActive(false);
        phase = next;
    }

    private static void SetSkybox(Material skybox)
    {
        RenderSettings.skybox = skybox;
        DynamicGI.UpdateEnvironment();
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
