using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq
{
    [RequireComponent(typeof(XRGrabInteractable), typeof(Rigidbody))]
    public class RodReturn : MonoBehaviour
    {
        [SerializeField] Transform home;
        [SerializeField] float returnDelay = 0.5f;
        [SerializeField] float returnSpeed = 6f;

        public UnityEvent onReturned;

        private XRGrabInteractable grab;
        private Rigidbody rb;
        private Coroutine returning;

        private void Awake()
        {
            grab = GetComponent<XRGrabInteractable>();
            rb = GetComponent<Rigidbody>();
        }

        private void Start()
        {
            StartCoroutine(ReturnRoutine());
        }

        private void OnEnable()
        {
            grab.selectEntered.AddListener(_ => OnGrabbed());
            grab.selectExited.AddListener(_ => OnReleased());
        }

        private void OnDisable()
        {
            grab.selectEntered.RemoveAllListeners();
            grab.selectExited.RemoveAllListeners();
        }

        private void OnGrabbed()
        {
            if (returning != null) StopCoroutine(returning);
            returning = null;
            rb.isKinematic = false;
        }

        private void OnReleased()
        {
            if (home == null) return;
            returning = StartCoroutine(ReturnRoutine());
        }

        private IEnumerator ReturnRoutine()
        {
            yield return new WaitForSeconds(returnDelay);

            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;

            while ((transform.position - home.position).sqrMagnitude > 0.0001f)
            {
                float t = Time.deltaTime * returnSpeed;
                transform.position = Vector3.Lerp(transform.position, home.position, t);
                transform.rotation = Quaternion.Slerp(transform.rotation, home.rotation, t);
                yield return null;
            }

            transform.SetPositionAndRotation(home.position, home.rotation);
            returning = null;
            onReturned?.Invoke();
        }
    }
}