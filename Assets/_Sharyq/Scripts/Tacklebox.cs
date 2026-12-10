using System.Collections;
using Shared;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace _Sharyq
{
    public class Tacklebox : XRSimpleInteractable
    {
        [SerializeField] private XRGrabInteractable baitPrefab;
        [SerializeField] private Resource baitResource;
        protected override void OnHoverEntered(HoverEnterEventArgs args)
        {
            base.OnHoverEntered(args);
            Debug.Log("Tacklebox hovered", this);
        }

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            Debug.Log($"Tacklebox selected, tuna={baitResource?.Value}", this);
            StartCoroutine(SpawnAndTransfer(args.interactorObject));
        }

        private IEnumerator SpawnAndTransfer(IXRSelectInteractor interactor)
        {
            if (baitPrefab == null || baitResource == null || !baitResource.TrySpend(1)) yield break;

            Transform attach = interactor.GetAttachTransform(this);
            var clone = Instantiate(baitPrefab, attach.position, attach.rotation);

            yield return null;

            interactionManager.SelectExit(interactor, this);
            interactionManager.SelectEnter(interactor, clone);
        }


    }
}