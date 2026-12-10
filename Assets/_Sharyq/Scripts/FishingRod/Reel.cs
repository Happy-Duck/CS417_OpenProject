using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Serialization;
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
        [SerializeField, FormerlySerializedAs("clickClip")] AudioClip reelClip;
        [SerializeField, Range(0f, 1f)] float reelVolume = 0.7f;
        [SerializeField] float stopDelay = 0.15f;

        public UnityEvent onReeledIn;

        private IXRSelectInteractor holder;
        private Vector3 prevDir;
        private float lastReelTime;

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            holder = args.interactorObject;
            prevDir = HandDir();
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            holder = null;
            StopReelSound();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            StopReelSound();
        }

        void Update()
        {
            bool reeling = holder != null && ProcessReel();
            UpdateReelSound(reeling);
        }

        private bool ProcessReel()
        {
            Vector3 axisW = transform.TransformDirection(localAxis);
            Vector3 cur = HandDir();
            if (cur.sqrMagnitude < 0.0001f || prevDir.sqrMagnitude < 0.0001f) { prevDir = cur; return false; }

            float angle = Vector3.SignedAngle(prevDir, cur, axisW);
            transform.Rotate(axisW, angle, Space.World);
            prevDir = cur;

            if (rope == null || rope.IsHeld) return false;

            float delta = reelPositiveDirection ? angle : -angle;
            if (delta <= 0f) return false;

            rope.ReelTo(rope.CurrentLength - delta * metersPerDegree);

            if (rope.IsHeld)
            {
                onReeledIn?.Invoke();
                return false;
            }

            return true;
        }

        private void UpdateReelSound(bool reeling)
        {
            if (audioSource == null || reelClip == null) return;

            if (reeling)
            {
                lastReelTime = Time.time;
                if (!audioSource.isPlaying)
                {
                    audioSource.clip = reelClip;
                    audioSource.loop = true;
                    audioSource.pitch = 1f;
                    audioSource.volume = reelVolume;
                    audioSource.Play();
                }
            }
            else if (audioSource.isPlaying && Time.time - lastReelTime > stopDelay)
            {
                audioSource.Stop();
            }
        }

        private void StopReelSound()
        {
            if (audioSource != null && audioSource.isPlaying)
                audioSource.Stop();
        }

        Vector3 HandDir()
        {
            Vector3 axisW = transform.TransformDirection(localAxis);
            Vector3 toHand = holder.GetAttachTransform(this).position - transform.position;
            return Vector3.ProjectOnPlane(toHand, axisW).normalized;
        }
    }
}