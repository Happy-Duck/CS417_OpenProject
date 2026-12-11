using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dylan;
using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// Dylan's ports, moved onto generated islands. Once the ship's own sea is built, each port goes to one of the
	// islands nearest the start: its berth, and the discovery trigger around it, onto that sea straight off the island's
	// dock point (where the ship can sail up to it), and its pier out from the beach toward the berth, beside the rowboat.
	// The map reads where the ports are, so their icons come along. With no ports set it does nothing.
	public class IslandPorts : MonoBehaviour {

		[Tooltip("Dylan's ports, nearest island first. Empty = this does nothing.")]
		[SerializeField] List<PortDiscovery> ports = new List<PortDiscovery>();
		[Tooltip("Show each port's pier. Its map icon shows either way.")]
		[SerializeField] bool showPiers = true;
		[Tooltip("How high the pier's deck stands over the sea.")]
		[SerializeField] float deckHeight = 1.5f;
		[Tooltip("How far the pier's posts stand above its deck (Dylan's dock platforms: 2.4 m).")]
		[SerializeField] float postHeight = 2.4f;
		[Tooltip("How far to the side of the rowboat the pier runs, so the boat and an incoming ship stay clear of it.")]
		[SerializeField] float pierOffset = 20f;
		[Tooltip("How far the pier's shore end reaches into the beach.")]
		[SerializeField] float pierOverlap = 3f;
		[Tooltip("How far out from the dock point to look for sea the ship can reach.")]
		[SerializeField] float berthReach = 300f;

		private readonly Dictionary<PortDiscovery, IslandRoot> placed = new Dictionary<PortDiscovery, IslandRoot>();
		private SailingSea sea;

		public event System.Action PlacementUpdated;

		public bool HasPort(IslandRoot island) => placed.ContainsValue(island);

		public bool TryPlacePort(PortDiscovery port, IslandRoot island) {
			if (!PlaceBerth(port, island)) return false;
			PlacePier(port, island);
			placed[port] = island;
			return true;
		}

		IEnumerator Start() {
			if (ports.Count == 0) yield break;
			while (SailingSea.Active == null || !SailingSea.Active.IsBuilt) yield return null;
			sea = SailingSea.Active;
			PlaceAll();
			sea.Built += HandleBuilt;
		}

		void OnDestroy() {
			if (sea != null) sea.Built -= HandleBuilt;
		}

		private void PlaceAll() {
			WorldGenerator world = WorldGenerator.Instance;
			List<IslandRoot> nearest = world.Islands.Where(i => i != null)
				.OrderBy(i => world.WrapDelta(world.Center, i.Center).magnitude).ToList();
			for (int i = 0; i < ports.Count; i++) {
				PortDiscovery port = ports[i];
				if (port == null) continue;
				if (i >= nearest.Count || !TryPlacePort(port, nearest[i])) {
					// hidden, so nothing (the map, the return-to-port autopilot) sends the ship to its authored spot
					Debug.LogWarning("[IslandPorts] no island for " + port.name + ", it's hidden", port);
					port.gameObject.SetActive(false);
					continue;
				}
			}
			PlacementUpdated?.Invoke();
			Physics.SyncTransforms();
		}

		// an unlock carved more islands in: move any berth they cut off from the ship
		private void HandleBuilt() {
			foreach (KeyValuePair<PortDiscovery, IslandRoot> pair in placed) {
				if (pair.Key == null || Reachable(pair.Key.Berth.position)) continue;
				// the pier moved with the port: lay it out again
				if (PlaceBerth(pair.Key, pair.Value)) PlacePier(pair.Key, pair.Value);
			}
			PlacementUpdated?.Invoke();
			Physics.SyncTransforms();
		}

		// the first sea the ship can reach, coming out from the dock point
		private bool PlaceBerth(PortDiscovery port, IslandRoot island) {
			Vector3 outward = Flat(island.DockPoint - Beach(island));
			for (float d = 0f; d <= berthReach; d += 5f) {
				Vector3 p = island.DockPoint + outward * d;
				p.y = sea.Surface;
				if (!NavMesh.SamplePosition(p, out NavMeshHit hit, 10f, sea.Filter) || !Reachable(hit.position)) continue;
				// the whole port moves: its trigger is centred on its berth
				port.transform.position += hit.position - port.Berth.position;
				return true;
			}
			return false;
		}

		private bool Reachable(Vector3 point) {
			NavMeshAgent ship = sea.Ship;
			if (ship == null || !ship.isOnNavMesh) return NavMesh.SamplePosition(point, out _, 1f, sea.Filter);
			NavMeshPath path = new NavMeshPath();
			return NavMesh.CalculatePath(ship.nextPosition, point, sea.Filter, path) && path.status == NavMeshPathStatus.PathComplete;
		}

		// level, its deck over the sea, from where the shore comes up to the deck out toward the berth
		private void PlacePier(PortDiscovery port, IslandRoot island) {
			Transform dock = port.transform.Find("Dock");
			if (dock == null) return;
			Transform pier = dock.Find("Dock Structure");
			Transform icon = dock.Find("Map Icon");
			Quaternion iconRotation = icon != null ? icon.rotation : Quaternion.identity;
			Bounds size = new Bounds();
			if (pier != null) {
				pier.gameObject.SetActive(showPiers);
				pier.localRotation = Quaternion.identity;
				size = LocalBounds(dock, pier);
			}

			Vector3 beach = Beach(island);
			Vector3 forward = Flat(port.Berth.position - beach);
			Vector3 side = Vector3.Cross(Vector3.up, forward);
			float reach = Vector3.Dot(port.Berth.position - beach, forward);
			float deck = island.SeaLevel + deckHeight;
			// to one side of the rowboat, where the shore comes up to the deck most nearly level with the boat
			// (closer in only if neither side has a shore there)
			Vector3 land = beach + side * pierOffset;
			float best = float.MaxValue;
			foreach (float k in new[] { 1f, 0.6f }) {
				foreach (float s in new[] { k, -k }) {
					Vector3 line = beach + side * (s * pierOffset);
					if (Shore(line, forward, reach, deck, out float t) && Mathf.Abs(t) < best) {
						best = Mathf.Abs(t);
						land = line + forward * t;
					}
				}
				if (best < float.MaxValue) break;
			}
			Vector3 shoreEnd = land - forward * pierOverlap;
			dock.rotation = Quaternion.LookRotation(forward, Vector3.up);
			dock.position = new Vector3(shoreEnd.x, deck + postHeight - size.max.y, shoreEnd.z) - forward * size.min.z;
			if (icon != null) icon.rotation = iconRotation;
		}

		// coming in along the line from the berth's distance, how far out the first ground up to the deck is
		private static bool Shore(Vector3 line, Vector3 forward, float reach, float deck, out float t) {
			for (t = reach; t >= -100f; t -= 1f) {
				if (IslandRoot.SeabedAt(line + forward * t, out float ground) && ground >= deck - 0.5f) return true;
			}
			return false;
		}

		// where you come ashore: the rowboat on the beach, else the landing
		private static Vector3 Beach(IslandRoot island) {
			Transform landing = island.Landing;
			Transform boat = landing != null ? landing.Find("Rowboat") : null;
			if (boat != null) return boat.position;
			return landing != null ? landing.position : island.Center;
		}

		// the pier's meshes, in the dock's own space
		private static Bounds LocalBounds(Transform dock, Transform pier) {
			Bounds b = new Bounds();
			bool any = false;
			foreach (MeshFilter mf in pier.GetComponentsInChildren<MeshFilter>(true)) {
				if (mf.sharedMesh == null) continue;
				Matrix4x4 m = dock.worldToLocalMatrix * mf.transform.localToWorldMatrix;
				Bounds mb = mf.sharedMesh.bounds;
				for (int c = 0; c < 8; c++) {
					Vector3 corner = mb.center + Vector3.Scale(mb.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
					Vector3 p = m.MultiplyPoint3x4(corner);
					if (any) b.Encapsulate(p);
					else b = new Bounds(p, Vector3.zero);
					any = true;
				}
			}
			return b;
		}

		private static Vector3 Flat(Vector3 v) {
			v.y = 0f;
			return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
		}
	}
}
