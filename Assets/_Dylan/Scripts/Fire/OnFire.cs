using UnityEngine;
using UnityEngine.Events;
using UnityEngine.LowLevelPhysics;
using UnityEngine.Serialization;

namespace Dylan
{
    public class OnFire : MonoBehaviour
    {
        private const string FireTag = "Fire";

        [SerializeField] private BoxCollider zone;
        [SerializeField] private UnityEvent onBurnStarted = new();
        [SerializeField] private UnityEvent onBurnStay = new();
        [SerializeField] private UnityEvent onBurnEnded = new();

        private bool isBurning;

        private void Reset() => zone = GetComponent<BoxCollider>();

        private void OnTriggerEnter(Collider other)
        {
            if (isBurning || !other.CompareTag(FireTag)) return;

            isBurning = true;
            onBurnStarted.Invoke();
        }

        private void OnTriggerStay(Collider other)
        {
            if (isBurning && other.CompareTag(FireTag)) onBurnStay.Invoke();
        }

        private void FixedUpdate()
        {
            if (!isBurning) return;

            var halfExtents = zone.GetGeometry<BoxGeometry>().HalfExtents;
            Collider[] hits = Physics.OverlapBox(zone.bounds.center, halfExtents, zone.transform.rotation);
            foreach (Collider hit in hits)
                if (hit.CompareTag(FireTag)) return;

            EndBurn();
        }

        private void OnDisable()
        {
            if (isBurning) EndBurn();
        }

        private void EndBurn()
        {
            isBurning = false;
            onBurnEnded.Invoke();
        }
    }
}
