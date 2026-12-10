using System.Collections;
using Shared;
using UnityEngine;

namespace Dylan
{
    public class SeagullSpawner : MonoBehaviour
    {
        [SerializeField] private CookingEvents cookingEvents;
        [SerializeField] private SailingEvents sailingEvents;
        [SerializeField] private SeagullAI seagullPrefab;
        [SerializeField] private SeagullFlightPath flightPath;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField, Range(0f, 1f)] private float spawnChance = 0.5f;
        [SerializeField, Min(0f)] private float spawnDelay = 3f;

        private void OnEnable() => cookingEvents.OnPlateCompleted.AddListener(TrySpawn);

        private void OnDisable()
        {
            cookingEvents.OnPlateCompleted.RemoveListener(TrySpawn);
            StopAllCoroutines();
        }

        private void TrySpawn(Transform plate)
        {
            if (Random.value < spawnChance)
                StartCoroutine(SpawnAfterDelay(plate));
        }

        private IEnumerator SpawnAfterDelay(Transform plate)
        {
            if (spawnDelay > 0f) yield return new WaitForSeconds(spawnDelay);
            if (!plate) yield break;

            Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
            var gull = Instantiate(seagullPrefab, point.position, point.rotation, transform.parent);
            gull.GetComponent<AudioSource>().Play();
            gull.ChaseDish(plate, flightPath);
            sailingEvents.OnChaseStarted.Invoke(this);
        }
    }
}
