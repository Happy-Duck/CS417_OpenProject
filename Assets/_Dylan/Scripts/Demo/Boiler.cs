using Shared;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Dylan
{
    public class Boiler : MonoBehaviour, IPointerClickHandler
    {
        [SerializeField] private Stat durability;
        [SerializeField] private Renderer[] outlines;

        private bool burning;
        private bool damaged;
        private bool repairing;

        private void Awake()
        {
            durability.ResetValue();
            SetDamaged(false);
        }

        private void Update()
        {
            float rate = (repairing ? 25f : 0f) - (burning ? 2f : 0f);
            if (rate == 0f) return;

            durability.Add(rate * Time.deltaTime);

            if (!damaged && durability.Value == durability.minValue)
                SetDamaged(true);
            else if (repairing && durability.Value == durability.maxValue)
            {
                repairing = false;
                SetDamaged(false);
            }
        }

        public void SetBurning(bool value) => burning = value;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (damaged && eventData.button == PointerEventData.InputButton.Left)
                repairing = true;
        }

        private void SetDamaged(bool value)
        {
            damaged = value;
            foreach (var outline in outlines)
                outline.enabled = value;
        }
    }
}
