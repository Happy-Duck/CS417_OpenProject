using UnityEngine;

namespace Dylan
{
    public class BoilerFireSpawner : MonoBehaviour
    {
        [SerializeField] private Fire firePrefab;

        public void SpawnFire() => Instantiate(firePrefab, transform.position, transform.rotation, transform);
    }
}
