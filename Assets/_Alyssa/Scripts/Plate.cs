using UnityEngine;
using UnityEngine.Events;
using Shared;

namespace Alyssa
{
    // A plate that accepts PlateItems dropped in its zone, snaps them into slots,
    // and counts as "complete" once enough pieces are on it.
    //
    // To read what is on a plate from another script:
    //   plate.PlacedItems  -> list of every PlateItem on the plate
    //   plate.IsComplete   -> true when the plate is full
    //   plate.Dish         -> the DishData of a completed plate (null if not complete)
    //   plate.DishName     -> display name of the completed dish ("" if not complete)
    public class Plate : MonoBehaviour
    {
        // One slot layout per dish category (sashimi, nigiri, roll)
        [System.Serializable]
        public class Layout
        {
            public DishCategory category;
            public Transform[] slots;
        }

        public BoxCollider zone;
        [Tooltip("One entry per dish category, each with its own slot positions")]
        public Layout[] layouts;
        [Tooltip("Fallback for any category without a layout above")]
        public Transform[] slots;
        public float rejectCooldown = 1f;
        public Resource dishesResource;

        public UnityEvent onItemPlated;
        public UnityEvent onWrongItem;
        public UnityEvent onComplete;
        [SerializeField] private CookingEvents cookingEvents;

        PlateItem[] placed;
        Transform[] activeSlots;
        DishData currentDish;
        bool complete;
        float lastRejectTime = -10f;

        public bool IsComplete { get { return complete; } }
        public DishData Dish { get { return complete ? currentDish : null; } }
        public string DishName { get { return Dish != null ? Dish.displayName : ""; } }

        void Awake()
        {
            int max = slots != null ? slots.Length : 0;
            if (layouts != null)
                foreach (Layout l in layouts)
                    if (l != null && l.slots != null) max = Mathf.Max(max, l.slots.Length);

            placed = new PlateItem[max];
        }

        Transform[] SlotsFor(DishCategory category)
        {
            if (layouts != null)
                foreach (Layout l in layouts)
                    if (l != null && l.category == category && l.slots != null && l.slots.Length > 0)
                        return l.slots;

            return slots;
        }

        void Update()
        {
            UpdateComplete();
            if (complete) return;

            Vector3 boxCenter = zone.transform.TransformPoint(zone.center);
            Vector3 halfExtents = Vector3.Scale(zone.size, zone.transform.lossyScale) * 0.5f;

            foreach (Collider col in Physics.OverlapBox(boxCenter, halfExtents, zone.transform.rotation))
            {
                PlateItem item = col.GetComponentInParent<PlateItem>();
                if (item == null || item.plated || item.dish == null || item.IsHeld()) continue;

                if (currentDish != null && item.dish != currentDish)
                {
                    Reject();
                    continue;
                }

                // First item on an empty plate picks the layout
                if (currentDish == null)
                {
                    Transform[] candidate = SlotsFor(item.dish.category);
                    if (candidate == null || candidate.Length == 0)
                    {
                        Reject();
                        continue;
                    }
                    activeSlots = candidate;
                }

                int slot = NearestFreeSlot(item.transform.position);
                if (slot < 0) return;

                currentDish = item.dish;
                placed[slot] = item;
                item.Lock(activeSlots[slot]);
                onItemPlated.Invoke();

                UpdateComplete();
                if (complete) return;
            }
        }

        void Reject()
        {
            if (Time.time - lastRejectTime < rejectCooldown) return;

            lastRejectTime = Time.time;
            onWrongItem.Invoke();
        }

        void UpdateComplete()
        {
            int filled = 0;
            foreach (PlateItem p in placed)
                if (p != null) filled++;

            if (filled == 0)
            {
                currentDish = null;
                activeSlots = null;
            }

            int required = (currentDish != null && activeSlots != null)
                ? Mathf.Min(currentDish.piecesPerDish, activeSlots.Length)
                : 0;
            bool nowComplete = required > 0 && filled >= required;

            bool justCompleted = nowComplete && !complete;
            if (justCompleted)
            {
                if (cookingEvents != null) cookingEvents.OnCompleted.Invoke();
                if (dishesResource != null) dishesResource.Add(1f);
                onComplete.Invoke();
            }
            complete = nowComplete;
            if (justCompleted && cookingEvents != null) cookingEvents.OnPlateCompleted.Invoke(transform);
        }

        int NearestFreeSlot(Vector3 position)
        {
            if (activeSlots == null) return -1;

            int best = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < activeSlots.Length; i++)
            {
                if (placed[i] != null) continue;
                float d = (activeSlots[i].position - position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = i;
                }
            }
            return best;
        }
    }
}