using System.Collections.Generic;
using UnityEngine;

namespace Dylan
{
    [DefaultExecutionOrder(100)]
    public class PowderTrigger : MonoBehaviour
    {
        [SerializeField] private ParticleSystem powder;

        private readonly List<ParticleSystem.Particle> particles = new();
        private readonly HashSet<Component> hits = new();
        private int registryVersion = -1;

        private void Update()
        {
            if (registryVersion == Fire.RegistryVersion) return;
            registryVersion = Fire.RegistryVersion;

            var trigger = powder.trigger;
            for (int i = trigger.colliderCount - 1; i >= 0; i--) trigger.RemoveCollider(i);
            foreach (var fire in Fire.Burning)
                if (fire.gameObject.scene == gameObject.scene)
                    trigger.AddCollider(fire.GetComponent<Collider>());
        }

        private void OnParticleTrigger()
        {
            if (registryVersion != Fire.RegistryVersion) return;
            int count = powder.GetTriggerParticles(
                ParticleSystemTriggerEventType.Inside, particles, out var contacts);
            hits.Clear();
            for (int i = 0; i < count; i++)
                for (int j = 0; j < contacts.GetColliderCount(i); j++)
                    hits.Add(contacts.GetCollider(i, j));

            foreach (var hit in hits)
                if (hit) hit.GetComponent<Fire>().ReceivePowder();
        }
    }
}
