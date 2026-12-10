using UnityEngine;

namespace _Sharyq
{
    public enum CatchRank { Failure, Good, Perfect }

    /// <summary>
    /// Resource Description on fish type, stored on prefab for use on bucket
    /// </summary>
    public class FishResource : MonoBehaviour
    {
        public FishType FishType;
        public Rarity RareType;

        [Header("Catch Ranking")]
        [SerializeField] private bool overrideThresholds;
        [SerializeField] private float perfectTime = 5f;
        [SerializeField] private float goodTime = 10f;
        
        private static readonly Vector2 Easy = new Vector2(6f, 12f); // Salmon
        private static readonly Vector2 Medium = new Vector2(4f, 8f); // Tuna
        private static readonly Vector2 Hard = new Vector2(2.5f, 5f); // Flounder

        private float _activePerfect;
        private float _activeGood;
        private float _hookedAt;
        private bool _catching;

        public float LastCatchTime { get; private set; }
        public CatchRank LastRank { get; private set; }

        public bool IsCatching => _catching;
        public float ActivePerfectTime => _activePerfect;
        public float ActiveFailTime => _activeGood;
        public float Elapsed => _catching ? Time.time - _hookedAt : LastCatchTime;
        
        public bool IsRanked
        {
            get
            {
                switch (FishType)
                {
                    case FishType.Salmon:
                    case FishType.Tuna:
                    case FishType.Flounder:
                    case FishType.Secret:
                        return true;
                    default:
                        return false;
                }
            }
        }
        
        private Vector2 GetThresholds()
        {
            if (overrideThresholds) return new Vector2(perfectTime, goodTime);

            switch (FishType)
            {
                case FishType.Salmon:   
                    return Easy;
                case FishType.Tuna:     
                    return Medium;
                case FishType.Flounder: 
                    return Hard;
                case FishType.Secret:
                    return Vector2.Lerp(Hard, Easy, Random.value);
                default:
                    return Medium;
            }
        }

        /// <summary>
        /// Call when the fish bites. The scales come from the rod and stretch the
        /// perfect window and the time allowed before the catch fails.
        /// </summary>
        public void BeginCatch(float perfectScale = 1f, float failScale = 1f)
        {
            if (!IsRanked) return;

            Vector2 t = GetThresholds();
            _activePerfect = t.x * perfectScale;
            _activeGood = Mathf.Max(_activePerfect, t.y * failScale);
            _hookedAt = Time.time;
            _catching = true;
        }
        
        public CatchRank EndCatch()
        {
            if (!_catching) return CatchRank.Good;
            _catching = false;

            LastCatchTime = Time.time - _hookedAt;
            LastRank = LastCatchTime <= _activePerfect ? CatchRank.Perfect
                     : LastCatchTime <= _activeGood    ? CatchRank.Good
                     : CatchRank.Failure;
            return LastRank;
        }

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