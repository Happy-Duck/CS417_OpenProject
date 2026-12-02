using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace _Sharyq
{
    public class BaitInteractor : XRSocketInteractor
    {
        public override bool CanHover(IXRHoverInteractable interactable)
        {
            return base.CanHover(interactable) && (IsBait(interactable.transform) || IsFish(interactable.transform));
        }

        public override bool CanSelect(IXRSelectInteractable interactable)
        {
            return base.CanSelect(interactable) && (IsBait(interactable.transform) || IsFish(interactable.transform));
        }

        private static bool IsBait(Transform t)
        {
            return t.GetComponent<Bait>() != null;
        }

        private static bool IsFish(Transform t)
        {
            return t.GetComponent<FishResource>() != null;
        }
    }
}