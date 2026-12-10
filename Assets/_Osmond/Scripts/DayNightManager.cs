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

    [Tooltip("Target transform to teleport the player to when night ends (e.g. 'helm teleport point'). Falls back to finding 'helm teleport point' or ShipLink.Board() if unassigned.")]
    [SerializeField]
    private Transform helmTeleportPoint;


    [Header("Sea Timer & Return-to-Port Prompt")]
    [Tooltip("Seconds out at sea before showing the EndDay return-to-port prompt (900s = 15 minutes).")]
    [SerializeField] private float maxSeaDurationSeconds = 900f;
    [SerializeField] private GameObject endDayPrefab;
    [SerializeField] private float endDayPromptDistance = 2.2f;
    [SerializeField] private float endDayPromptHeightOffset = -0.1f;

    [Header("End-of-Night Prompt")]
    [SerializeField] private GameObject endNightPrefab;
    [SerializeField] private float endNightPromptDistance = 2.2f;
    [SerializeField] private float endNightPromptHeightOffset = -0.1f;

    [Header("Phase Buttons (each shown only in its own phase)")]
    [Tooltip("The 'Go to Port' button: day only.")]
    [SerializeField] private GameObject goToPortControl;
    [Tooltip("The 'Start Night' button: docked only.")]
    [SerializeField] private GameObject startNightControl;
    [Tooltip("The 'End Night' button: night only.")]
    [SerializeField] private GameObject endNightControl;

    [Tooltip("Shared stat, +1 each time a night ends.")]
    [SerializeField] private Stat daysCompleted;

    public int CompletedDishes = 0;

    private const float NightShiftStartGraceSeconds = 1f;

    private Phase phase = Phase.Day;
    private float seaTimer;
    private bool endDayPromptShown;
    private bool endNightPromptShown;
    private int nightStartFrame = -1;
    private Coroutine endNightRoutine;
    private GameObject endDayInstance;
    private Button endDayButton;
    private GameObject endNightInstance;
    private Button endNightButton;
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
        if (phase == Phase.Day) SetSkybox(dayBox);
        RefreshPhaseControls();
    }

    private void OnDestroy()
    {
        if (endDayButton != null) endDayButton.onClick.RemoveListener(NavigateToPort);
        if (endNightButton != null) endNightButton.onClick.RemoveListener(EndNight);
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

        if (summaryScreenManager != null && summaryScreenManager.gameObject.activeInHierarchy) return;

        if (phase == Phase.Day)
        {
            if (endDayPromptShown) return;

            seaTimer += Time.deltaTime;
            if (seaTimer >= maxSeaDurationSeconds)
            {
                endDayPromptShown = true;
                ShowEndDayPrompt();
            }
            return;
        }

        if (phase == Phase.Night && !endNightPromptShown && Time.frameCount > nightStartFrame + 1)
        {
            if (IsNightServiceFinished())
            {
                endNightPromptShown = true;
                ShowEndNightPrompt();
            }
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
        endNightPromptShown = false;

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
        if (phase == Phase.Docked || phase == Phase.Night || phase == Phase.Summary) return;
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
        if (phase != Phase.Docked) return;
        TransitionTo(Phase.Night);
        endNightPromptShown = false;
        nightStartFrame = Time.frameCount;
        SetSkybox(nightBox);
        if (customerSpawner != null) customerSpawner.nightShift = true;
    }

    /// <summary>
    /// Teleports the player to the helm and begins End-of-Day Summary Screen showing.
    /// </summary>
    public void EndNight()
    {
        if (phase != Phase.Night) return;
        bool waitShift = customerSpawner != null && customerSpawner.nightShift;
        TransitionTo(Phase.Summary);
        if (daysCompleted != null) daysCompleted.Add(1);
        TeleportToHelm();
        if (customerSpawner != null) customerSpawner.nightShift = false;

        if (waitShift && gameObject.activeInHierarchy)
            endNightRoutine = StartCoroutine(ShowSummaryNextFrame());
        else if (summaryScreenManager != null)
            summaryScreenManager.gameObject.SetActive(true);
    }

    private void TeleportToHelm()
    {
        Transform target = helmTeleportPoint;
        if (target == null)
        {
            GameObject found = GameObject.Find("HelmTeleportPoint");
            if (found != null) target = found.transform;
        }

        if (target != null)
        {
            PlayerRig.TeleportTo(target.position, target.rotation);
            return;
        }

        if (ShipLink.Active != null) ShipLink.Active.Board();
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
        //StartNight();
    }

    public void NavigateToPort()
    {
        if (phase != Phase.Day) return;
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
        //StartNight();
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

    private bool IsNightServiceFinished()
    {
        if (customerSpawner == null || !customerSpawner.isActiveAndEnabled || !customerSpawner.nightShift) return false;
        if (customerSpawner.food == null || customerSpawner.food.HasFood()) return false;
        if (customerSpawner.queue != null && customerSpawner.queue.Count > 0) return false;

        if (customerSpawner.seats != null)
        {
            foreach (CustomerSeat seat in customerSpawner.seats)
            {
                if (seat != null && seat.isTaken) return false;
            }
        }

        return FindAnyObjectByType<Customer>(FindObjectsInactive.Exclude) == null;
    }

    private void ShowEndDayPrompt()
    {
        // Toggling off invokes SteeringController.OnDisable(), exiting helm/map and re-enabling XR raycasters.
        if (steeringController != null && steeringController.enabled)
        {
            steeringController.enabled = false;
            steeringController.enabled = true;
        }

        ShowPrompt(endDayPrefab, ref endDayInstance, ref endDayButton, NavigateToPort, endDayPromptDistance, endDayPromptHeightOffset);
    }

    private void ShowEndNightPrompt()
    {
        if (endNightPrefab == null)
        {
            EndNight();
            return;
        }

        ShowPrompt(endNightPrefab, ref endNightInstance, ref endNightButton, EndNight, endNightPromptDistance, endNightPromptHeightOffset);
    }

    private void ShowPrompt(
        GameObject prefab,
        ref GameObject instance,
        ref Button button,
        UnityAction onClick,
        float distance,
        float heightOffset)
    {
        if (prefab == null) return;

        if (instance == null)
        {
            instance = prefab.scene.IsValid() ? prefab : Instantiate(prefab);
            button = instance.GetComponentInChildren<Button>(true);
            if (button != null) button.onClick.AddListener(onClick);
        }

        if (Camera.main != null)
        {
            Transform cam = Camera.main.transform;
            Transform ui = instance.transform;
            ui.SetParent(null, false);
            ui.localScale = prefab.transform.localScale;
            Vector3 flatFwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up);
            ui.position = cam.position + (flatFwd.sqrMagnitude > 0.0001f ? flatFwd.normalized : cam.forward) * distance + Vector3.up * heightOffset;
            ui.rotation = Quaternion.LookRotation(ui.position - cam.position, Vector3.up);

            Transform ship = ShipLink.Active != null && ShipLink.Active.Ship != null ? ShipLink.Active.Ship
                : shipAutopilot != null ? shipAutopilot.transform
                : shipControl != null ? shipControl.transform : null;
            if ((ShipLink.Active == null || ShipLink.Active.Aboard) && ship != null)
                ui.SetParent(ship, true);
        }

        instance.SetActive(true);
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
        if (endNightInstance != null) endNightInstance.SetActive(false);
        phase = next;
        // the ship's rowboat is put away while it sails itself home, so going ashore can't strand it at sea
        if (ShipLink.Active != null) ShipLink.Active.BoatLocked = next == Phase.Returning || next == Phase.FallbackReturning;
        RefreshPhaseControls();
    }

    private void RefreshPhaseControls()
    {
        if (goToPortControl != null) goToPortControl.SetActive(phase == Phase.Day);
        if (startNightControl != null) startNightControl.SetActive(phase == Phase.Docked);
        if (endNightControl != null) endNightControl.SetActive(phase == Phase.Night);
    }

    private static void SetSkybox(Material skybox)
    {
        if (skybox == null) return;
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
