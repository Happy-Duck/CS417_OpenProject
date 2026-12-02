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
        [SerializeField] 
        private XRGrabInteractable baitPrefab;
        private string baitResource;
        
        private ResourceManager rm = ResourceManager.Instance;
        
        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            StartCoroutine(SpawnAndTransfer(args.interactorObject));
        }

        IEnumerator SpawnAndTransfer(IXRSelectInteractor interactor)
        {
            var spent = rm.TrySpend(baitResource, 1);
            if (spent)
            {
                var clone = Instantiate(baitPrefab, transform.position, transform.rotation);
            
                yield return null;
            
                interactionManager.SelectExit(interactor, this);
                interactionManager.SelectEnter(interactor, clone);
            }
        }
    }
}
