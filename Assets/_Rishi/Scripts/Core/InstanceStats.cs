using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Per-object stats with passive rates. Ported from my MP2 Stats.cs.
	public class InstanceStats : MonoBehaviour {

		public List<InstanceStat> statList = new List<InstanceStat>();

		// name, old value, new value
		public event System.Action<string, float, float> OnStatChanged;
		public event System.Action<string> OnStatReachedMin;
		public event System.Action<string> OnStatReachedMax;
		public event System.Action<string> OnStatLeftMin;
		public event System.Action<string> OnStatLeftMax;

		void Awake() {
			foreach (InstanceStat stat in statList) {
				if (stat.randomStart) stat.value = Random.Range(stat.min, stat.max);
				stat.Clamp();
				stat.wasAtMin = stat.IsAtMin();
				stat.wasAtMax = stat.IsAtMax();
			}
		}

		void Update() {
			float dt = Time.deltaTime;
			// index loop: a reaction can add or remove listeners while we tick
			for (int i = 0; i < statList.Count; i++) {
				InstanceStat stat = statList[i];
				if (stat.rate == 0f) continue;
				float old = stat.value;
				stat.Tick(dt);
				if (stat.value != old) {
					OnStatChanged?.Invoke(stat.statName, old, stat.value);
					CheckLimits(stat);
				}
			}
		}

		private void CheckLimits(InstanceStat stat) {
			if (stat.IsAtMin()) {
				if (!stat.wasAtMin) {
					stat.wasAtMin = true;
					OnStatReachedMin?.Invoke(stat.statName);
				}
			} else if (stat.wasAtMin) {
				stat.wasAtMin = false;
				OnStatLeftMin?.Invoke(stat.statName);
			}

			if (stat.IsAtMax()) {
				if (!stat.wasAtMax) {
					stat.wasAtMax = true;
					OnStatReachedMax?.Invoke(stat.statName);
				}
			} else if (stat.wasAtMax) {
				stat.wasAtMax = false;
				OnStatLeftMax?.Invoke(stat.statName);
			}
		}

		public bool Has(string name) {
			return Find(name, false) != null;
		}

		public InstanceStat Find(string name, bool warn = true) {
			foreach (InstanceStat stat in statList) {
				if (stat.statName == name) return stat;
			}
			if (warn) Debug.LogWarning("InstanceStats on " + gameObject.name + " has no stat named '" + name + "'", this);
			return null;
		}

		public float Get(string name) {
			InstanceStat stat = Find(name);
			return stat != null ? stat.value : 0f;
		}

		public float GetNormalized(string name) {
			InstanceStat stat = Find(name);
			return stat != null ? stat.GetNormalized() : 0f;
		}

		public float GetMax(string name) {
			InstanceStat stat = Find(name);
			return stat != null ? stat.max : 0f;
		}

		public void Set(string name, float val) {
			InstanceStat stat = Find(name);
			if (stat == null) return;
			float old = stat.value;
			stat.value = val;
			stat.Clamp();
			if (stat.value != old) OnStatChanged?.Invoke(name, old, stat.value);
			// check now, otherwise a passive rate can move it off the limit before Update sees it
			CheckLimits(stat);
		}

		public void Change(string name, float diff) {
			InstanceStat stat = Find(name);
			if (stat == null) return;
			Set(name, stat.value + diff);
		}

		public float GetRate(string name) {
			InstanceStat stat = Find(name);
			return stat != null ? stat.rate : 0f;
		}

		public void SetRate(string name, float rate) {
			InstanceStat stat = Find(name);
			if (stat != null) stat.rate = rate;
		}

		// for building prefabs from code
		public InstanceStat AddStat(string name, float value, float max, float rate = 0f) {
			InstanceStat stat = Find(name, false);
			if (stat == null) {
				stat = new InstanceStat(name, value, max, rate);
				statList.Add(stat);
			}
			return stat;
		}
	}
}
