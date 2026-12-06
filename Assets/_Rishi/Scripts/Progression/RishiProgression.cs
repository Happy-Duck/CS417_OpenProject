using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class Threshold {
		public string title = "New waters";
		public MetricGoal goal = new MetricGoal();
		[Tooltip("Unlock ids released when this threshold is cleared (island types, NPCs, stall goods...).")]
		public List<string> unlocks = new List<string>();
		[Tooltip("Optional body under the reveal card's title. Empty = the title alone says what's new.")]
		[TextArea] public string revealText;
		[System.NonSerialized] public bool cleared;
	}

	// Mastery thresholds for exploration. Thresholds clear in order; the next one's goal (its lure) is
	// exposed through ExplorationSummary for the end-of-day screen. Clearing one shows a reveal card that
	// introduces the new content, then releases it into the world.
	public class RishiProgression : MonoBehaviour {

		public static RishiProgression Instance { get; private set; }

		[SerializeField] List<Threshold> thresholds = new List<Threshold>();
		[SerializeField] AudioClip unlockSound;
		[SerializeField] float revealLead = 2.5f;

		public event System.Action Changed;

		public IReadOnlyList<Threshold> Thresholds => thresholds;
		public int Cleared { get; private set; }
		public int Total => thresholds.Count;
		public Threshold Next => Cleared < thresholds.Count ? thresholds[Cleared] : null;

		private bool revealing;

		public void Configure(List<Threshold> list, AudioClip sound) {
			thresholds = list;
			unlockSound = sound;
		}

		void Awake() {
			Instance = this;
			foreach (Threshold t in thresholds) t.cleared = false;
		}

		void Update() {
			if (revealing) return;
			Threshold next = Next;
			if (next != null && next.goal.Met) StartCoroutine(Clear(next));
		}

		// debug / demo: clear the next threshold right now
		public void ForceNext() {
			if (!revealing && Next != null) StartCoroutine(Clear(Next));
		}

		private IEnumerator Clear(Threshold t) {
			revealing = true;
			t.cleared = true;
			Cleared++;
			// introduce the content first, then let it appear in the world
			RevealCard.Show(t.title, t.revealText, RevealCard.Unlock, unlockSound, 7f);
			Notify();
			yield return new WaitForSeconds(revealLead);
			foreach (string id in t.unlocks) Unlocks.Unlock(id);
			revealing = false;
			Notify();
		}

		private void Notify() {
			Changed?.Invoke();
			ExplorationSummary.RaiseChanged();
		}
	}
}
