using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CallBell : MonoBehaviour
{
    public AudioSource dingSound;
    private InputAction ringAction =
        new InputAction("Ring Bell", InputActionType.Button, "<XRController>{RightHand}/{GripButton}");
    private XRSimpleInteractable interactable;
    public event Action Rung;
    private void Awake() => interactable = GetComponent<XRSimpleInteractable>();


    private void OnEnable()
    {
        ringAction.performed += OnRingPressed;
        ringAction.Enable();
    }

    private void OnDisable()
    {
        ringAction.performed -= OnRingPressed;
        ringAction.Disable();
    }

    private void OnRingPressed(InputAction.CallbackContext _)
    {
        if (interactable.isHovered) Ring();
    }

    public void Ring()
    {
        if (dingSound) dingSound.Play();
        Rung?.Invoke();
    }
}