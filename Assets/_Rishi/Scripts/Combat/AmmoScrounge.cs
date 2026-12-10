using Shared;
using UnityEngine;

namespace Rishi {
	// Landing on a new island with an almost empty pouch tops it back up to a few musket balls, so running the gun
	// dry is never a dead end. Not twice in a row from the same island: wading out past the shallows and back in
	// counts as entering it again.
	public class AmmoScrounge : MonoBehaviour {

		[Tooltip("Musket Ball resource.")]
		[SerializeField] Resource ammo;
		[Tooltip("Tops up to this many.")]
		[SerializeField] float floor = 3f;
		[SerializeField] string message = "Scrounged a few musket balls.";
		[SerializeField] AudioClip sound;
		[SerializeField] float messageSeconds = 3f;

		private GameObject lastTopUp;

		void OnEnable() {
			ExplorationEvents.IslandEntered += HandleIslandEntered;
		}

		void OnDisable() {
			ExplorationEvents.IslandEntered -= HandleIslandEntered;
		}

		private void HandleIslandEntered(GameObject island) {
			if (ammo == null || island == lastTopUp || ammo.Value >= floor) return;
			lastTopUp = island;
			ammo.Add(floor - ammo.Value);

			// a little ahead of the player, at eye level
			Camera cam = Camera.main;
			if (cam == null) return;
			Vector3 ahead = cam.transform.forward;
			ahead.y = 0f;
			if (ahead.sqrMagnitude < 0.01f) ahead = cam.transform.up;
			ahead.y = 0f;
			Vector3 at = cam.transform.position + ahead.normalized * 1.4f;
			IslandText.Announce(message, at, messageSeconds);
			if (sound != null) Sfx.Play(sound, at);
		}
	}
}
