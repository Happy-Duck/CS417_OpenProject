using UnityEngine;

namespace _Sharyq
{
    /// <summary>
    /// Resource Description on fish type, stored on prefab for use on bucket
    /// </summary>
    public class FishResource : MonoBehaviour
    {
        public FishType FishType;
        public Rarity RareType;

        public string GetResource()
        {
            switch (FishType)
            {
                case FishType.Salmon:
                    return "Salmon";
                case FishType.Tuna:
                    return "Tuna";
                case FishType.Flounder:
                    return "Flounder";
                case FishType.Crab:
                    return "Crab";
                case FishType.Shrimp:
                    return "Shrimp";
                case FishType.Scallop:
                    return "Scallop";
                case FishType.Seaweed:
                    return "Seaweed";
                case FishType.Secret:
                    return "Secret";
                default:
                    return "Unknown";
            }
        }
        
        public int GetAmount()
        {
            switch (RareType)
            {
                case Rarity.Uncommon:
                    return 2;
                case Rarity.Rare:
                    return 3;
                case Rarity.Perfect:
                    return 5;
                default:
                    return 1;
            }
        }
    }
}