using UnityEngine;

namespace Dylan
{
    public class Bullet : MonoBehaviour
    {
        [SerializeField] private float speed = 20f;
        [SerializeField] private float lifetime = 3f;

        private void Awake()
        {
            GetComponent<Rigidbody>().linearVelocity = transform.forward * speed;
            Destroy(gameObject, lifetime);
        }

        private void OnCollisionEnter(Collision collision) => Destroy(gameObject);

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<SeagullAI>(out _)) Destroy(gameObject);
        }
    }
}
