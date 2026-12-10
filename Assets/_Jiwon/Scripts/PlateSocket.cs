using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Alyssa;

public class PlateSocket : XRSocketInteractor
{
    public AudioClip snapSound;

    public override bool CanHover(IXRHoverInteractable interactable)
    {
        return base.CanHover(interactable) && CanTake(interactable);
    }

    public override bool CanSelect(IXRSelectInteractable interactable)
    {
        return base.CanSelect(interactable) && CanTake(interactable);
    }
    private bool CanTake(IXRInteractable interactable)
    {
        return interactable.transform.GetComponent<Plate>() && !attachTransform.GetComponentInChildren<Coins>();
    }

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        if (snapSound) AudioSource.PlayClipAtPoint(snapSound, transform.position);
    }
}
