using LowPolyUnderwaterPack;
using UnityEngine;

namespace Rishi {
	// Where the sea surface is. Comes from the OceanSurface (falls back to the old UnderwaterPack water),
	// so it's right in every scene no matter how high the ocean sits.
	public static class WaterLevel {

		// In a scene with no water, a lookup would otherwise search every object on every call
		// (loose pickups ask each frame), so a failed search waits a second before trying again.
		private const float RetryInterval = 1f;

		private static WaterMesh water;
		private static OceanSurface ocean;
		private static float nextWaterSearch;
		private static float nextOceanSearch;

		public static WaterMesh Water {
			get {
				if (water == null && Time.realtimeSinceStartup >= nextWaterSearch) {
					water = Object.FindAnyObjectByType<WaterMesh>();
					nextWaterSearch = Time.realtimeSinceStartup + RetryInterval;
				}
				return water;
			}
		}

		public static bool Exists => Ocean() != null || Water != null;

		private static OceanSurface Ocean() {
			if (OceanSurface.Instance != null) return OceanSurface.Instance;
			if (ocean == null && Time.realtimeSinceStartup >= nextOceanSearch) {
				ocean = Object.FindAnyObjectByType<OceanSurface>();
				nextOceanSearch = Time.realtimeSinceStartup + RetryInterval;
			}
			return ocean;
		}

		// flat sea level (no waves)
		public static float Y {
			get {
				OceanSurface o = Ocean();
				if (o != null) return o.SeaLevel;
				WaterMesh w = Water;
				return w != null ? w.transform.position.y : 0f;
			}
		}

		// height of the visible waves at a point
		public static float WaveHeightAt(Vector3 position) {
			OceanSurface o = Ocean();
			if (o != null) return o.HeightAt(position);
			WaterMesh w = Water;
			if (w == null) return 0f;
			return w.GetWaterPointApprox(position).y;
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void ResetStatics() {
			water = null;
			ocean = null;
			nextWaterSearch = 0f;
			nextOceanSearch = 0f;
		}
	}
}
