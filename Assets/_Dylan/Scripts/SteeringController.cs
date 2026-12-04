using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Dylan
{
    public class SteeringController : MonoBehaviour
    {
        [SerializeField] private HelmControl helm;
        [SerializeField] private ThrottleControl throttle;
        [SerializeField] private GameObject steeringHUD;
        [SerializeField] private Sail[] sails = System.Array.Empty<Sail>();
        [SerializeField] private XRControls xrControls;
        [SerializeField] private MapTable mapTable;
        [SerializeField] private ShipAutopilot autopilot;
        [SerializeField] private TutorialDirector tutorials;
        [SerializeField] private SailingEvents sailingEvents;

        [Header("Player")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private Transform station;
        [SerializeField] private Transform mapStation;
        [SerializeField, Min(0f)] private float steeringHeightOffset = 0.7f;
        [SerializeField] private TrackedPoseDriver leftController;
        [SerializeField] private TrackedPoseDriver rightController;
        [SerializeField] private Transform leftVisual;
        [SerializeField] private Transform rightVisual;

        [System.Serializable]
        private struct Sail
        {
            public GameObject lowered;
            public GameObject raised;
        }

        public enum Mode { General, Map, Steering, Autopiloting, HelmBraking }

        public Mode CurrentMode { get; private set; }
        public float WheelAngle => helm.WheelAngle;
        public float SteeringInput => helm.SteeringInput;
        public float SpeedPercent => throttle.SpeedPercent;

        private InputAction leftTrigger;
        private InputAction rightTrigger;
        private CurveInteractionCaster leftRay;
        private CurveInteractionCaster rightRay;

        private Mode DefaultMode => autopilot.IsAutopilot ? Mode.Autopiloting : Mode.General;

        void Awake()
        {
            var generalActions = xrControls.GeneralActions;
            leftTrigger = generalActions.FindAction("LeftTrigger", true);
            rightTrigger = generalActions.FindAction("RightTrigger", true);

            leftRay = (CurveInteractionCaster)leftController
                .GetComponentInChildren<NearFarInteractor>(true).farInteractionCaster;
            rightRay = (CurveInteractionCaster)rightController
                .GetComponentInChildren<NearFarInteractor>(true).farInteractionCaster;
        }

        void OnDisable()
        {
            if (CurrentMode == Mode.Map) ExitMap();
            else ExitHelm();
        }

        void Update()
        {
            if (tutorials.UpdateInput(leftRay.castOrigin, rightRay.castOrigin))
            {
                xrControls.ConsumeInput();
                return;
            }

            switch (CurrentMode)
            {
                case Mode.General:
                case Mode.Autopiloting:
                    CurrentMode = DefaultMode;
                    if (TriggerHits(mapTable.transform)) EnterMap();
                    if (TriggerHits(transform)) EnterHelm();
                    break;

                case Mode.Map:
                    if (mapTable.CloseRequested) ExitMap();
                    else mapTable.UpdateInput();
                    break;

                case Mode.Steering:
                case Mode.HelmBraking:
                    if (helm.ExitRequested)
                    {
                        ExitHelm();
                        break;
                    }

                    if (CurrentMode == Mode.HelmBraking)
                    {
                        if (throttle.HasInput()) autopilot.TakeManualControl();
                        if (autopilot.IsAutopilot) break;
                        CurrentMode = Mode.Steering;
                    }

                    throttle.UpdateThrottle();
                    break;
            }
        }

        void LateUpdate()
        {
            if (tutorials.ShowingTutorial) return;
            if (CurrentMode is Mode.Steering or Mode.HelmBraking) 
                helm.UpdateWheel(leftController, rightController);
            else if (CurrentMode == Mode.Map) mapTable.UpdatePortDisplay();
        }

        // Press Trigger while pointing the target.
        private bool TriggerHits(Transform target) =>
            (leftTrigger.triggered && XRControls.HitsTarget(leftRay, target))
            || (rightTrigger.triggered && XRControls.HitsTarget(rightRay, target));

        private void EnterMap()
        {
            if (!xrControls.SwitchActionMap(xrControls.MapActions)) return;

            if (mapStation) EnterStation(mapStation);
            CurrentMode = Mode.Map;
            mapTable.Open();
            sailingEvents.OnStationEntered.Invoke(this, CurrentMode);
        }

        private void ExitMap()
        {
            CurrentMode = DefaultMode;
            mapTable.Close();
            xrControls.Restore();
        }

        private void EnterHelm()
        {
            if (!xrControls.SwitchActionMap(xrControls.HelmActions)) return;

            EnterStation(station, steeringHeightOffset);

            helm.Begin(leftVisual, rightVisual);
            throttle.Begin();
            autopilot.CancelAutopilot();
            CurrentMode = autopilot.IsAutopilot ? Mode.HelmBraking : Mode.Steering;
            SetSteeringView(true);
            sailingEvents.OnStationEntered.Invoke(this, CurrentMode);
        }

        private void ExitHelm()
        {
            if (CurrentMode is not (Mode.Steering or Mode.HelmBraking)) return;

            CurrentMode = DefaultMode;
            SetSteeringView(false);
            helm.End();
            PlaceAtStation(station, 0f);
            xrControls.Restore();
        }

        private void SetSteeringView(bool steering)
        {
            steeringHUD.SetActive(steering);
            foreach (var sail in sails)
            {
                sail.lowered.SetActive(!steering);
                sail.raised.SetActive(steering);
            }
        }

        private void EnterStation(Transform target, float heightOffset = 0f)
        {
            xrOrigin.RotateAroundCameraUsingOriginUp(
                Mathf.DeltaAngle(xrOrigin.Camera.transform.eulerAngles.y, target.eulerAngles.y));
            PlaceAtStation(target, heightOffset);
        }

        private void PlaceAtStation(Transform target, float heightOffset)
        {
            float height = xrOrigin.CameraInOriginSpaceHeight + heightOffset;
            xrOrigin.MoveCameraToWorldLocation(target.position + target.up * height);
            Physics.SyncTransforms();
        }
    }
}
