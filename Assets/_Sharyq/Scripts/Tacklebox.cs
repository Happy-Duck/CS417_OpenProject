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

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            StartCoroutine(SpawnAndTransfer(args.interactorObject));
        }

        private IEnumerator SpawnAndTransfer(IXRSelectInteractor interactor)
        {
            if (baitResource == null || !baitResource.TrySpend(1)) yield break;

            var clone = Instantiate(baitPrefab, transform.position, transform.rotation);

            yield return null;

            interactionManager.SelectExit(interactor, this);
            interactionManager.SelectEnter(interactor, clone);
        }
    }
}