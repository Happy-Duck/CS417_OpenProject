using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;

namespace Dylan
{
    public class ShootingController : MonoBehaviour
    {
        [SerializeField] private XRControls xrControls;
        [SerializeField] private GameObject groundPistol;
        [SerializeField] private GameObject shootingHUD;
        [SerializeField] private Bullet bulletPrefab;
        [SerializeField] private Hand left;
        [SerializeField] private Hand right;

        private InputAction exit;
        private bool equipped;

        [Serializable]
        private class Hand
        {
            [SerializeField] private CurveInteractionCaster ray;
            [SerializeField] private Transform controllerVisual;
            [SerializeField] private GameObject pistol;
            [SerializeField] private Transform muzzle;

            private InputAction pickup;
            private InputAction fire;
            private bool waitForRelease;
            private bool controllerWasVisible;
            private int shots;

            internal void Bind(InputAction trigger, InputAction fireAction)
            {
                pickup = trigger;
                fire = fireAction;
                fire.performed += Pressed;
                fire.canceled += Released;
            }

            internal void Unbind()
            {
                fire.performed -= Pressed;
                fire.canceled -= Released;
            }

            private void Pressed(InputAction.CallbackContext context)
            {
                if (!waitForRelease) shots++;
            }

            private void Released(InputAction.CallbackContext context) => waitForRelease = false;

            internal bool PicksUp(Transform target) =>
                pickup.triggered && XRControls.HitsTarget(ray, target);

            internal void SetEquipped(bool value)
            {
                if (value) controllerWasVisible = controllerVisual.gameObject.activeSelf;
                controllerVisual.gameObject.SetActive(!value && controllerWasVisible);
                pistol.SetActive(value);
                BlockHeldTrigger();
            }

            internal void BlockHeldTrigger()
            {
                shots = 0;
                waitForRelease = false;
                foreach (var control in fire.controls)
                    if (control.magnitude >= InputSystem.settings.defaultButtonPressPoint)
                        waitForRelease = true;
            }

            internal void FireShots(Bullet prefab, Transform parent)
            {
                for (int i = 0; i < shots; i++)
                    Instantiate(prefab, muzzle.position, muzzle.rotation, parent);
                shots = 0;
            }
        }

        private void Awake()
        {
            var general = xrControls.GeneralActions;
            var shooting = xrControls.ShootingActions;
            left.Bind(general["LeftTrigger"], shooting["Fire Left"]);
            right.Bind(general["RightTrigger"], shooting["Fire Right"]);
            exit = shooting["Exit Shooting"];
        }

        private void LateUpdate()
        {
            if (xrControls.InputBlocked)
            {
                if (equipped)
                {
                    left.BlockHeldTrigger();
                    right.BlockHeldTrigger();
                }
                return;
            }
            if (!equipped)
            {
                if (xrControls.RigSuspended) return;
                if (!left.PicksUp(groundPistol.transform) && !right.PicksUp(groundPistol.transform))
                    return;
                if (xrControls.SwitchActionMap(xrControls.ShootingActions)) SetEquipped(true);
                return;
            }
            if (!xrControls.IsShooting || exit.triggered)
            {
                Leave();
                return;
            }
            left.FireShots(bulletPrefab, transform);
            right.FireShots(bulletPrefab, transform);
        }

        private void SetEquipped(bool value)
        {
            equipped = value;
            groundPistol.SetActive(!value);
            shootingHUD.SetActive(value);
            left.SetEquipped(value);
            right.SetEquipped(value);
        }

        private void Leave()
        {
            SetEquipped(false);
            if (xrControls.IsShooting) xrControls.Restore();
        }

        private void OnDisable()
        {
            if (equipped) Leave();
        }

        private void OnDestroy()
        {
            left.Unbind();
            right.Unbind();
        }
    }
}
