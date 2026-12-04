using System.Collections;
using UnityEngine;

namespace Alyssa
{
    public class RejectFeedback : MonoBehaviour
    {
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 0.8f;
        public Vector2 pitchRange = new Vector2(0.8f, 0.9f);   // lower pitch reads as "wrong"

        [Tooltip("Optional red ParticleBurst, put it on a child so the event targets it clearly")]
        public ParticleBurst burst;

        [Tooltip("Optional visual child to shake. Leave empty to skip. Don't use a grabbed Rigidbody root.")]
        public Transform shakeTarget;
        public float shakeAmount = 0.02f;
        public float shakeTime = 0.25f;

        public void Play()
        {
            if (clip != null) PlayClip();
            if (burst != null) burst.Play();
            if (shakeTarget != null)
            {
                StopAllCoroutines();
                StartCoroutine(Shake());
            }
        }

        void PlayClip()
        {
            // Own temporary object, so it works even if this object is destroyed
            GameObject g = new GameObject("RejectSound");
            g.transform.position = transform.position;
            AudioSource a = g.AddComponent<AudioSource>();
            a.clip = clip;
            a.volume = volume;
            a.pitch = Random.Range(pitchRange.x, pitchRange.y);
            a.spatialBlend = 1f;
            a.Play();
            Destroy(g, clip.length / Mathf.Max(a.pitch, 0.1f) + 0.1f);
        }

        IEnumerator Shake()
        {
            Vector3 home = shakeTarget.localPosition;
            for (float t = 0f; t < shakeTime; t += Time.deltaTime)
            {
                float fade = 1f - t / shakeTime;
                shakeTarget.localPosition = home + new Vector3(Mathf.Sin(t * 70f) * shakeAmount * fade, 0f, 0f);
                yield return null;
            }
            shakeTarget.localPosition = home;
        }
    }
}