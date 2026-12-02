using UnityEngine;

namespace Alyssa
{
    [CreateAssetMenu(fileName = "Nigiri", menuName = "Scriptable Objects/Nigiri")]
    public class NigiriData : ScriptableObject
    {
        public string displayName;
        public IngredientData ingredient;     // the topping, e.g. Tuna
        public GameObject nigiriPrefab;       // finished piece, with PlateItem
    }
}