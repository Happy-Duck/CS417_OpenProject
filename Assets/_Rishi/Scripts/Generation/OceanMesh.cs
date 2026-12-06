using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rishi {
	// Builds the ocean mesh: a fine square grid in the middle (where the waves are) and a few rings of
	// ever-larger flat quads out to the horizon. The waves are faded to zero before the coarse rings
	// start, so there are no cracks between the two.
	public static class OceanMesh {

		public static Mesh Build(float cell, float inner, float outer) {
			List<Vector3> verts = new List<Vector3>();
			List<int> tris = new List<int>();

			// fine grid
			int n = Mathf.CeilToInt(inner * 2f / cell);
			float start = -n * cell / 2f;
			for (int z = 0; z <= n; z++) {
				for (int x = 0; x <= n; x++) verts.Add(new Vector3(start + x * cell, 0f, start + z * cell));
			}
			for (int z = 0; z < n; z++) {
				for (int x = 0; x < n; x++) {
					int i = z * (n + 1) + x;
					// alternate the diagonal so the facets look less regular
					if ((x + z) % 2 == 0) {
						tris.Add(i); tris.Add(i + n + 1); tris.Add(i + 1);
						tris.Add(i + 1); tris.Add(i + n + 1); tris.Add(i + n + 2);
					} else {
						tris.Add(i); tris.Add(i + n + 2); tris.Add(i + 1);
						tris.Add(i); tris.Add(i + n + 1); tris.Add(i + n + 2);
					}
				}
			}

			// flat skirt: square rings, each about 3x wider than the last, out to the horizon
			float half = n * cell / 2f;
			float ring = half;
			while (ring < outer) {
				float next = Mathf.Min(outer, ring * 3f);
				AddRing(verts, tris, ring, next);
				ring = next;
			}

			Mesh mesh = new Mesh();
			mesh.name = "Ocean";
			mesh.indexFormat = IndexFormat.UInt32;
			mesh.SetVertices(verts);
			mesh.SetTriangles(tris, 0);
			mesh.RecalculateNormals();
			// the shader moves vertices; keep it from being culled
			mesh.bounds = new Bounds(Vector3.zero, new Vector3(outer * 2f, 20f, outer * 2f));
			return mesh;
		}

		// a square ring between two half-sizes, as 8 quads (4 sides + 4 corners)
		private static void AddRing(List<Vector3> verts, List<int> tris, float a, float b) {
			float[] xs = { -b, -a, a, b };
			int baseIndex = verts.Count;
			for (int z = 0; z < 4; z++) {
				for (int x = 0; x < 4; x++) verts.Add(new Vector3(xs[x], 0f, xs[z]));
			}
			for (int z = 0; z < 3; z++) {
				for (int x = 0; x < 3; x++) {
					if (x == 1 && z == 1) continue; // the hole in the middle
					int i = baseIndex + z * 4 + x;
					tris.Add(i); tris.Add(i + 4); tris.Add(i + 1);
					tris.Add(i + 1); tris.Add(i + 4); tris.Add(i + 5);
				}
			}
		}
	}
}
