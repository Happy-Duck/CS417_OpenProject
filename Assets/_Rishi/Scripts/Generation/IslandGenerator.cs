using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	// Stamps hand-designed patch prefabs onto an island at semi-random spots.
	// Spots are sampled on the island surface and sorted into Shore and Inland by height above the sea.
	public static class IslandGenerator {

		public const float ShoreMinHeight = 0.25f;
		public const float MaxSlope = 24f;
		public const float MaxShoreSlope = 38f;
		public const float SampleSpacing = 2.5f;
		// land within this many grid cells (2 x 2.5m) of water counts as shore
		public const int ShoreCells = 2;
		// patches spread over this much of the island around where you come ashore (m)
		public const float ReachFromLanding = 200f;
		// the shallows: sea floor this far below the surface (m)
		public const float ShallowsMin = -1.6f;
		public const float ShallowsMax = -0.25f;

		private struct Spot {
			public Vector3 point;
			public IslandZone zone;
		}

		private struct Placed {
			public Vector3 point;
			public float radius;
		}

		public static List<GameObject> Populate(IslandRoot island, IslandTypeSO type, System.Random rng) {
			List<GameObject> spawned = new List<GameObject>();
			Collider ground = island.Ground;
			if (ground == null || type == null) return spawned;

			List<Spot> spots = SampleSpots(ground, island.SeaLevel, rng);
			// fill outward from the landing (with some jitter) so content is a short walk from where you arrive
			if (island.Landing != null) OrderFromLanding(spots, island.Landing.position, rng);
			else Shuffle(spots, rng);

			List<Placed> placed = new List<Placed>();
			// keep the landing spot clear so you don't teleport into a palm tree
			if (island.Landing != null) placed.Add(new Placed { point = island.Landing.position, radius = 4f });

			Dictionary<PatchEntry, int> counts = new Dictionary<PatchEntry, int>();
			int target = rng.Next(type.minPatches, type.maxPatches + 1);
			int made = 0;

			foreach (PatchEntry entry in type.patches) {
				if (!entry.required || !Allowed(entry, counts)) continue;
				GameObject patch = TryPlace(island, entry, spots, placed, rng);
				if (patch == null) continue;
				Count(counts, entry);
				spawned.Add(patch);
				made++;
			}

			int attempts = 0;
			while (made < target && attempts < 30) {
				attempts++;
				PatchEntry entry = PickWeighted(type.patches, counts, rng);
				if (entry == null) break;
				GameObject patch = TryPlace(island, entry, spots, placed, rng);
				// count failed tries too, so a patch that never fits doesn't get picked forever
				Count(counts, entry);
				if (patch == null) continue;
				spawned.Add(patch);
				made++;
			}

			Physics.SyncTransforms();
			return spawned;
		}

		// These islands are flat plateaus with steep sandy edges, so "shore" means "close to the water",
		// not "low". Sample a grid, mark water cells, then call land within ShoreCells of water the shore.
		private static List<Spot> SampleSpots(Collider ground, float seaLevel, System.Random rng) {
			List<Spot> spots = new List<Spot>();
			Bounds b = ground.bounds;
			float top = b.max.y + 5f;
			// coarser sampling on big islands keeps generation quick
			float spacing = Mathf.Clamp(Mathf.Max(b.size.x, b.size.z) / 110f, SampleSpacing, 4.5f);
			int nx = Mathf.CeilToInt(b.size.x / spacing) + 1;
			int nz = Mathf.CeilToInt(b.size.z / spacing) + 1;
			bool[,] land = new bool[nx, nz];
			RaycastHit[,] hits = new RaycastHit[nx, nz];

			for (int i = 0; i < nx; i++) {
				for (int j = 0; j < nz; j++) {
					Vector3 p = new Vector3(b.min.x + i * spacing, top, b.min.z + j * spacing);
					if (!ground.Raycast(new Ray(p, Vector3.down), out RaycastHit hit, b.size.y + 20f)) continue;
					float height = hit.point.y - seaLevel;
					if (height < ShoreMinHeight) {
						// sea floor just off the beach: room for kelp
						if (height >= ShallowsMin && height <= ShallowsMax) spots.Add(new Spot { point = hit.point, zone = IslandZone.Shallows });
						continue;
					}
					land[i, j] = true;
					hits[i, j] = hit;
				}
			}

			for (int i = 0; i < nx; i++) {
				for (int j = 0; j < nz; j++) {
					if (!land[i, j]) continue;
					bool nearWater = false;
					for (int di = -ShoreCells; di <= ShoreCells && !nearWater; di++) {
						for (int dj = -ShoreCells; dj <= ShoreCells; dj++) {
							int a = i + di, c = j + dj;
							if (a < 0 || c < 0 || a >= nx || c >= nz || !land[a, c]) { nearWater = true; break; }
						}
					}
					float slope = Vector3.Angle(hits[i, j].normal, Vector3.up);
					if (slope > (nearWater ? MaxShoreSlope : MaxSlope)) continue;
					spots.Add(new Spot { point = hits[i, j].point, zone = nearWater ? IslandZone.Shore : IslandZone.Inland });
				}
			}
			return spots;
		}

		private static GameObject TryPlace(IslandRoot island, PatchEntry entry, List<Spot> spots, List<Placed> placed, System.Random rng) {
			if (entry.patchPrefab == null) return null;
			PatchInfo info = entry.patchPrefab.GetComponent<PatchInfo>();
			float radius = info != null ? info.radius : 3f;
			IslandZone zone = info != null ? info.zone : IslandZone.Any;
			float maxRise = info != null ? info.maxRise : 0f;
			float maxHeight = info != null ? info.maxHeightAboveWater : 0f;
			float maxSlope = info != null ? info.maxSlope : 0f;

			foreach (Spot spot in spots) {
				if (zone != IslandZone.Any && spot.zone != zone) continue;
				// "any" still means dry land
				if (zone == IslandZone.Any && spot.zone == IslandZone.Shallows) continue;
				if (maxHeight > 0f && spot.point.y - island.SeaLevel > maxHeight) continue;
				if (Overlaps(spot.point, radius, placed)) continue;
				if (!Fits(island, spot.point, radius, zone, maxRise, maxSlope)) continue;

				float yaw = (float)rng.NextDouble() * 360f;
				GameObject patch = Object.Instantiate(entry.patchPrefab, spot.point, Quaternion.Euler(0f, yaw, 0f), island.PropsRoot);
				patch.name = entry.patchPrefab.name;
				Physics.SyncTransforms();
				foreach (PatchSlot slot in patch.GetComponentsInChildren<PatchSlot>()) slot.Fill(rng, island.Ground);
				GroundFit.SettleFixedParts(patch, island.Ground);
				placed.Add(new Placed { point = spot.point, radius = radius });
				return patch;
			}
			return null;
		}

		private static bool Overlaps(Vector3 point, float radius, List<Placed> placed) {
			foreach (Placed p in placed) {
				Vector2 d = new Vector2(point.x - p.point.x, point.z - p.point.z);
				if (d.magnitude < radius + p.radius) return true;
			}
			return false;
		}

		// check a ring around the spot so the whole patch sits on land (shore patches may dip into the surf)
		// and, if the patch asks, that the ground is level and gentle enough for it
		private static bool Fits(IslandRoot island, Vector3 center, float radius, IslandZone zone, float maxRise, float maxSlope) {
			Collider ground = island.Ground;
			int onLand = 0, inShallows = 0;
			float low = center.y, high = center.y;
			const int samples = 8;
			if (maxSlope > 0f) {
				Ray down = new Ray(new Vector3(center.x, ground.bounds.max.y + 5f, center.z), Vector3.down);
				if (ground.Raycast(down, out RaycastHit mid, ground.bounds.size.y + 20f) && Vector3.Angle(mid.normal, Vector3.up) > maxSlope) return false;
			}
			for (int ring = 0; ring < 2; ring++) {
				// outer ring decides land/water; the inner ring only adds height samples
				float reach = ring == 0 ? 0.85f : 0.45f;
				for (int i = 0; i < samples; i++) {
					float a = (i + ring * 0.5f) / samples * Mathf.PI * 2f;
					Vector3 p = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius * reach;
					Ray ray = new Ray(new Vector3(p.x, ground.bounds.max.y + 5f, p.z), Vector3.down);
					if (!ground.Raycast(ray, out RaycastHit hit, ground.bounds.size.y + 20f)) continue;
					float height = hit.point.y - island.SeaLevel;
					low = Mathf.Min(low, hit.point.y);
					high = Mathf.Max(high, hit.point.y);
					// only the dry part counts: a shore patch may still hang over the surf
					if (maxSlope > 0f && height >= ShoreMinHeight * 0.5f && Vector3.Angle(hit.normal, Vector3.up) > maxSlope) return false;
					if (ring > 0) continue;
					if (height >= ShoreMinHeight * 0.5f) onLand++;
					if (height >= ShallowsMin - 1f && height <= 0.6f) inShallows++;
				}
			}
			if (maxRise > 0f && high - low > maxRise) return false;
			// kelp beds: the sea floor all around, not a cliff dropping into deep water
			if (zone == IslandZone.Shallows) return inShallows >= samples - 1;
			// shore patches (wrecks, seaweed) are meant to hang into the surf a bit
			return zone == IslandZone.Shore ? onLand >= 3 : onLand == samples;
		}

		private static bool Allowed(PatchEntry entry, Dictionary<PatchEntry, int> counts) {
			if (entry.patchPrefab == null || !Unlocks.IsUnlocked(entry.unlockId)) return false;
			counts.TryGetValue(entry, out int n);
			return n < entry.maxPerIsland;
		}

		private static void Count(Dictionary<PatchEntry, int> counts, PatchEntry entry) {
			counts.TryGetValue(entry, out int n);
			counts[entry] = n + 1;
		}

		private static PatchEntry PickWeighted(List<PatchEntry> entries, Dictionary<PatchEntry, int> counts, System.Random rng) {
			float total = 0f;
			foreach (PatchEntry e in entries) if (Allowed(e, counts)) total += Mathf.Max(0f, e.weight);
			if (total <= 0f) return null;
			double roll = rng.NextDouble() * total;
			foreach (PatchEntry e in entries) {
				if (!Allowed(e, counts)) continue;
				roll -= Mathf.Max(0f, e.weight);
				if (roll <= 0) return e;
			}
			return null;
		}

		private static void OrderFromLanding(List<Spot> spots, Vector3 landing, System.Random rng) {
			List<KeyValuePair<float, Spot>> keyed = new List<KeyValuePair<float, Spot>>(spots.Count);
			foreach (Spot s in spots) {
				float d = new Vector2(s.point.x - landing.x, s.point.z - landing.z).magnitude;
				// within reach of the landing: mostly random with a mild pull toward it; far spots only as a fallback
				// (an additive bias lets the hundreds of nearby spots always win; scaling a random key keeps it fair)
				float key = d <= ReachFromLanding ? (float)rng.NextDouble() * (1f + d / 150f) : 1000f + d;
				keyed.Add(new KeyValuePair<float, Spot>(key, s));
			}
			keyed.Sort((a, b) => a.Key.CompareTo(b.Key));
			for (int i = 0; i < spots.Count; i++) spots[i] = keyed[i].Value;
		}

		private static void Shuffle<T>(List<T> list, System.Random rng) {
			for (int i = list.Count - 1; i > 0; i--) {
				int j = rng.Next(i + 1);
				(list[i], list[j]) = (list[j], list[i]);
			}
		}
	}
}
