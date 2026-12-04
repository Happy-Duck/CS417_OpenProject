using System.Linq;
using Alyssa;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Dylan
{
    public class StealableDish : MonoBehaviour
    {
        [SerializeField] private Plate plate;
        [SerializeField] private XRGrabInteractable grab;
        [SerializeField] private Rigidbody body;

        private Transform previousParent;
        private Collider[] suspendedColliders;
        private bool wasKinematic;

        public Collider Zone => plate.zone;
        internal bool IsCarried => suspendedColliders != null;

        internal void Carry(Transform bird)
        {
            bool throwOnDetach = grab.throwOnDetach;
            grab.throwOnDetach = false;
            grab.enabled = false;
            grab.ProcessInteractable(XRInteractionUpdateOrder.UpdatePhase.Late);
            grab.throwOnDetach = throwOnDetach;

            previousParent = transform.parent;
            wasKinematic = body.isKinematic;
            body.isKinematic = true;
            suspendedColliders = GetComponentsInChildren<Collider>()
                .Where(collider => collider.enabled).ToArray();
            foreach (var collider in suspendedColliders) collider.enabled = false;

            transform.SetParent(bird, true);
            PositionUnderBird();
        }

        private void LateUpdate()
        {
            if (IsCarried) PositionUnderBird();
        }

        private void PositionUnderBird()
        {
            var bird = transform.parent;
            transform.SetPositionAndRotation(bird.position + Vector3.down * 0.2f,
                Quaternion.Euler(0f, bird.eulerAngles.y, 0f));
        }

        internal void Drop()
        {
            transform.SetParent(previousParent, true);
            foreach (var collider in suspendedColliders) collider.enabled = true;
            suspendedColliders = null;
            body.isKinematic = wasKinematic;
            grab.enabled = true;
        }
    }
}
