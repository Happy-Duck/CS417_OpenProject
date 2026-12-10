using UnityEngine;
using UnityEngine.Events;

namespace Alyssa
{
    public class RiceTarget : MonoBehaviour
    {
        public GameObject spreadRicePrefab;
        public Transform spreadPoint;
        public Freshness decayOnRice;
        [Tooltip("Station mode: spawns a loose object each time, as long as the last one has been moved away")]
        public bool repeatable;
        public float clearDistance = 0.12f;
        public UnityEvent onSpread;
        public UnityEvent onRejected;

        bool hasRice;
        GameObject spawned;

        public bool HasRice { get { return hasRice; } }

        public bool TrySpread()
        {
            Transform point = spreadPoint != null ? spreadPoint : transform;

            if (repeatable)
            {
                if (spawned != null && Vector3.Distance(spawned.transform.position, point.position) < clearDistance)
                {
                    onRejected.Invoke();
                    return false;
                }

                spawned = Instantiate(spreadRicePrefab, point.position, point.rotation, SceneRoot.Root);
            }
            else
            {
                if (hasRice)
                {
                    onRejected.Invoke();
                    return false;
                }

                hasRice = true;
                Instantiate(spreadRicePrefab, point.position, point.rotation, transform);
            }

            if (decayOnRice != null) decayOnRice.isDecaying = true;
            onSpread.Invoke();
            return true;
        }
    }
}