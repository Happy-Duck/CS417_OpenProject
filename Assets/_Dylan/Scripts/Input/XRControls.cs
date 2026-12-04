using System.Linq;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

namespace Dylan
{
    public class XRControls : MonoBehaviour
    {
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private PlayerInput playerInput;

        private GameObject[] interactors;
        private ControllerInputActionManager[] inputManagers;
        private LocomotionProvider[] locomotion;
        private InputAction[] pausedActions;
        private int consumedFrame = -1;

        internal bool RigSuspended => interactors != null;
        internal bool IsShooting => playerInput.currentActionMap == ShootingActions;
        internal bool InputBlocked => pausedActions != null || consumedFrame == Time.frameCount
            || GraphicalTutorialPanel.ModalOpen;

        internal InputActionMap GeneralActions =>
            playerInput.actions.FindActionMap("General", true);
        internal InputActionMap HelmActions => playerInput.actions.FindActionMap("Helm", true);
        internal InputActionMap MapActions => playerInput.actions.FindActionMap("Map", true);
        internal InputActionMap ShootingActions =>
            playerInput.actions.FindActionMap("Shooting", true);

        internal static bool HitsTarget(CurveInteractionCaster caster, Transform target)
        {
            if (!caster.isActiveAndEnabled) return false;
            Transform origin = caster.effectiveCastOrigin;
            return Physics.Raycast(origin.position, origin.forward, out var hit,
                caster.castDistance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.collider.transform.IsChildOf(target);
        }

        void OnEnable() => playerInput.ActivateInput();

        void OnDisable()
        {
            pausedActions = null;
            SetRigSuspended(false, false);
            playerInput.DeactivateInput();
            playerInput.currentActionMap = null;
        }

        internal bool SwitchActionMap(InputActionMap modeActions)
        {
            if (RigSuspended || modeActions.asset != playerInput.actions) return false;
            playerInput.currentActionMap = modeActions;
            SetRigSuspended(true, modeActions != ShootingActions);
            return true;
        }

        internal void Restore()
        {
            var current = playerInput.currentActionMap;
            if (current == null || current == GeneralActions) return;

            playerInput.currentActionMap = GeneralActions;
            if (pausedActions == null) SetRigSuspended(false, false);
            else PauseCurrentMap();
        }

        internal void ConsumeInput() => consumedFrame = Time.frameCount;

        internal void PauseForTutorial()
        {
            if (!isActiveAndEnabled || pausedActions != null) return;
            PauseCurrentMap();
        }

        private void PauseCurrentMap()
        {
            var map = playerInput.currentActionMap;
            pausedActions = map == null ? System.Array.Empty<InputAction>()
                : map.actions.Where(action => action.enabled).ToArray();
            SetRigSuspended(true, true);
            map?.Disable();
        }

        internal void ResumeAfterTutorial()
        {
            if (pausedActions == null) return;
            if (playerInput.inputIsActive)
                foreach (var action in pausedActions) action.Enable();
            pausedActions = null;
            bool special = playerInput.currentActionMap is { } mode && mode != GeneralActions;
            SetRigSuspended(special, special && !IsShooting);
            ConsumeInput();
        }

        private void SetRigSuspended(bool suspended, bool suspendLocomotion)
        {
            SetBehavioursSuspended(suspendLocomotion, ref locomotion);
            if (suspended == RigSuspended) return;
            if (suspended)
            {
                interactors = xrOrigin.GetComponentsInChildren<XRBaseInteractor>(true)
                    .Select(interactor => interactor.gameObject)
                    .Where(target => target.activeSelf).Distinct().ToArray();
                foreach (var target in interactors) target.SetActive(false);
                SetBehavioursSuspended(true, ref inputManagers);
            }
            else
            {
                SetBehavioursSuspended(false, ref inputManagers);
                foreach (var target in interactors)
                    if (target) target.SetActive(true);
                interactors = null;
            }
        }

        private void SetBehavioursSuspended<T>(bool suspended, ref T[] saved) where T : Behaviour
        {
            if (suspended == (saved != null)) return;
            if (suspended)
                saved = xrOrigin.GetComponentsInChildren<T>(true)
                    .Where(target => target.enabled).ToArray();
            foreach (var target in saved)
                if (target) target.enabled = !suspended;
            if (!suspended) saved = null;
        }
    }
}
