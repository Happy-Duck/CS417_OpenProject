using Shared;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// Grab it and it goes into the matching Shared.Resource.
	[RequireComponent(typeof(XRBaseInteractable))]
	public class ResourcePickup : MonoBehaviour {

		[SerializeField] Resource resource;
		[SerializeField] float amount = 1f;
		[Tooltip("Market stall / chest goods count as stolen.")]
		[SerializeField] bool stolen = false;
		[SerializeField] AudioClip collectSound;
		[SerializeField] GameObject collectEffect;
		[Tooltip("Plays when it lands in the sea and starts to float.")]
		[SerializeField] AudioClip splashSound;

		// how fast loot that fell in the sea drifts toward the island (m/s)
		private const float AshoreDrift = 0.3f;

		public UnityEvent onCollected = new UnityEvent();
		// the plot or stall that spawned this listens here
		public event System.Action<ResourcePickup> Collected;

		private XRBaseInteractable interactable;
		private Rigidbody body;
		private bool collected = false;

		public Resource Resource => resource;
		public float Amount => amount;
		public bool Stolen => stolen;
		// true from the moment it's taken (it's destroyed at the end of that frame)
		public bool IsCollected => collected;

		public void Configure(Resource res, float count, bool isStolen = false) {
			resource = res;
			amount = count;
			stolen = isStolen;
		}

		public void SetFeedback(AudioClip sound, GameObject effect) {
			collectSound = sound;
			collectEffect = effect;
		}

		// a crop picked from its plot sounds like a pull, not the loot pop (HarvestPlot.pickSound)
		public void SetCollectSound(AudioClip sound) {
			collectSound = sound;
		}

		public void SetStolen(bool value) {
			stolen = value;
		}

		void Awake() {
			interactable = GetComponent<XRBaseInteractable>();
			body = GetComponent<Rigidbody>();
		}

		// Loose loot that lands in the sea off an island (shot seaweed, a barrel on the beach, an animal by the shore)
		// floats up and drifts ashore; out in open water, with no island under it, it's lost instead of falling forever.
		void Update() {
			if (body == null || body.isKinematic) return;
			Vector3 p = transform.position;
			// on land or still in the air: the cheap way out for nearly everything
			if (p.y > WaterLevel.Y + 1f || p.y > WaterLevel.WaveHeightAt(p)) return;
			// only over seabed: under dry ground it fell through the island, and floating would lift it onto the grass
			if (IslandRoot.SeabedAt(p, out float seabed) && seabed < WaterLevel.Y) FloatAshore(p, seabed);
			else if (p.y < WaterLevel.Y - 2f) Destroy(gameObject);
		}

		private void FloatAshore(Vector3 p, float seabed) {
			if (GetComponent<Floater>() != null) return;
			// the Floater makes the body kinematic, so this runs once
			Floater floater = gameObject.AddComponent<Floater>();
			floater.SetFloor(seabed);
			IslandRoot nearest = null;
			float best = float.MaxValue;
			foreach (IslandRoot island in IslandRoot.All) {
				Vector3 c = island.Center;
				float d = (c.x - p.x) * (c.x - p.x) + (c.z - p.z) * (c.z - p.z);
				if (d < best) {
					best = d;
					nearest = island;
				}
			}
			if (nearest != null) {
				Vector3 toward = nearest.Center - p;
				toward.y = 0f;
				floater.SetDrift(toward.normalized * AshoreDrift);
			}
			if (splashSound != null) Sfx.Play(splashSound, p);
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnSelected);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnSelected);
		}

		private void OnSelected(SelectEnterEventArgs args) {
			if (collected) return;
			Collect();
			Haptics.Pulse(args.interactorObject, Haptics.Light, 0.05f);
		}

		public void Collect() {
			// both hands can grab in the same frame
			if (collected) return;
			collected = true;

			if (resource == null) {
				Debug.LogWarning("ResourcePickup on " + gameObject.name + " has no resource", this);
			} else {
				resource.Add(amount);
				IslandText.Gain(resource.name, amount, transform.position + Vector3.up * 0.15f, stolen);
				ExplorationEvents.RaiseCollected(resource, amount, transform.position, stolen);
			}

			if (collectSound != null) Sfx.Play(collectSound, transform.position);
			if (collectEffect != null) Destroy(Instantiate(collectEffect, transform.position, Quaternion.identity), 2f);
			onCollected.Invoke();
			Collected?.Invoke(this);
			Destroy(gameObject);
		}
	}
}
