using System;
using Alyssa;
using UnityEngine;

namespace Dylan
{
    public class DishTestButton : MonoBehaviour
    {
        [SerializeField] private Plate platePrefab;
        [SerializeField] private PlateItem sashimiPrefab;

        public void SimulateDishComplete()
        {
            var plate = Instantiate(platePrefab, transform.position, transform.rotation,
                transform.parent);
            var dish = sashimiPrefab.dish;
            var layout = Array.Find(plate.layouts, entry => entry.category == dish.category);
            for (int i = 0; i < dish.piecesPerDish; i++)
            {
                var slot = layout.slots[i];
                Instantiate(sashimiPrefab, slot.position, slot.rotation, transform.parent);
            }
        }
    }
}
