using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace _Sharyq
{
    public class RodCasting : MonoBehaviour
    {
        [Header("Traits")]
        [SerializeField] private GameObject hookObject;
        [SerializeField] private float castMultiplier = 6f;
        [SerializeField] private float maxCastSpeed = 40f;
        [SerializeField] private float minSwingSpeed = 0.5f;
        [SerializeField, Range(0.2f, 0.9f)] private float swingThreshold = 0.5f;

        [Header("Rope")]
        [SerializeField] private RopeBuilder rope;
        [SerializeField] private Transform xrOrigin;

        [Header("Right hand Cast Controls")]
        [SerializeField] private InputActionReference castActionRightHandAsset;
        [SerializeField] private InputActionProperty velocityRightAction;

        [Header("Left hand Cast Controls")]
        [SerializeField] private InputActionReference castActionLeftHandAsset;
        [SerializeField] private InputActionProperty velocityLeftAction;

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip castClip;
        [SerializeField] private Vector2 castPitchRange = new Vector2(0.9f, 1.3f);

        [Header("Debug")]
        [SerializeField] private bool useDebugVelocity = false;
        [SerializeField] private float debugVelocity = 10f;
        [SerializeField] private Transform debugForwardSource;

        private XRGrabInteractable _grabInteractable;
        private NearFarInteractor _interactor;
        private Rigidbody _rb;

        private InputActionReference _handToUse;
        private InputActionProperty _velocityToUse;

        private readonly List<Vector3> _swingSamples = new();
        private bool _isCasting;

        private void Awake()
        {
            _grabInteractable = GetComponent<XRGrabInteractable>();
            if (_grabInteractable == null)
                Debug.LogWarning("No XRGrabInteractable component found on " + gameObject.name);
            else
            {
                _grabInteractable.selectEntered.AddListener(OnGrabbed);
                _grabInteractable.selectExited.AddListener(OnReleased);
            }

            if (rope == null)
                Debug.LogWarning("No RopeBuilder assigned on " + gameObject.name);
            if (xrOrigin == null)
                Debug.LogWarning("No XR Origin assigned on " + gameObject.name + "; cast direction may be wrong.");

            if (hookObject != null)
                hookObject.transform.SetParent(null, true);
        }

        private void OnEnable()
        {
            EnableCastInteraction();
        }

        private void OnDisable()
        {
            DisableCastInteraction();
        }

        private void Update()
        {
            if (!_isCasting || _velocityToUse.action == null) return;
            _swingSamples.Add(ReadWorldVelocity());
        }

        public void OnGrabbed(SelectEnterEventArgs arg0)
        {
            _interactor = _grabInteractable.firstInteractorSelecting as NearFarInteractor;
            if (_interactor == null) return;

            // make sure we don't double-subscribe if the hand changes
            DisableCastInteraction();

            switch (_interactor.handedness)
            {
                case InteractorHandedness.Left:
                    _handToUse = castActionLeftHandAsset;
                    _velocityToUse = velocityLeftAction;
                    break;
                case InteractorHandedness.Right:
                    _handToUse = castActionRightHandAsset;
                    _velocityToUse = velocityRightAction;
                    break;
                default:
                    _handToUse = null;
                    break;
            }

            EnableCastInteraction();
        }

        public void OnReleased(SelectExitEventArgs arg0)
        {
            DisableCastInteraction();
            _isCasting = false;
            _swingSamples.Clear();
            _interactor = null;
            _handToUse = null;

            ReelIn();
            //_rb.linearVelocity = Vector3.zero;
        }

        // Hook this to a button / UnityEvent to reel the hook back in
        public void ReelIn()
        {
            if (rope != null) rope.ResetToHeld();
        }

        // Kept so existing UnityEvents still work
        public void RemoveHookAndDisable() => DestroySelf();

        /// <summary>
        /// Destroys the rod, its rope (segments, line, joints on the hook) and leaves the hook alive.
        /// </summary>
        public void DestroySelf()
        {
            DisableCastInteraction();
            _isCasting = false;
            _swingSamples.Clear();

            // make sure the hook isn't destroyed along with the rod
            if (hookObject != null && hookObject.transform.IsChildOf(transform))
                hookObject.transform.SetParent(null, true);

            if (rope != null)
            {
                rope.DestroyRope();
                if (!rope.transform.IsChildOf(transform))
                    Destroy(rope.gameObject); // rope lives on a separate object
            }

            Destroy(gameObject);
        }

        private void EnableCastInteraction()
        {
            if (_handToUse == null) return;
            _handToUse.action.started += StartCasting;
            _handToUse.action.canceled += FinishedCasting;
            _handToUse.action.Enable();
            _velocityToUse.action?.Enable();
        }

        private void DisableCastInteraction()
        {
            if (_handToUse == null) return;
            _handToUse.action.started -= StartCasting;
            _handToUse.action.canceled -= FinishedCasting;
            _handToUse.action.Disable();
            _velocityToUse.action?.Disable();
        }

        private void StartCasting(InputAction.CallbackContext obj)
        {
            // TODO: ADD JUICE TO WIND UP
            _swingSamples.Clear();
            _isCasting = true;
        }

        private void FinishedCasting(InputAction.CallbackContext obj)
        {
            _isCasting = false;
            if (rope == null || !rope.IsHeld) return;

            if (_velocityToUse.action != null)
                _swingSamples.Add(ReadWorldVelocity());

            Vector3 worldVel = useDebugVelocity
                ? GetDebugForward() * debugVelocity
                : ComputeSwingVelocity();

            worldVel = Vector3.ClampMagnitude(worldVel * castMultiplier, maxCastSpeed);

            Debug.Log($"Casted with Speed: {worldVel.magnitude:F2} u/s ({_swingSamples.Count} samples)");

            float speed = worldVel.magnitude;
            if (audioSource != null && castClip != null && speed > 0.01f)
            {
                float t = Mathf.Clamp01(speed / maxCastSpeed);
                audioSource.pitch = Mathf.Lerp(castPitchRange.x, castPitchRange.y, t);
                audioSource.PlayOneShot(castClip, Mathf.Lerp(0.5f, 1f, t));
            }

            rope.Cast(worldVel);
            _swingSamples.Clear();
        }

        private Vector3 ReadWorldVelocity()
        {
            Vector3 trackingVel = _velocityToUse.action.ReadValue<Vector3>();
            Transform space = xrOrigin != null ? xrOrigin : transform;
            return space.TransformDirection(trackingVel);
        }

        // Uses the whole swing (trigger press -> release): finds the peak speed, then averages
        // the direction of the fast part only, so the wind-up/backswing can't cancel the throw.
        private Vector3 ComputeSwingVelocity()
        {
            float peak = 0f;
            foreach (var v in _swingSamples)
                peak = Mathf.Max(peak, v.magnitude);

            if (peak < minSwingSpeed) return Vector3.zero;

            Vector3 weighted = Vector3.zero;
            foreach (var v in _swingSamples)
            {
                float s = v.magnitude;
                if (s >= peak * swingThreshold) weighted += v * s;
            }

            return weighted.sqrMagnitude > 0.0001f ? weighted.normalized * peak : Vector3.zero;
        }

        private Vector3 GetDebugForward()
        {
            Transform source = debugForwardSource;
            if (source == null && Camera.main != null) source = Camera.main.transform;
            if (source == null) source = xrOrigin != null ? xrOrigin : transform;

            // Flatten so looking up/down doesn't change the cast heading, then add a little loft
            Vector3 flat = Vector3.ProjectOnPlane(source.forward, Vector3.up);
            Vector3 dir = flat.sqrMagnitude > 0.0001f ? flat.normalized : source.forward;
            return (dir + Vector3.up * 0.3f).normalized;
        }

        private void OnDestroy()
        {
            if (_grabInteractable == null) return;
            _grabInteractable.selectEntered.RemoveListener(OnGrabbed);
            _grabInteractable.selectExited.RemoveListener(OnReleased);
        }
    }
}