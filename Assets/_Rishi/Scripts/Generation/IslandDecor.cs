using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Grows a DecorSetSO over an island: trees, bushes, rocks, grass and flowers, thousands of them.
	// Nothing here is a GameObject (only tree and rock colliders are). Instances are scattered straight onto
	// the terrain triangles (exact height and slope, no raycasts), grouped into cells and drawn with
	// GPU instancing: trees as one batch per island, shrubs and ground cover per cell near the camera.
	public class IslandDecor : MonoBehaviour {

		// screenshots and tests can measure draw distances from somewhere other than the main camera
		public static Transform ViewOverride;

		private class Batch {
			public DecorItem item;
			public Matrix4x4[] matrices;
			public int[] cellStart;
			public int[] cellCount;
			public Bounds[] cellBounds;
			public RenderParams[] passes;
		}

		private struct KeepOut {
			public float x, z, radius;
		}

		private readonly List<Batch> batches = new List<Batch>();
		private DecorSetSO set;
		private Bounds islandBounds;
		private Transform view;

		public int InstanceCount { get; private set; }
		public int DrawCalls { get; private set; }
		public int DrawnInstances { get; private set; }
		public float BuildMilliseconds { get; private set; }

		public static IslandDecor Grow(IslandRoot island, DecorSetSO set, int seed) {
			if (island == null || set == null) return null;
			IslandDecor decor = island.gameObject.AddComponent<IslandDecor>();
			decor.Build(island, set, seed);
			return decor;
		}

		public int CountOf(DecorBand band) {
			int n = 0;
			foreach (Batch b in batches) if (b.item.band == band) n += b.matrices.Length;
			return n;
		}

		private void Build(IslandRoot island, DecorSetSO decorSet, int seed) {
			System.Diagnostics.Stopwatch timer = System.Diagnostics.Stopwatch.StartNew();
			set = decorSet;
			MeshCollider ground = island.Ground as MeshCollider;
			if (ground == null || ground.sharedMesh == null || !ground.sharedMesh.isReadable) return;
			islandBounds = ground.bounds;
			islandBounds.Expand(new Vector3(0f, 16f, 0f));

			Mesh mesh = ground.sharedMesh;
			Vector3[] verts = mesh.vertices;
			int[] tris = mesh.triangles;
			Vector2[] uvs = mesh.uv;
			Matrix4x4 toWorld = ground.transform.localToWorldMatrix;
			float sea = island.SeaLevel;
			System.Random rng = new System.Random(seed);

			// one noise field per channel, offset so islands don't share clumps (kept small for float precision)
			Vector2[] noiseOffset = new Vector2[3];
			for (int i = 0; i < noiseOffset.Length; i++) noiseOffset[i] = new Vector2((float)rng.NextDouble() * 900f + 0.37f, (float)rng.NextDouble() * 900f + 0.61f);

			List<KeepOut> keepOut = KeepOutZones(island);
			float trees = island.Type != null ? island.Type.decorTrees : 1f;
			float plants = island.Type != null ? island.Type.decorPlants : 1f;

			int itemCount = set.items.Count;
			// per item: instances bucketed by cell
			Dictionary<int, List<Matrix4x4>>[] cells = new Dictionary<int, List<Matrix4x4>>[itemCount];
			for (int k = 0; k < itemCount; k++) cells[k] = new Dictionary<int, List<Matrix4x4>>();
			Dictionary<long, List<Vector3>> spaced = new Dictionary<long, List<Vector3>>();
			List<Vector3> colliderSpots = new List<Vector3>();
			List<DecorItem> colliderItems = new List<DecorItem>();
			List<float> colliderScales = new List<float>();
			// soft contact shadows under trees, bushes and rocks (no extra rng draws, so the scatter is unchanged)
			bool blobs = set.blobMaterial != null;
			Dictionary<int, List<Matrix4x4>> blobCells = new Dictionary<int, List<Matrix4x4>>();

			for (int t = 0; t + 2 < tris.Length; t += 3) {
				Vector3 a = toWorld.MultiplyPoint3x4(verts[tris[t]]);
				Vector3 b = toWorld.MultiplyPoint3x4(verts[tris[t + 1]]);
				Vector3 c = toWorld.MultiplyPoint3x4(verts[tris[t + 2]]);
				if (Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - sea < 0.35f) continue;
				Vector3 cross = Vector3.Cross(b - a, c - a);
				float area = cross.magnitude * 0.5f;
				if (area < 0.01f) continue;
				Vector3 normal = cross.normalized;
				if (normal.y < 0f) normal = -normal;
				float slope = Vector3.Angle(normal, Vector3.up);
				bool grass = IsGrass((uvs[tris[t]] + uvs[tris[t + 1]] + uvs[tris[t + 2]]) / 3f);

				for (int k = 0; k < itemCount; k++) {
					DecorItem item = set.items[k];
					if (item.mesh == null) continue;
					if (item.surface == DecorSurface.Sand && grass) continue;
					if (item.surface == DecorSurface.Grass && !grass) continue;
					if (slope > item.maxSlope) continue;

					float expected = area / 100f * item.density * (item.band == DecorBand.Tree ? trees : plants);
					int count = (int)expected;
					if (rng.NextDouble() < expected - count) count++;
					for (int j = 0; j < count; j++) {
						// uniform random point on the triangle
						float r1 = (float)rng.NextDouble(), r2 = (float)rng.NextDouble();
						if (r1 + r2 > 1f) { r1 = 1f - r1; r2 = 1f - r2; }
						Vector3 p = a + (b - a) * r1 + (c - a) * r2;
						if (p.y - sea < 0.35f) continue;

						// clumps and clearings: soft edge around the threshold
						Vector2 o = noiseOffset[Mathf.Clamp(item.noiseChannel, 0, noiseOffset.Length - 1)];
						float noise = Mathf.PerlinNoise(p.x / set.clumpSize + o.x, p.z / set.clumpSize + o.y);
						float keep = Mathf.InverseLerp(item.noiseThreshold - 0.05f, item.noiseThreshold + 0.12f, noise);
						if (rng.NextDouble() > keep) continue;
						if (Blocked(p, item.clearance, keepOut)) continue;
						if (item.spacing > 0f && Crowded(p, item.spacing, item.band, spaced)) continue;

						float yaw = (float)rng.NextDouble() * 360f;
						float scale = Mathf.Lerp(item.scale.x, item.scale.y, (float)rng.NextDouble());
						Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
						if (item.tilt > 0f && slope > 0.01f) {
							Vector3 up = Vector3.Slerp(Vector3.up, normal, Mathf.Min(1f, item.tilt / slope));
							rot = Quaternion.FromToRotation(Vector3.up, up) * rot;
						}
						// a tilted item still has its low edge on the slope: sink by how far that edge would hover
						float hover = item.tilt > 0f ? 0f : Mathf.Tan(Mathf.Min(slope, 40f) * Mathf.Deg2Rad) * FootRadius(item) * scale;
						Vector3 pos = p - Vector3.up * ((item.sink + hover) * scale) - rot * Vector3.up * (item.baseLift * scale);
						Matrix4x4 m = Matrix4x4.TRS(pos, rot, Vector3.one * scale);

						int cell = CellOf(p, item.band);
						if (!cells[k].TryGetValue(cell, out List<Matrix4x4> list)) {
							list = new List<Matrix4x4>();
							cells[k][cell] = list;
						}
						list.Add(m);
						if (blobs && item.blob > 0f) AddBlob(blobCells, p, normal, yaw, item.blob * scale);
						if (item.spacing > 0f) Remember(p, item.band, spaced);
						if (item.collider.x > 0f) {
							colliderSpots.Add(p);
							colliderItems.Add(item);
							colliderScales.Add(scale);
						}
					}
				}
			}

			for (int k = 0; k < itemCount; k++) {
				if (cells[k].Count > 0) batches.Add(MakeBatch(set.items[k], cells[k], rng));
			}
			if (blobCells.Count > 0) batches.Add(MakeBatch(BlobItem(), blobCells, rng));
			MakeColliders(island, colliderSpots, colliderItems, colliderScales);
			InstanceCount = 0;
			foreach (Batch batch in batches) InstanceCount += batch.matrices.Length;
			BuildMilliseconds = (float)timer.Elapsed.TotalMilliseconds;
		}

		private static Mesh blobQuad;
		private DecorItem blobItem;

		private DecorItem BlobItem() {
			if (blobItem == null) blobItem = new DecorItem { name = "Contact Shadows", mesh = BlobQuad(), materials = new[] { set.blobMaterial }, band = DecorBand.Shadow };
			return blobItem;
		}

		// a flat 1 x 1 m quad lying on the ground; the shader turns it into a soft disc
		private static Mesh BlobQuad() {
			if (blobQuad != null) return blobQuad;
			blobQuad = new Mesh { name = "Blob Shadow Quad", hideFlags = HideFlags.DontSave };
			blobQuad.vertices = new[] { new Vector3(-0.5f, 0f, -0.5f), new Vector3(0.5f, 0f, -0.5f), new Vector3(-0.5f, 0f, 0.5f), new Vector3(0.5f, 0f, 0.5f) };
			blobQuad.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
			blobQuad.triangles = new[] { 0, 2, 1, 1, 2, 3 };
			blobQuad.RecalculateNormals();
			blobQuad.RecalculateBounds();
			return blobQuad;
		}

		// lies along the ground under the instance, a hair above it (the shader also pulls it forward in depth)
		private void AddBlob(Dictionary<int, List<Matrix4x4>> blobCells, Vector3 p, Vector3 normal, float yaw, float radius) {
			Quaternion rot = Quaternion.FromToRotation(Vector3.up, normal) * Quaternion.Euler(0f, yaw, 0f);
			Matrix4x4 m = Matrix4x4.TRS(p + normal * 0.03f, rot, new Vector3(radius * 2f, 1f, radius * 2f));
			int cell = CellOf(p, DecorBand.Shadow);
			if (!blobCells.TryGetValue(cell, out List<Matrix4x4> list)) {
				list = new List<Matrix4x4>();
				blobCells[cell] = list;
			}
			list.Add(m);
		}

		// how wide the part touching the ground is, so upright items can be sunk enough on a slope
		private static float FootRadius(DecorItem item) {
			switch (item.band) {
				case DecorBand.Tree: return 0.35f;
				case DecorBand.Ground: return 0.3f;
				default: return item.mesh != null ? Mathf.Min(item.mesh.bounds.extents.x, item.mesh.bounds.extents.z) * 0.5f : 0.4f;
			}
		}

		private bool IsGrass(Vector2 uv) {
			if (set.surfaceLookup == null) return true;
			Color col = set.surfaceLookup.GetPixelBilinear(uv.x, uv.y);
			return col.g > col.r + 0.05f;
		}

		private static List<KeepOut> KeepOutZones(IslandRoot island) {
			List<KeepOut> zones = new List<KeepOut>();
			foreach (PatchInfo patch in island.PropsRoot.GetComponentsInChildren<PatchInfo>(true)) {
				Vector3 p = patch.transform.position;
				zones.Add(new KeepOut { x = p.x, z = p.z, radius = patch.radius });
			}
			if (island.Landing != null) {
				Vector3 l = island.Landing.position;
				zones.Add(new KeepOut { x = l.x, z = l.z, radius = 7f });
				// the rowboat and the walk up from it
				Transform boat = island.Landing.Find("Rowboat");
				if (boat != null) {
					Vector3 r = boat.position;
					zones.Add(new KeepOut { x = r.x, z = r.z, radius = 5f });
					zones.Add(new KeepOut { x = (r.x + l.x) * 0.5f, z = (r.z + l.z) * 0.5f, radius = 4f });
				}
			}
			return zones;
		}

		private static bool Blocked(Vector3 p, float clearance, List<KeepOut> zones) {
			foreach (KeepOut z in zones) {
				float dx = p.x - z.x, dz = p.z - z.z, r = z.radius + clearance;
				if (dx * dx + dz * dz < r * r) return true;
			}
			return false;
		}

		private const float SpacingCell = 6f;

		private static long SpacingKey(int x, int z, DecorBand band) {
			return ((long)band << 48) ^ ((long)(x & 0xffffff) << 24) ^ (long)(z & 0xffffff);
		}

		private static bool Crowded(Vector3 p, float spacing, DecorBand band, Dictionary<long, List<Vector3>> spaced) {
			int cx = Mathf.FloorToInt(p.x / SpacingCell), cz = Mathf.FloorToInt(p.z / SpacingCell);
			for (int dx = -1; dx <= 1; dx++) {
				for (int dz = -1; dz <= 1; dz++) {
					if (!spaced.TryGetValue(SpacingKey(cx + dx, cz + dz, band), out List<Vector3> list)) continue;
					foreach (Vector3 q in list) {
						float x = p.x - q.x, z = p.z - q.z;
						if (x * x + z * z < spacing * spacing) return true;
					}
				}
			}
			return false;
		}

		private static void Remember(Vector3 p, DecorBand band, Dictionary<long, List<Vector3>> spaced) {
			long key = SpacingKey(Mathf.FloorToInt(p.x / SpacingCell), Mathf.FloorToInt(p.z / SpacingCell), band);
			if (!spaced.TryGetValue(key, out List<Vector3> list)) {
				list = new List<Vector3>();
				spaced[key] = list;
			}
			list.Add(p);
		}

		private int CellOf(Vector3 p, DecorBand band) {
			if (band == DecorBand.Tree) return 0;
			// contact shadows share the big shrub cells: a few draws per island, not one per small ground cell
			float size = band == DecorBand.Ground ? set.groundCell : set.shrubCell;
			int x = Mathf.FloorToInt((p.x - islandBounds.min.x) / size);
			int z = Mathf.FloorToInt((p.z - islandBounds.min.z) / size);
			return x * 1024 + z;
		}

		private Batch MakeBatch(DecorItem item, Dictionary<int, List<Matrix4x4>> byCell, System.Random rng) {
			Batch batch = new Batch { item = item };
			int total = 0;
			foreach (List<Matrix4x4> list in byCell.Values) total += list.Count;
			batch.matrices = new Matrix4x4[total];
			batch.cellStart = new int[byCell.Count];
			batch.cellCount = new int[byCell.Count];
			batch.cellBounds = new Bounds[byCell.Count];
			Bounds local = item.mesh.bounds;
			float reach = local.extents.magnitude;

			// deterministic cell order
			List<int> keys = new List<int>(byCell.Keys);
			keys.Sort();
			int at = 0;
			for (int c = 0; c < keys.Count; c++) {
				List<Matrix4x4> list = byCell[keys[c]];
				// shuffle so drawing the first N of a cell thins it evenly
				for (int i = list.Count - 1; i > 0; i--) {
					int j = rng.Next(i + 1);
					(list[i], list[j]) = (list[j], list[i]);
				}
				Bounds bounds = new Bounds(list[0].MultiplyPoint3x4(local.center), Vector3.zero);
				foreach (Matrix4x4 m in list) {
					float s = m.lossyScale.x;
					bounds.Encapsulate(new Bounds(m.MultiplyPoint3x4(local.center), Vector3.one * reach * s * 2f));
				}
				list.CopyTo(batch.matrices, at);
				batch.cellStart[c] = at;
				batch.cellCount[c] = list.Count;
				batch.cellBounds[c] = bounds;
				at += list.Count;
			}

			int passes = Mathf.Min(item.mesh.subMeshCount, item.materials != null ? item.materials.Length : 0);
			batch.passes = new RenderParams[passes];
			for (int s = 0; s < passes; s++) {
				batch.passes[s] = new RenderParams(item.materials[s]) {
					layer = gameObject.layer,
					shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
					receiveShadows = true,
					lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off,
					reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off
				};
			}
			return batch;
		}

		private static void MakeColliders(IslandRoot island, List<Vector3> spots, List<DecorItem> items, List<float> scales) {
			if (spots.Count == 0) return;
			// under the props root so they switch off with the props when you sail away
			GameObject holder = new GameObject("Decor Colliders");
			holder.transform.SetParent(island.PropsRoot, false);
			for (int i = 0; i < spots.Count; i++) {
				GameObject g = new GameObject(items[i].name);
				g.transform.SetParent(holder.transform, false);
				g.transform.position = spots[i];
				CapsuleCollider capsule = g.AddComponent<CapsuleCollider>();
				capsule.radius = items[i].collider.x * scales[i];
				capsule.height = Mathf.Max(capsule.radius * 2f, items[i].collider.y * scales[i]);
				capsule.center = new Vector3(0f, capsule.height * 0.5f - 0.2f, 0f);
			}
		}

		void LateUpdate() {
			DrawCalls = 0;
			DrawnInstances = 0;
			if (batches.Count == 0) return;
			Vector3 eye;
			if (ViewOverride != null) eye = ViewOverride.position;
			else {
				if (view == null) {
					Camera main = Camera.main;
					if (main == null) return;
					view = main.transform;
				}
				eye = view.position;
			}
			float toIsland = Mathf.Sqrt(islandBounds.SqrDistance(eye));
			if (toIsland > set.treeDistance) return;

			foreach (Batch batch in batches) {
				DecorBand band = batch.item.band;
				float far = band == DecorBand.Tree ? set.treeDistance
					: band == DecorBand.Shrub ? set.shrubDistance
					: band == DecorBand.Shadow ? set.blobDistance
					: set.groundDistance;
				if (toIsland > far) continue;
				for (int c = 0; c < batch.cellCount.Length; c++) {
					int count = batch.cellCount[c];
					float d = band == DecorBand.Tree ? toIsland : Mathf.Sqrt(batch.cellBounds[c].SqrDistance(eye));
					if (d > far) continue;
					if (band == DecorBand.Tree && d > set.treeThinStart) {
						count = Mathf.CeilToInt(count * Mathf.Lerp(1f, set.treeFarFraction, Mathf.InverseLerp(set.treeThinStart, set.treeDistance, d)));
					} else if (band == DecorBand.Shrub && d > far * 0.55f) {
						count = Mathf.CeilToInt(count * Mathf.Lerp(1f, 0.35f, Mathf.InverseLerp(far * 0.55f, far, d)));
					}
					if (count <= 0) continue;
					for (int s = 0; s < batch.passes.Length; s++) {
						RenderParams rp = batch.passes[s];
						rp.worldBounds = batch.cellBounds[c];
						Graphics.RenderMeshInstanced(rp, batch.item.mesh, s, batch.matrices, count, batch.cellStart[c]);
						DrawCalls++;
					}
					DrawnInstances += count;
				}
			}
		}
	}
}
