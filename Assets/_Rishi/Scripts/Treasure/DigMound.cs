using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Rishi {
	// A suspicious sandy mound. Grab it (or hit it with a shovel) to dig. If treasure is buried here a chest
	// rises out of the sand and bursts open; if not, the player is told the X marks a different spot.
	[RequireComponent(typeof(XRSimpleInteractable))]
	[RequireComponent(typeof(InstanceStats))]
	public class DigMound : MonoBehaviour {

		[SerializeField] bool hasTreasure = true;
		[SerializeField] float perScoop = 34f;
		[SerializeField] GameObject chestModel;
		[SerializeField] LootDropper treasure;
		[SerializeField] GameObject dustEffect;
		[SerializeField] GameObject sparkle;
		[SerializeField] AudioClip digSound;
		[SerializeField] AudioClip treasureSound;
		[Tooltip("Before treasure maps exist, an empty mound doesn't mention a map.")]
		[SerializeField] string mapsUnlockId = "treasure_maps";
		[Tooltip("The heap of sand: it sinks away once dug. Empty = squash the whole mound instead.")]
		[SerializeField] GameObject moundModel;
		[Tooltip("The open hole shown once dug (the chest rises out of it).")]
		[SerializeField] GameObject dugModel;

		public bool HasTreasure => hasTreasure;

		private InstanceStats stats;
		private XRSimpleInteractable interactable;
		private bool done;

		public void SetTreasure(bool buried) {
			hasTreasure = buried;
		}

		void Awake() {
			stats = GetComponent<InstanceStats>();
			stats.AddStat("Dig Progress", 0f, 100f);
			interactable = GetComponent<XRSimpleInteractable>();
		}

		void OnEnable() {
			interactable.selectEntered.AddListener(OnScoop);
		}

		void OnDisable() {
			interactable.selectEntered.RemoveListener(OnScoop);
		}

		private void OnScoop(SelectEnterEventArgs args) {
			if (done) return;
			Dig(perScoop);
			// the last scoop (the one that finishes the hole) lands harder
			Haptics.Pulse(args.interactorObject, done ? Haptics.Firm : Haptics.Medium, done ? 0.15f : 0.08f);
		}

		public void Dig(float amount) {
			if (done) return;
			if (dustEffect != null) Destroy(Instantiate(dustEffect, transform.position + Vector3.up * 0.2f, Quaternion.identity), 3f);
			if (digSound != null) Sfx.Play(digSound, transform.position);
			stats.Change("Dig Progress", amount);
			if (stats.Get("Dig Progress") < 100f) return;
			done = true;
			// the sand caves in first, so a chest comes up out of the open hole
			StartCoroutine(Sink());
			if (hasTreasure) {
				StartCoroutine(RaiseChest());
			} else {
				string why = Unlocks.IsUnlocked(mapsUnlockId)
					? "Just sand.\nThe X is somewhere else."
					: "Just sand.\nNothing buried here.";
				Hint.Show("dig_decoy", why, transform.position + Vector3.up * 1.2f);
			}
		}

		private IEnumerator RaiseChest() {
			GameObject chest = chestModel != null ? Instantiate(chestModel, transform.position - Vector3.up * 0.8f, transform.rotation) : null;
			if (treasureSound != null) Sfx.Play(treasureSound, transform.position, 1f, 0f);
			float t = 0f;
			while (chest != null && t < 1.2f) {
				t += Time.deltaTime;
				chest.transform.position = transform.position + Vector3.up * Mathf.Lerp(-0.8f, 0.05f, t / 1.2f);
				yield return null;
			}
			if (sparkle != null) Destroy(Instantiate(sparkle, transform.position + Vector3.up * 0.6f, Quaternion.identity), 3f);
			if (treasure != null) treasure.DropAt(transform.position + Vector3.up * 0.4f);
			if (ExplorationTracker.Instance != null) ExplorationTracker.Instance.TreasureFound();
			IslandText.Announce("Buried treasure!", transform.position + Vector3.up * 1.4f, 3f);
		}

		// the heap of sand sinks into the open hole (or, without the two models, the mound flattens out)
		private IEnumerator Sink() {
			interactable.enabled = false;
			if (moundModel == null || dugModel == null) {
				Vector3 whole = transform.localScale;
				for (float t = 0f; t < 1f; t += Time.deltaTime) {
					transform.localScale = new Vector3(whole.x, Mathf.Lerp(whole.y, whole.y * 0.15f, t), whole.z);
					yield return null;
				}
				yield break;
			}
			dugModel.SetActive(true);
			FitColliderTo(dugModel);
			Transform heap = moundModel.transform;
			Vector3 start = heap.localScale;
			const float duration = 0.35f;
			for (float t = 0f; t < duration; t += Time.deltaTime) {
				float k = t / duration;
				heap.localScale = new Vector3(start.x * Mathf.Lerp(1f, 0.85f, k), start.y * Mathf.Lerp(1f, 0.05f, k * k), start.z * Mathf.Lerp(1f, 0.85f, k));
				yield return null;
			}
			moundModel.SetActive(false);
			heap.localScale = start;
		}

		// once dug, the collider is only the rim of the hole, so loot lands in it instead of on air
		private void FitColliderTo(GameObject model) {
			BoxCollider box = GetComponent<BoxCollider>();
			MeshFilter filter = model.GetComponent<MeshFilter>();
			if (box == null || filter == null || filter.sharedMesh == null) return;
			Bounds b = filter.sharedMesh.bounds;
			Vector3 s = model.transform.localScale;
			box.center = model.transform.localPosition + Vector3.Scale(b.center, s);
			box.size = Vector3.Scale(b.size, s);
		}
	}
}
