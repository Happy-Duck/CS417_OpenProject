using System.Collections.Generic;
using Shared;
using UnityEngine;

namespace Dylan
{
    public class Fire : MonoBehaviour
    {
        [SerializeField] private BurningEvents burningEvents;
        [SerializeField] private Stat fireIntensity;
        [SerializeField, Range(0f, 100f)] private float intenseThreshold = 75f;
        [SerializeField, Min(0f)] private float growthPerSecond = 1f;
        [SerializeField, Min(0f)] private float coolingPerSecond = 50f;
        [SerializeField] private ParticleSystem normalVisual;
        [SerializeField] private ParticleSystem intenseVisual;
        [SerializeField] private CapsuleCollider hitbox;

        private static readonly HashSet<Fire> burning = new();
        private static readonly Vector3[] directions =
            { Vector3.left, Vector3.right, Vector3.back, Vector3.forward };
        private readonly List<Vector3> available = new(4);
        private float growthMultiplier = 1f;
        private bool touchingPowder;

        public Stat Intensity { get; private set; }
        internal bool IsIntense => intenseVisual.gameObject.activeInHierarchy;
        internal static IReadOnlyCollection<Fire> Burning => burning;
        internal static int RegistryVersion { get; private set; }

        private void Awake() => Intensity = Instantiate(fireIntensity);

        private void OnEnable()
        {
            Intensity.OnStatChanged += ApplyIntensity;
            ApplyIntensity(Intensity.Value);

            burning.Add(this);
            RegistryVersion++;
            burningEvents.AddFire();

            if (burningEvents.Count >= 10)
                SailingAchievements.Complete(SailingAchievements.FireFireFire);
        }

        private void OnDisable()
        {
            touchingPowder = false;
            Intensity.OnStatChanged -= ApplyIntensity;
            if (!burning.Remove(this)) return;
            RegistryVersion++;
            burningEvents.RemoveFire();
        }

        private void OnDestroy() => Destroy(Intensity);

        internal void ReceivePowder() => touchingPowder = true;

        private void Update()
        {
            float rate = touchingPowder ? -coolingPerSecond : growthPerSecond * growthMultiplier;
            touchingPowder = false;
            if (Time.timeScale == 0) return;

            Intensity.Add(rate * Time.deltaTime);
            if (Intensity.Value == Intensity.maxValue) Spread();
        }

        private void ApplyIntensity(float value)
        {
            if (value == 0)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                SailingAchievements.Complete(SailingAchievements.FirstResponder);
                return;
            }
            bool intense = value > intenseThreshold;
            if (value == intenseThreshold || intense == IsIntense) return;

            normalVisual.transform.parent.gameObject.SetActive(!intense);
            intenseVisual.transform.parent.gameObject.SetActive(intense);
            hitbox.height = (intense ? intenseVisual : normalVisual).main.startSizeY.constantMax;
            hitbox.center = Vector3.up * hitbox.height * 0.5f;
        }

        private void Spread()
        {
            float diameter = 2f * hitbox.radius;
            available.Clear();
            foreach (var direction in directions)
            {
                Vector3 position = transform.TransformPoint(direction * diameter);
                if (!IsBurningAt(position)) available.Add(position);
            }
            if (available.Count == 0) return;

            var placement = new InstantiateParameters
                { parent = transform.parent, worldSpace = true };
            if (!placement.parent) placement.scene = gameObject.scene;
            Vector3 target = available[Random.Range(0, available.Count)];
            var fire = Instantiate(this, target, transform.rotation, placement);
            fire.name = name;
            fire.transform.localScale = transform.localScale;
            Intensity.SetValue(intenseThreshold);
            growthMultiplier *= 0.5f;
        }

        private bool IsBurningAt(Vector3 position)
        {
            foreach (var fire in burning)
            {
                if (fire == this || fire.gameObject.scene != gameObject.scene) continue;
                float radius = fire.hitbox.radius;
                if (fire.transform.InverseTransformPoint(position).sqrMagnitude < radius * radius)
                    return true;
            }
            return false;
        }
    }
}
