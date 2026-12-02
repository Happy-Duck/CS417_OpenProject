using UnityEngine;

namespace Alyssa
{
    public enum DishCategory { Sashimi, Nigiri, Roll }

    [CreateAssetMenu(fileName = "Dish", menuName = "Scriptable Objects/Dish")]
    public class DishData : ScriptableObject
    {
        public string displayName;
        public DishCategory category;
        public int piecesPerDish = 3;
        public float price;
    }
}