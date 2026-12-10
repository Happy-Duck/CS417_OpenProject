using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Alyssa
{
    public class RiceBall : MonoBehaviour
    {
        public GameObject looseVisual;        // lumpy blob
        public GameObject shapedVisual;       // nigiri-shaped rice
        public int squeezesNeeded = 3;
        public NigiriData[] recipes;
        public Transform toppingPoint;        // not required, kept for future use
        public float rejectCooldown = 1f;

        public UnityEvent onSqueeze;
        public UnityEvent onShaped;
        public UnityEvent onNotShaped;        // sashimi dropped on unshaped rice
        public UnityEvent onWrongTopping;
        public UnityEvent onTopped;

        public bool Shaped { get; private set; }

        int squeezes;
        bool done;
        float lastRejectTime = -10f;

        void Awake()
        {
            XRGrabInteractable grab = GetComponent<XRGrabInteractable>();
            if (grab != null) grab.activated.AddListener(args => Squeeze());

            SetVisual(false);
        }
        public BoxCollider zone;   // the ToppingZone's box collider

        void Update()
        {
            if (done || zone == null) return;

            Vector3 center = zone.transform.TransformPoint(zone.center);
            Vector3 half = Vector3.Scale(zone.size, zone.transform.lossyScale) * 0.5f;

            foreach (Collider col in Physics.OverlapBox(center, half, zone.transform.rotation))
            {
                RollIngredient item = col.GetComponentInParent<RollIngredient>();
                if (item == null || item.Placed || item.ingredient == null || item.IsHeld()) continue;

                TryTop(item);
                if (done) return;
            }
        }

        void SetVisual(bool shaped)
        {
            if (looseVisual != null) looseVisual.SetActive(!shaped);
            if (shapedVisual != null) shapedVisual.SetActive(shaped);
        }

        // Trigger pressed while holding it
        void Squeeze()
        {
            if (Shaped) return;

            squeezes++;
            onSqueeze.Invoke();

            if (squeezes >= squeezesNeeded)
            {
                Shaped = true;
                SetVisual(true);
                onShaped.Invoke();
            }
        }

        public void TryTop(RollIngredient item)
        {
            if (done) return;

            if (!Shaped)
            {
                Reject(onNotShaped);
                return;
            }

            NigiriData match = null;
            foreach (NigiriData r in recipes)
            {
                if (r != null && r.ingredient == item.ingredient)
                {
                    match = r;
                    break;
                }
            }

            if (match == null || match.nigiriPrefab == null)
            {
                Reject(onWrongTopping);
                return;
            }

            done = true;

            // Upright, keeping whichever way it was facing
            Quaternion rot = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            Instantiate(match.nigiriPrefab, transform.position, rot, SceneRoot.Root);

            onTopped.Invoke();
            Destroy(item.gameObject);
            Destroy(gameObject);
        }

        void Reject(UnityEvent e)
        {
            if (Time.time - lastRejectTime < rejectCooldown) return;
            lastRejectTime = Time.time;
            e.Invoke();
        }
    }
}