using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// payment a customer leaves on the mat; point at it and press grip to collect
public class Coins : XRSimpleInteractable
{
    public int value;
    public string breakdown; // shown above the coins when collected
    public MoneyText textPrefab;
    public Dubloons dubloons;
    public AudioClip collectSound;
    public int tips;

    protected override void OnSelectEntered(SelectEnterEventArgs args)
    {
        base.OnSelectEntered(args);
        dubloons.Add(value, tips);
        MoneyText text = Instantiate(textPrefab, transform.position + transform.parent.up * 0.15f, Quaternion.identity);
        text.GetComponent<TMPro.TMP_Text>().text = breakdown;
        if (collectSound) AudioSource.PlayClipAtPoint(collectSound, transform.position);
        Destroy(gameObject);
    }
}
