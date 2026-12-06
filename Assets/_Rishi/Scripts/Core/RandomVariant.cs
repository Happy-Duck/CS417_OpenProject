using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Shows one random child model (palm colors, barrel styles) so repeated props don't look copy-pasted.
	public class RandomVariant : MonoBehaviour {

		public List<GameObject> variants = new List<GameObject>();

		void Awake() {
			if (variants.Count == 0) return;
			int pick = Random.Range(0, variants.Count);
			for (int i = 0; i < variants.Count; i++) {
				if (variants[i] != null) variants[i].SetActive(i == pick);
			}
		}
	}
}
