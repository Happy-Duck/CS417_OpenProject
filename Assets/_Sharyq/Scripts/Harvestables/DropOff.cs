using UnityEngine;

namespace _Sharyq{
    public class DropOff : MonoBehaviour
    {
        [SerializableField]
        private AudioClip soundEffect;
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<IHarvestable>(out var harvestable))
            {
                harvestable.Harvest();
                if (soundEffect)
                    AudioSource.PlayClipAtPoint(soundEffect, transform.position);
            }
        }
    }
}
