using System.Collections.Generic;
using UnityEngine;

namespace _Sharyq
{
    public class CrabPot : PassiveCatcher
    {
        [Header("Water")]
        [SerializeField] private float waterLevel = -6f;
        [SerializeField] private float settleSpeed = 1.5f;
        [SerializeField] private float horizontalDamping = 6f;

        [Header("Effects")]
        [SerializeField] private ParticleSystem splashPrefab;

        [Header("Audio")]
        [SerializeField] private AudioClip splashClip;
        [SerializeField, Range(0f, 1f)] private float splashVolume = 0.6f;
        [SerializeField] private float splashPitchVariance = 0.08f;

        private readonly List<Collider> nonSpawnableAreas = new List<Collider>();
        private bool hasSplashed;

        protected override void Awake()
        {
            base.Awake();

            var objs = GameObject.FindGameObjectsWithTag("CrabPotNonSpawnable");
            foreach (var item in objs)
            {
                nonSpawnableAreas.AddRange(item.GetComponents<BoxCollider>());
            }

            if (nonSpawnableAreas.Count == 0)
                Debug.LogWarning($"{name}: no objects tagged 'CrabPotNonSpawnable' with a BoxCollider found.", this);
        }
        protected override void LateUpdate()
        {
            base.LateUpdate();
            if (!hasBeenPlaced || isHeld || grab.isSelected) return;

            MoveTowardsWaterLevel();
        }

        protected override string GetRandomFish()
        {
            // Case is Determined by Level of the item, Upgrading Not Implemented yet
            switch (level)
            {
                case 1:
                    return RollWeighted(("Crab", .80f), ("Shrimp", .20f));
                case 2:
                    return RollWeighted(("Crab", .60f), ("Scallop", .40f));
                default:
                    return RollWeighted(("Crab", .40f), ("Shrimp", .50f), ("Scallop", .10f));
            }
        }

        protected override void SetHeld(bool held)
        {
            if (!held && IsInNonSpawnableArea())
                return;

            if (held)
                hasSplashed = false;

            base.SetHeld(held);
        }

        private bool IsInNonSpawnableArea()
        {
            foreach (var area in nonSpawnableAreas)
            {
                if (area != null && area.enabled && IsInside(area, transform.position))
                    return true;
            }
            return false;
        }

        public static bool IsInside(Collider collider, Vector3 point)
        {
            Vector3 closest = collider.ClosestPoint(point);
            return Vector3.Distance(point, closest) < Mathf.Epsilon;
        }

        private void MoveTowardsWaterLevel()
        {
            if (body != null && !body.isKinematic)
            {
                Vector3 v = body.linearVelocity;
                v.y = 0f;
                v = Vector3.MoveTowards(v, new Vector3(0f, 0f, 0f), horizontalDamping * Time.deltaTime);
                body.linearVelocity = v;
                body.angularVelocity = Vector3.zero;
            }

            Vector3 pos = transform.position;
            if (Mathf.Approximately(pos.y, waterLevel)) return;

            pos.y = Mathf.MoveTowards(pos.y, waterLevel, settleSpeed * Time.deltaTime);
            transform.position = pos;

            if (!hasSplashed && Mathf.Approximately(pos.y, waterLevel))
            {
                hasSplashed = true;
                SpawnSplash();
                PlaySplashSound();
            }
        }

        private void PlaySplashSound()
        {
            if (splashClip == null) return;

            GameObject sfx = new GameObject("SplashSfx");
            sfx.transform.position = new Vector3(transform.position.x, waterLevel, transform.position.z);

            AudioSource src = sfx.AddComponent<AudioSource>();
            src.clip = splashClip;
            src.volume = splashVolume;
            src.pitch = 1f + Random.Range(-splashPitchVariance, splashPitchVariance);
            src.spatialBlend = 1f;
            src.Play();

            Destroy(sfx, splashClip.length / Mathf.Max(0.01f, src.pitch) + 0.1f);
        }

        private void SpawnSplash()
        {
            if (splashPrefab == null) return;

            Vector3 pos = new Vector3(transform.position.x, waterLevel, transform.position.z);
            ParticleSystem fx = Instantiate(splashPrefab, pos, Quaternion.identity);
            fx.Play();

            var main = fx.main;
            Destroy(fx.gameObject, main.duration + main.startLifetime.constantMax);
        }
    }
}