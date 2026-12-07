using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace _Sharyq
{
    public class Reel : XRSimpleInteractable
    {
        [SerializeField] RopeBuilder rope;
        [SerializeField] Vector3 localAxis = Vector3.right;
        [SerializeField] float metersPerDegree = 0.004f;
        [SerializeField] bool reelPositiveDirection = true;

        [Header("Audio")]
        [SerializeField] AudioSource audioSource;
        [SerializeField] AudioClip clickClip;
        [SerializeField] float degreesPerClick = 20f;

        public UnityEvent onReeledIn;

        private IXRSelectInteractor holder;
        private Vector3 prevDir;
        private float clickAccum;

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            holder = args.interactorObject;
            prevDir = HandDir();
            clickAccum = 0f;
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            holder = null;
        }

        void Update()
        {
            if (holder == null) return;

            Vector3 axisW = transform.TransformDirection(localAxis);
            Vector3 cur = HandDir();
            if (cur.sqrMagnitude < 0.0001f || prevDir.sqrMagnitude < 0.0001f) { prevDir = cur; return; }

            float angle = Vector3.SignedAngle(prevDir, cur, axisW);
            transform.Rotate(axisW, angle, Space.World);
            prevDir = cur;

            if (rope == null || rope.IsHeld) return;

            float delta = reelPositiveDirection ? angle : -angle;
            if (delta <= 0f) return;

            rope.ReelTo(rope.CurrentLength - delta * metersPerDegree);

            clickAccum += delta;
            if (clickClip != null && audioSource != null && clickAccum >= degreesPerClick)
            {
                clickAccum %= degreesPerClick;
                audioSource.pitch = Random.Range(0.95f, 1.05f);
                audioSource.PlayOneShot(clickClip, 0.7f);
            }

            if (rope.IsHeld) onReeledIn?.Invoke();
        }

        Vector3 HandDir()
        {
            Vector3 axisW = transform.TransformDirection(localAxis);
            Vector3 toHand = holder.GetAttachTransform(this).position - transform.position;
            return Vector3.ProjectOnPlane(toHand, axisW).normalized;
        }
    }
}