using UnityEngine;

namespace _Sharyq
{
    public class PortalTeleport : MonoBehaviour
    {
        [SerializeField] private Transform teleportPoint;

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
                Teleport(other.transform);
        }

        private void Teleport(Transform player)
        {
            player.position = teleportPoint.position;
        }
    }
}
