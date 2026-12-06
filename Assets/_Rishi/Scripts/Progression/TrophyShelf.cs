using Alyssa;
using Shared;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Every achievement (ours and the rest of the team's) earns a trophy: it appears in front of the player,
	// spins with a sparkle, then flies to its spot on the shelf. If the shelf is far away (it's on the ship and
	// the player is ashore) the trophy vanishes in a sparkle and pops up on the shelf instead of crossing the sea.
	// Each trophy's name shows as Alyssa's tag pill above it while the player is close, so a full shelf seen from
	// across the deck costs nothing.
	public class TrophyShelf : MonoBehaviour {

		[SerializeField] GameObject trophyPrefab;
		[SerializeField] GameObject sparkle;
		[SerializeField] int perRow = 5;
		[SerializeField] float spacing = 0.45f;
		[SerializeField] float rowHeight = 0.55f;
		[Tooltip("Farther than this (m), the trophy reappears on the shelf instead of flying there.")]
		[SerializeField] float maxFlight = 15f;
		[Tooltip("A trophy's name shows while the player's head is this close to it (m).")]
		[SerializeField] float labelDistance = 3f;

		// the tags must fit between trophies 0.45 m apart (her panels are at least 8 letters wide), and every other
		// one sits a little higher so neighbours don't touch
		const float LabelSize = 0.007f;
		const float LabelHeight = 0.42f;
		const float LabelStagger = 0.07f;

		private class Trophy {
			public Transform transform;
			public string name;
			public int index;
			public TutorialPanel label;
		}

		private readonly HashSet<string> awarded = new HashSet<string>();
		private readonly List<Trophy> trophies = new List<Trophy>();
		private Transform head;
		private int count;

		public int Count => count;

		void Start() {
			if (AchievementsManager.Instance != null) AchievementsManager.Instance.onAchieved.AddListener(Award);
			if (RishiAchievements.Instance != null) RishiAchievements.Instance.Achieved += Award;
		}

		void OnDestroy() {
			if (AchievementsManager.Instance != null) AchievementsManager.Instance.onAchieved.RemoveListener(Award);
			if (RishiAchievements.Instance != null) RishiAchievements.Instance.Achieved -= Award;
			foreach (Trophy t in trophies) if (t.label != null) t.label.Dismiss(true);
		}

		void Update() {
			if (head == null && Camera.main != null) head = Camera.main.transform;
			if (head == null) return;
			for (int i = trophies.Count - 1; i >= 0; i--) {
				Trophy t = trophies[i];
				if (t.transform == null) {
					if (t.label != null) t.label.Dismiss(true);
					trophies.RemoveAt(i);
					continue;
				}
				float d = Vector3.Distance(head.position, t.transform.position);
				if (t.label == null && d < labelDistance) {
					Vector3 offset = Vector3.up * (LabelHeight + (t.index % 2) * LabelStagger);
					t.label = IslandText.Label(t.name, t.transform, offset, LabelSize);
				} else if (t.label != null && d > labelDistance + 0.5f) {
					t.label.Dismiss();
					t.label = null;
				}
			}
		}

		public void Award(string name, string description) {
			if (trophyPrefab == null || !awarded.Add(name)) return;
			int index = count++;
			GameObject trophy = Instantiate(trophyPrefab);
			trophy.name = "Trophy: " + name;
			trophies.Add(new Trophy { transform = trophy.transform, name = name, index = index });
			StartCoroutine(Present(trophy.transform, index));
		}

		// where trophy number i sits, worked out live so a sailing ship doesn't leave it behind
		private Vector3 Slot(int index) {
			return transform.position + transform.right * ((index % perRow) - (perRow - 1) / 2f) * spacing + Vector3.up * (index / perRow) * rowHeight;
		}

		private IEnumerator Present(Transform trophy, int index) {
			Camera cam = Camera.main;
			Vector3 showAt = cam != null
				? cam.transform.position + Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized * 0.9f - Vector3.up * 0.45f
				: Slot(index);
			trophy.position = showAt;
			if (sparkle != null) Destroy(Instantiate(sparkle, showAt, Quaternion.identity), 2f);
			float t = 0f;
			while (t < 2.5f) {
				t += Time.deltaTime;
				trophy.rotation = Quaternion.Euler(0f, t * 200f, 0f);
				trophy.localScale = Vector3.one * Mathf.Min(1f, t * 3f);
				yield return null;
			}

			if (Vector3.Distance(trophy.position, Slot(index)) > maxFlight) {
				yield return Blink(trophy, index);
				yield break;
			}

			Vector3 from = trophy.position;
			t = 0f;
			while (t < 1.5f) {
				t += Time.deltaTime;
				float k = Mathf.SmoothStep(0f, 1f, t / 1.5f);
				trophy.position = Vector3.Lerp(from, Slot(index), k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 1.5f;
				trophy.rotation = Quaternion.Slerp(trophy.rotation, transform.rotation, k);
				yield return null;
			}
			trophy.SetPositionAndRotation(Slot(index), transform.rotation);
			trophy.SetParent(transform, true);
		}

		// shrink away in front of the player, then pop up on the far-off shelf with a little overshoot
		private IEnumerator Blink(Transform trophy, int index) {
			float t = 0f;
			while (t < 0.35f) {
				t += Time.deltaTime;
				trophy.Rotate(0f, 600f * Time.deltaTime, 0f, Space.World);
				trophy.localScale = Vector3.one * (1f - Mathf.SmoothStep(0f, 1f, t / 0.35f));
				yield return null;
			}
			if (sparkle != null) Destroy(Instantiate(sparkle, trophy.position, Quaternion.identity), 2f);

			trophy.SetPositionAndRotation(Slot(index), transform.rotation);
			if (sparkle != null) Destroy(Instantiate(sparkle, trophy.position, Quaternion.identity), 2f);
			t = 0f;
			while (t < 0.4f) {
				t += Time.deltaTime;
				float k = Mathf.Clamp01(t / 0.4f);
				// ease out with overshoot (back)
				float s = 1f + 2.2f * Mathf.Pow(k - 1f, 3f) + 1.2f * Mathf.Pow(k - 1f, 2f);
				trophy.SetPositionAndRotation(Slot(index), transform.rotation);
				trophy.localScale = Vector3.one * s;
				yield return null;
			}
			trophy.localScale = Vector3.one;
			trophy.SetPositionAndRotation(Slot(index), transform.rotation);
			trophy.SetParent(transform, true);
		}
	}
}
