using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// payment a customer leaves on the mat; point at it and press grip to collect
public class Coins : XRSimpleInteractable
{
    public int value;
    public Dubloons dubloons;
    public int tips;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        dubloons.Add(value, tips);
        Destroy(gameObject);
    }
}
