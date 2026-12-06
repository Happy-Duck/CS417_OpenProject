using UnityEngine;

namespace Rishi {
	// What kind of island thing this is, so trackers and achievements can count it.
	public enum PropKind {
		None,
		Villager, Chicken, Cow, Pig,
		RumBarrel, Shipwreck, MarketStall, VillagerChest, PalmTree, SeaweedClump, Haystack, Driftwood,
		RicePaddy, WheatField, LeekPatch, VeggiePatch, EdamameBush, DigMound,
	}

	public class PropTag : MonoBehaviour {
		public PropKind kind;

		public static PropKind KindOf(GameObject obj) {
			if (obj == null) return PropKind.None;
			PropTag tag = obj.GetComponentInParent<PropTag>();
			return tag != null ? tag.kind : PropKind.None;
		}

		public static bool IsAnimal(PropKind kind) {
			return kind == PropKind.Chicken || kind == PropKind.Cow || kind == PropKind.Pig;
		}
	}
}
