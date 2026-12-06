using UnityEngine;

namespace _Sharyq{
    public class DropOff : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent<IHarvestable>(out var harvestable))
                harvestable.Harvest();
        }
    }
}
