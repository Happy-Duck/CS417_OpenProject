using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// how far away a kind of decor is still drawn
	public enum DecorBand { Tree, Shrub, Ground, Shadow }

	// sand = the beach slopes, grass = the island tops
	public enum DecorSurface { Any, Sand, Grass }

	[System.Serializable]
	public class DecorItem {
		public string name;
		[Tooltip("One combined mesh (see the decor builder): one draw per batch.")]
		public Mesh mesh;
		[Tooltip("One per submesh, with GPU instancing on.")]
		public Material[] materials;
		public DecorBand band = DecorBand.Shrub;
		public DecorSurface surface = DecorSurface.Grass;
		[Tooltip("Instances per 100 m² where the clump noise is high.")]
		public float density = 1f;
		[Tooltip("Items sharing a noise channel grow in the same clumps (0 = groves, 1 = undergrowth, 2 = meadows).")]
		public int noiseChannel = 0;
		[Tooltip("Clump noise must be above this to grow (0..1). Higher = smaller, rarer clumps.")]
		[Range(0f, 1f)] public float noiseThreshold = 0.45f;
		public Vector2 scale = new Vector2(0.85f, 1.15f);
		public float maxSlope = 30f;
		[Tooltip("Lean with the ground up to this many degrees (rocks, logs, grass). Trees stay upright.")]
		public float tilt = 0f;
		[Tooltip("Push into the ground (m) so no edge shows a gap on bumpy ground.")]
		public float sink = 0.05f;
		[Tooltip("Mesh bottom above its pivot (filled in by the builder); corrected so it sits on the ground.")]
		public float baseLift = 0f;
		[Tooltip("No other instance of this band within this distance (m). 0 = no spacing.")]
		public float spacing = 0f;
		[Tooltip("Extra room kept clear around patches (m): bigger for things you can bump into.")]
		public float clearance = 1f;
		[Tooltip("Capsule collider (radius, height) so you can't walk or shoot through it. Zero = none.")]
		public Vector2 collider = Vector2.zero;
		[Tooltip("Soft contact shadow under each instance: radius in m (before scale). 0 = none.")]
		public float blob = 0f;
	}

	// The vegetation and clutter scattered over every island, drawn with GPU instancing (no GameObjects).
	[CreateAssetMenu(fileName = "DecorSet", menuName = "Rishi/Decor Set")]
	public class DecorSetSO : ScriptableObject {
		public List<DecorItem> items = new List<DecorItem>();
		[Tooltip("Readable copy of the terrain atlas: green texels are grass, the rest is sand.")]
		public Texture2D surfaceLookup;
		[Tooltip("Size of one clump in the noise (m).")]
		public float clumpSize = 38f;

		[Header("Draw distances (m)")]
		public float treeDistance = 1500f;
		[Tooltip("Past this, trees thin out toward treeFarFraction.")]
		public float treeThinStart = 350f;
		[Range(0f, 1f)] public float treeFarFraction = 0.35f;
		public float shrubDistance = 320f;
		public float groundDistance = 45f;
		[Tooltip("Contact shadows (blob) under trees, bushes and rocks fade out past this.")]
		public float blobDistance = 140f;

		[Header("Batching")]
		public float shrubCell = 96f;
		public float groundCell = 24f;

		[Header("Contact shadows")]
		[Tooltip("Rishi/Blob Shadow material with GPU instancing on. Empty = no contact shadows.")]
		public Material blobMaterial;
	}
}
