using System.Collections;
using System.Collections.Generic;
using Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Events;

namespace Rishi {
	[System.Serializable]
	public class ReportRow {
		public Stat stat;
		[Tooltip("Osmond's ticking number box (EndOfDayMenu style).")]
		public EOD_StatDisplay display;
		public TMP_Text number;
	}

	// The exploration part of the end-of-day screen: how many discoveries are charted (x / 8), the goal
	// for the next one (only the next one), and what you did at sea today, ticking up like the other
	// end-of-day stats. The `rumor` field keeps its name so the prefab's reference holds; it shows the goal. Drop it into Osmond's EndOfDayMenu canvas; set Start After to his last row so it
	// ticks after his numbers.
	public class ExplorationReport : MonoBehaviour {

		[SerializeField] TMP_Text header;
		[SerializeField] TMP_Text rumor;
		[SerializeField] List<ReportRow> rows = new List<ReportRow>();
		[Tooltip("Optional: start ticking when this display finishes (e.g. Doubloons Earned). Empty = start right away.")]
		[SerializeField] EOD_StatDisplay startAfter;
		[SerializeField] float startDelay = 0.4f;

		// stat values at the last report, so each report shows that day's numbers
		private static readonly Dictionary<Stat, float> lastReport = new Dictionary<Stat, float>();
		private readonly List<float> today = new List<float>();
		private readonly List<UnityAction> hooks = new List<UnityAction>();
		private bool ticked;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		static void ResetStatics() {
			lastReport.Clear();
		}

		// for a report added at runtime (it is already enabled and waiting by then)
		public void SetStartAfter(EOD_StatDisplay display) {
			if (startAfter != null) startAfter.FinishedTicking.RemoveListener(BeginTicking);
			startAfter = display;
			if (ticked || !isActiveAndEnabled) return;
			StopAllCoroutines();
			if (startAfter != null) startAfter.FinishedTicking.AddListener(BeginTicking);
			else StartCoroutine(BeginLater());
		}

		void OnEnable() {
			WriteProgress();
			today.Clear();
			foreach (ReportRow row in rows) {
				float value = 0f, before = 0f;
				if (row.stat != null) {
					value = row.stat.Value;
					lastReport.TryGetValue(row.stat, out before);
					lastReport[row.stat] = value;
				}
				today.Add(Mathf.Max(0f, value - before));
				if (row.number != null) row.number.text = "0";
			}
			if (ticked) {
				// the ticking boxes only count up once; show the numbers straight away after that
				for (int i = 0; i < rows.Count; i++) if (rows[i].number != null) rows[i].number.text = Mathf.Round(today[i]).ToString();
				return;
			}
			if (startAfter != null) startAfter.FinishedTicking.AddListener(BeginTicking);
			else StartCoroutine(BeginLater());
		}

		void OnDisable() {
			if (startAfter != null) startAfter.FinishedTicking.RemoveListener(BeginTicking);
			for (int i = 0; i < hooks.Count && i < rows.Count; i++) {
				if (rows[i].display != null && hooks[i] != null) rows[i].display.FinishedTicking.RemoveListener(hooks[i]);
			}
			hooks.Clear();
		}

		private IEnumerator BeginLater() {
			yield return new WaitForSeconds(startDelay);
			BeginTicking();
		}

		private void BeginTicking() {
			if (startAfter != null) startAfter.FinishedTicking.RemoveListener(BeginTicking);
			ticked = true;
			hooks.Clear();
			// each row starts when the one above it finishes
			for (int i = 0; i < rows.Count; i++) {
				int next = i + 1;
				UnityAction hook = () => Tick(next);
				hooks.Add(hook);
				if (rows[i].display != null) rows[i].display.FinishedTicking.AddListener(hook);
			}
			Tick(0);
		}

		private void Tick(int i) {
			if (i >= rows.Count) return;
			if (rows[i].display != null) rows[i].display.StartStatTicking(today[i]);
			else Tick(i + 1);
		}

		private void WriteProgress() {
			RishiProgression p = RishiProgression.Instance;
			if (p == null) {
				if (header != null) header.text = "Exploration";
				if (rumor != null) rumor.text = "";
				return;
			}
			if (header != null) header.text = "Exploration  <size=80%>Charted " + p.Cleared + " / " + p.Total + "</size>";
			if (rumor == null) return;
			Threshold next = p.Next;
			rumor.text = next == null
				? "<i>All waters charted.</i>"
				: "<b>Next:</b> " + next.goal.Progress;
		}
	}
}
