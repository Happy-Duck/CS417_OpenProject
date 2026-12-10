using System;
using UnityEngine;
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
        
        private int currentFihh = 0;
        private float _currentTime = 0f;
        private float _currentTimeMax = 0f;
        private bool paused = false;

        private void Start()
        {
            DayNightManager dayNightManager = FindObjectOfType<DayNightManager>();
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
            //if (currentFihh >= maxFihh) return false;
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
            
            var fihh = Instantiate(fihhPrefabs[randomIndex], transform.position + randomPosition, Quaternion.identity).GetComponent<FishNavigation>();
            //Debug.Log("FIHH SPAWNED");
            fihh.HookObj = hookObj;
            _currentTime = 0f;
            currentFihh++;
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