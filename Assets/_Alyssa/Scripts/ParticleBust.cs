using UnityEngine;

namespace Alyssa
{
    public class ParticleBurst : MonoBehaviour
    {
        public Transform at;                       // empty = this object
        public Color color = new Color(1f, 0.85f, 0.3f, 1f);
        public int count = 30;
        public float speed = 1.5f;
        public float size = 0.04f;
        public float lifetime = 0.8f;
        public float spread = 0.08f;
        public bool detached;   // tick for effects on objects that get destroyed right after (like the nori)

        ParticleSystem ps;

        void Awake()
        {
            GameObject g = new GameObject("Burst");
            g.transform.SetParent(transform, false);
            ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = lifetime;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.5f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size);
            main.startColor = color;
            main.gravityModifier = 0.3f;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = spread;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            Gradient grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fade.color = grad;

            var shrink = ps.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            ps.GetComponent<ParticleSystemRenderer>().material = new Material(sh);
        }

        public void Play()
        {
            if (ps == null) return;

            ps.transform.position = at != null ? at.position : transform.position;

            if (detached)
            {
                // Leaves the parent so it survives, then cleans itself up
                ps.transform.SetParent(null, true);
                Destroy(ps.gameObject, lifetime + 1f);
            }

            ps.Play();
            ps.Emit(count);
        }
    }
}