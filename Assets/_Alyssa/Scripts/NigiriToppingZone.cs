using UnityEngine;

namespace Alyssa
{
    public class NigiriToppingZone : MonoBehaviour
    {
        public RiceBall ball;

        void Awake()
        {
            if (ball == null) ball = GetComponentInParent<RiceBall>();
        }

        void OnTriggerStay(Collider other)
        {
            if (ball == null) return;

            RollIngredient item = other.GetComponentInParent<RollIngredient>();
            if (item == null || item.Placed || item.ingredient == null || item.IsHeld()) return;

            ball.TryTop(item);
        }
    }
}