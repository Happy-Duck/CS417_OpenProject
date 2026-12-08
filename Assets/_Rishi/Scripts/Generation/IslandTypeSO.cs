using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	[System.Serializable]
	public class PatchEntry {
		public GameObject patchPrefab;
		public float weight = 1f;
		[Tooltip("Always try to place one of these first.")]
		public bool required = false;
		public int maxPerIsland = 2;
		[Tooltip("Empty = always allowed.")]
		public string unlockId;
	}

	// A kind of island (Beach Isle, Farm Isle, Wreck Isle...): which base islands it can use and which
	// hand-made patches get stamped onto it.
	[CreateAssetMenu(fileName = "IslandType", menuName = "Rishi/Island Type")]
	public class IslandTypeSO : ScriptableObject {
		public string displayName = "Island";
		[Tooltip("Empty = available from the start. Otherwise unlocked by a progression threshold.")]
		public string unlockId;
		public float weight = 1f;
		[Tooltip("Island variant prefabs (each has an IslandRoot).")]
		public List<GameObject> islands = new List<GameObject>();
		public List<PatchEntry> patches = new List<PatchEntry>();
		public int minPatches = 3;
		public int maxPatches = 5;
		[Tooltip("How many islands of this type get added to the sea when it unlocks.")]
		public int islandsAddedOnUnlock = 3;
		[Header("Decor (multiplies the decor set's densities)")]
		public float decorTrees = 1f;
		public float decorPlants = 1f;
		[TextArea] public string description;
	}
}
