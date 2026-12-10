using System;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace _Sharyq
{
    public class FishSpawner : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField]
        private GameObject[] fihhPrefabs;
        [SerializeField] 
        private float spawnRange = 10f;
        [SerializeField]
        private float timeBetweenSpawns = 10f;
        [SerializeField]
        private float timeVariance = 3f;
        [SerializeField]
        private int maxFihh = 5;
        [SerializeField]
        private Hook hookObj;
        [SerializeField]
        private float spawnThreshold = 2f;
        [SerializeField, Range(0.1f, 1f)] 
        private float rarityFalloff = 0.6f;

        [Header("Debug")] 
        [SerializeField] 
        private bool spawnEnabled = true;
        
        private readonly List<FishNavigation> spawned = new List<FishNavigation>();
        private float _currentTime = 0f;
        private float _currentTimeMax = 0f;
        private bool paused = false;

        // The fishing game rides the ship. Its NavMeshSurface would re-add the fish NavMesh under the moving ship every
        // frame, sliding it out from under the fish. Instead the fish NavMesh stays where the pond was when this was
        // enabled ("pond" space): the fish swim there and are drawn where the fishing game is now.
        private Transform pond;
        private Matrix4x4 pondStart;
        private Quaternion pondStartRotation;
        private NavMeshDataInstance pondMesh;

        public Vector3 ToWorld(Vector3 pondPosition) => pond.localToWorldMatrix.MultiplyPoint3x4(pondStart.inverse.MultiplyPoint3x4(pondPosition));
        public Vector3 ToPond(Vector3 worldPosition) => pondStart.MultiplyPoint3x4(pond.worldToLocalMatrix.MultiplyPoint3x4(worldPosition));
        public Quaternion RotationToWorld => pond.rotation * Quaternion.Inverse(pondStartRotation);

        private void OnEnable()
        {
            NavMeshSurface surface = GetComponent<NavMeshSurface>();
            pond = surface != null ? surface.transform : transform;
            pondStart = pond.localToWorldMatrix;
            pondStartRotation = pond.rotation;
            if (surface != null && surface.navMeshData != null)
            {
                surface.enabled = false;
                pondMesh = NavMesh.AddNavMeshData(surface.navMeshData, pond.position, pond.rotation);
                pondMesh.owner = this;
            }
        }

        private void OnDisable()
        {
            if (pondMesh.valid) pondMesh.Remove();
        }

        private void Start()
        {
            DayNightManager dayNightManager = FindAnyObjectByType<DayNightManager>();
            if (dayNightManager)
            {
                dayNightManager.OnDayStarted.AddListener(Unpause);
                dayNightManager.OnNightStarted.AddListener(Pause);
            }
            else { Debug.Log("No DayNightManager"); } 
            CreateMaxTime();
        }
        
        private void Update()
        {
            if (paused)
            {
                _currentTime = 0f;
                return;
            }
            if (CanSpawnFihh())
                _currentTime += Time.deltaTime;

            if (_currentTime >= _currentTimeMax)
                SpawnFihh();
        }
        private void Unpause()
        {
            paused = false;
        }
        private void Pause()
        {   
            paused = true;
        }

        private bool CanSpawnFihh()
        {
            // hooked or caught fish make room for new ones
            spawned.RemoveAll(f => f == null || f.IsHooked);
            if (spawned.Count >= maxFihh) return false;
            if (!spawnEnabled) return false;

            return true;
        }

        private void CreateMaxTime()
        {
            float rangeToAdd = Random.Range(0f, timeBetweenSpawns);
            _currentTimeMax += rangeToAdd;
        }

        private void SpawnFihh()
        {
            // Spawn Fish
            int randomIndex = PickFihhIndex();
            Vector3 randomPosition = Vector3.zero;

            while (Vector3.Distance(randomPosition, Vector3.zero) <= spawnThreshold)
            {
                randomPosition = new Vector3(
                Random.Range(-spawnRange, spawnRange),
                0,
                Random.Range(-spawnRange, spawnRange)
            );
            }
            
            // onto the fish NavMesh (in pond space), or try again later
            Vector3 spawnAt = ToPond(transform.position + randomPosition);
            NavMeshAgent prefabAgent = fihhPrefabs[randomIndex].GetComponent<NavMeshAgent>();
            if (prefabAgent != null)
            {
                var filter = new NavMeshQueryFilter { agentTypeID = prefabAgent.agentTypeID, areaMask = NavMesh.AllAreas };
                if (!NavMesh.SamplePosition(spawnAt, out NavMeshHit onPond, spawnRange, filter))
                {
                    _currentTime = 0f;
                    return;
                }
                spawnAt = onPond.position;
            }
            var fihh = Instantiate(fihhPrefabs[randomIndex], spawnAt, Quaternion.identity).GetComponent<FishNavigation>();
            //Debug.Log("FIHH SPAWNED");
            fihh.HookObj = hookObj;
            fihh.Spawner = this;
            spawned.Add(fihh);
            _currentTime = 0f;
            CreateMaxTime();
        }

        private int PickFihhIndex()
        {
            float total = 0f;
            for (int i = 0; i < fihhPrefabs.Length; i++)
                total += Mathf.Pow(rarityFalloff, i);

            float roll = Random.Range(0f, total);
            float cumulative = 0f;
            for (int i = 0; i < fihhPrefabs.Length; i++)
            {
                cumulative += Mathf.Pow(rarityFalloff, i);
                if (roll < cumulative) return i;
            }

            return fihhPrefabs.Length - 1;
        }
    }
}