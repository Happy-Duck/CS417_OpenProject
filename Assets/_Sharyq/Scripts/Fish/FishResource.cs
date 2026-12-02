using UnityEngine;

namespace _Sharyq
{
    public class FishResource : MonoBehaviour
    {
        public FishType FishType { get; private set; }
        public Rarity RareType { get; set; }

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