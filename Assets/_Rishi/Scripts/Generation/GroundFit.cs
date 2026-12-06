using System.Collections.Generic;
using UnityEngine;

namespace Rishi {
	public enum FitMode { Sink, Align, None }

	// How a prop settles onto bumpy island ground. Without this, a prop is dropped at the height under its
	// center, so on a slope its downhill edge hangs in the air.
	// Sink: stay upright and lower the prop until its lowest edge touches the lowest ground under it.
	// Align: tilt with the ground (small props: mounds, rocks, crates), then sink whatever still hovers.
	// Props without this component get Sink with the defaults below.
	public class GroundFit : MonoBehaviour {

		public FitMode mode = FitMode.Sink;
		[Tooltip("Push this far into the ground so no edge shows a gap.")]
		public float sinkExtra = 0.04f;
		[Tooltip("Steepest tilt allowed in Align mode (degrees).")]
		public float maxTilt = 12f;
		[Tooltip("Give up on a spot whose ground varies more than this under the footprint (0 = never give up).")]
		public float maxRise = 0f;
		[Tooltip("Never bury the prop deeper than this below the ground at its center.")]
		public float maxSink = 1.2f;
		[Tooltip("Half size of the part that touches the ground (x, z). Zero = from the renderers. Trees: just the trunk.")]
		public Vector2 footprint = Vector2.zero;

		private const int Grid = 3;
		private static readonly List<Renderer> renderers = new List<Renderer>();

		// returns false if the ground here is too uneven for this prop (only when maxRise is set)
		public static bool Settle(GameObject obj, Collider ground) {
			GroundFit fit = obj.GetComponent<GroundFit>();
			if (fit != null) return fit.Settle(ground);
			// walkers stand on the navmesh, which already follows the ground
			if (obj.GetComponent<UnityEngine.AI.NavMeshAgent>() != null) return true;
			return Settle(obj.transform, ground, FitMode.Sink, 0.04f, 0f, 0f, 1.2f, Vector2.zero);
		}

		// for fixed (non-slot) parts of a patch, like fence segments: drop to the ground, then settle
		public static void SettleFixedParts(GameObject patch, Collider ground) {
			foreach (GroundFit fit in patch.GetComponentsInChildren<GroundFit>()) {
				if (fit.GetComponentInParent<PatchSlot>() != null) continue;
				Vector3 p = fit.transform.position;
				Ray ray = new Ray(new Vector3(p.x, ground.bounds.max.y + 5f, p.z), Vector3.down);
				if (!ground.Raycast(ray, out RaycastHit hit, ground.bounds.size.y + 20f)) continue;
				fit.transform.position = hit.point;
				fit.Settle(ground);
			}
		}

		public bool Settle(Collider ground) {
			return Settle(transform, ground, mode, sinkExtra, maxTilt, maxRise, maxSink, footprint);
		}

		private static bool Settle(Transform t, Collider ground, FitMode mode, float sinkExtra, float maxTilt, float maxRise, float maxSink, Vector2 footprint) {
			if (mode == FitMode.None || ground == null) return true;

			// footprint and bottom in the prop's own (yaw only) frame
			Quaternion yaw = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
			if (!LocalBounds(t, yaw, out Bounds local)) return true;
			Vector2 half = footprint.sqrMagnitude > 0f ? footprint : new Vector2(local.extents.x, local.extents.z) * 0.8f;
			Vector3 middle = new Vector3(local.center.x, 0f, local.center.z);
			float bottom = local.min.y;

			// sample the ground on a 3x3 grid under the footprint
			Vector3[] hits = new Vector3[Grid * Grid];
			int count = 0;
			float top = ground.bounds.max.y + 5f;
			float lowest = float.MaxValue, highest = float.MinValue, centerY = t.position.y;
			for (int i = 0; i < Grid; i++) {
				for (int j = 0; j < Grid; j++) {
					Vector3 offset = middle + new Vector3((i - 1) * half.x, 0f, (j - 1) * half.y);
					Vector3 p = t.position + yaw * offset;
					if (!ground.Raycast(new Ray(new Vector3(p.x, top, p.z), Vector3.down), out RaycastHit hit, ground.bounds.size.y + 20f)) continue;
					hits[count++] = hit.point;
					lowest = Mathf.Min(lowest, hit.point.y);
					highest = Mathf.Max(highest, hit.point.y);
					if (i == 1 && j == 1) centerY = hit.point.y;
				}
			}
			if (count == 0) return true;
			if (maxRise > 0f && highest - lowest > maxRise) return false;

			if (mode == FitMode.Align && count >= 3) {
				// least squares plane y = a*x + b*z + c through the samples (x, z relative to the prop)
				Vector3 normal = FitPlane(hits, count, t.position);
				float tilt = Vector3.Angle(Vector3.up, normal);
				if (tilt > maxTilt) normal = Vector3.Slerp(Vector3.up, normal, maxTilt / tilt);
				t.rotation = Quaternion.FromToRotation(Vector3.up, normal) * yaw;
				// put the prop's base on the plane at its center, then sink any corner that still hovers
				Vector3 up = t.up;
				float sink = 0f;
				for (int k = 0; k < count; k++) {
					// height of the prop's tilted base above this ground sample
					Vector3 rel = hits[k] - t.position;
					float baseY = centerY + (-normal.x * rel.x - normal.z * rel.z) / Mathf.Max(0.2f, normal.y);
					sink = Mathf.Max(sink, baseY - hits[k].y);
				}
				float y = centerY - Mathf.Min(sink, maxSink) - sinkExtra - bottom * up.y;
				t.position = new Vector3(t.position.x, y, t.position.z);
				return true;
			}

			// sink: lowest edge to the lowest ground, but never deeper than maxSink below the center
			float floor = Mathf.Max(lowest, centerY - maxSink);
			t.position = new Vector3(t.position.x, floor - sinkExtra - bottom, t.position.z);
			return true;
		}

		// bounds of the visible meshes in the prop's yaw frame, relative to its pivot
		private static bool LocalBounds(Transform t, Quaternion yaw, out Bounds local) {
			local = new Bounds();
			renderers.Clear();
			t.GetComponentsInChildren(false, renderers);
			Quaternion toLocal = Quaternion.Inverse(yaw);
			bool any = false;
			foreach (Renderer r in renderers) {
				if (!r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
				// mesh renderers: the mesh's own box (tight at any yaw); skinned: the world box
				bool own = r is MeshRenderer;
				Bounds b = own ? r.localBounds : r.bounds;
				// the eight corners of the box, into the yaw frame
				for (int c = 0; c < 8; c++) {
					Vector3 corner = b.center + Vector3.Scale(b.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
					if (own) corner = r.transform.TransformPoint(corner);
					Vector3 p = toLocal * (corner - t.position);
					if (!any) { local = new Bounds(p, Vector3.zero); any = true; }
					else local.Encapsulate(p);
				}
			}
			return any;
		}

		private static Vector3 FitPlane(Vector3[] pts, int count, Vector3 origin) {
			// normal equations for y = a x + b z + c
			float sxx = 0, sxz = 0, szz = 0, sx = 0, sz = 0, sxy = 0, szy = 0, sy = 0;
			for (int k = 0; k < count; k++) {
				Vector3 p = pts[k] - origin;
				sxx += p.x * p.x; sxz += p.x * p.z; szz += p.z * p.z;
				sx += p.x; sz += p.z; sy += p.y;
				sxy += p.x * p.y; szy += p.z * p.y;
			}
			float n = count;
			// remove the means so c drops out
			float cxx = sxx - sx * sx / n, cxz = sxz - sx * sz / n, czz = szz - sz * sz / n;
			float cxy = sxy - sx * sy / n, czy = szy - sz * sy / n;
			float det = cxx * czz - cxz * cxz;
			if (Mathf.Abs(det) < 1e-5f) return Vector3.up;
			float a = (cxy * czz - czy * cxz) / det;
			float b = (czy * cxx - cxy * cxz) / det;
			return new Vector3(-a, 1f, -b).normalized;
		}
	}
}
