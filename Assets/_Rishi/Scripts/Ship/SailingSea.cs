using System.Collections;
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// The sea the ship sails on. The baked one it came with only knows the scene's own islands, so this builds the ship
	// a NavMesh of its own at runtime: the whole looping ocean, minus every generated island's ground that comes up
	// shallower than the ship's draft, kept a half ship-length clear so the bow never runs aground. It has its own
	// ship-sized agent type, so the island creatures (agent type 0) never see it. Once it's built the ship moves over
	// to it and the old surface is switched off (that only unloads its data). Islands that arrive later with unlocks
	// are carved in by a rebuild. With no ship set it does nothing.
	public class SailingSea : MonoBehaviour {

		// built-in NavMesh areas
		const int Walkable = 0;
		const int NotWalkable = 1;

		public static SailingSea Active { get; private set; }

		[Tooltip("The ship's NavMeshAgent. Empty = no ship here, and this does nothing.")]
		[SerializeField] NavMeshAgent ship;
		[Tooltip("The baked sea the ship sailed before, switched off once this one is built. Optional.")]
		[SerializeField] NavMeshSurface replaces;
		[Tooltip("How far the ship's centre keeps from shallow water: about half its length, so it can turn anywhere.")]
		[SerializeField] float radius = 30f;
		[SerializeField] float height = 40f;
		[Tooltip("Water shallower than this counts as land.")]
		[SerializeField] float draft = 2.5f;
		[Tooltip("Pockets of sea smaller than this (m²) are dropped.")]
		[SerializeField] float minRegionArea = 2500f;
		[Tooltip("Sea past the edge of the loop, so the ship crosses the edge (and wraps) before the sea ends.")]
		[SerializeField] float margin = 100f;
		[Tooltip("Islands spawn one per frame: wait this long after the last one before rebuilding.")]
		[SerializeField] float rebuildDelay = 0.3f;

		public NavMeshAgent Ship => ship;
		public bool IsBuilt { get; private set; }
		public int Builds { get; private set; }
		public float LastBuildSeconds { get; private set; }
		// the height of the sea the ship rides on
		public float Surface { get; private set; }
		public int AgentTypeID => settings.agentTypeID;
		public NavMeshQueryFilter Filter => new NavMeshQueryFilter { agentTypeID = settings.agentTypeID, areaMask = NavMesh.AllAreas };

		// raised after every build; the first one is when the ship moves over
		public event System.Action Built;

		private readonly List<NavMeshBuildSource> sources = new List<NavMeshBuildSource>();
		private WorldGenerator world;
		private NavMeshBuildSettings settings;
		private bool hasSettings;
		private NavMeshData data;
		private NavMeshDataInstance instance;
		private AsyncOperation building;
		private float startedAt;
		private float rebuildAt = -1f;

		// 8 voxels per radius, as Unity recommends
		private float VoxelSize => radius / 8f;

		void OnEnable() {
			Active = this;
		}

		IEnumerator Start() {
			if (ship == null) yield break;
			while (WorldGenerator.Instance == null || !WorldGenerator.Instance.Ready) yield return null;
			world = WorldGenerator.Instance;
			world.IslandSpawned += HandleIslandSpawned;
			// the sea sits where the ship already floats, so moving over doesn't bob it up or down
			Surface = ship.isOnNavMesh ? ship.nextPosition.y : WaterLevel.Y;
			settings = NavMesh.CreateSettings();
			hasSettings = true;
			data = new NavMeshData(settings.agentTypeID);
			StartBuild();
			foreach (string problem in settings.ValidationReport(Area())) Debug.LogWarning("[SailingSea] " + problem, this);
		}

		void Update() {
			if (building != null) {
				if (!building.isDone) return;
				building = null;
				LastBuildSeconds = Time.realtimeSinceStartup - startedAt;
				Builds++;
				if (!IsBuilt) MoveShipOver();
				Built?.Invoke();
			}
			// unscaled: the game can start paused
			if (rebuildAt >= 0f && Time.unscaledTime >= rebuildAt) {
				rebuildAt = -1f;
				StartBuild();
			}
		}

		void OnDestroy() {
			if (world != null) world.IslandSpawned -= HandleIslandSpawned;
			if (instance.valid) instance.Remove();
			if (hasSettings) NavMesh.RemoveSettings(settings.agentTypeID);
			if (Active == this) Active = null;
		}

		// rebuild as soon as any build in progress is done
		public void Rebuild() {
			if (hasSettings) rebuildAt = Time.unscaledTime;
		}

		private void HandleIslandSpawned(IslandRoot island) {
			rebuildAt = Time.unscaledTime + rebuildDelay;
		}

		private void StartBuild() {
			settings.agentRadius = radius;
			settings.agentHeight = height;
			// next to no step or slope: only the flat sea is sailable
			settings.agentClimb = 0.1f;
			settings.agentSlope = 5f;
			settings.overrideVoxelSize = true;
			settings.voxelSize = VoxelSize;
			settings.minRegionArea = minRegionArea;
			Bounds area = Area();
			Collect(area);
			startedAt = Time.realtimeSinceStartup;
			building = NavMeshBuilder.UpdateNavMeshDataAsync(data, settings, sources, area);
		}

		// the whole loop plus a margin, from just under the surface to the ship's height above it
		private Bounds Area() {
			Vector2 size = world.WrapSize + 2f * margin * Vector2.one;
			float bottom = Surface - VoxelSize;
			float top = Surface + height;
			return new Bounds(new Vector3(world.Center.x, (bottom + top) * 0.5f, world.Center.z), new Vector3(size.x, top - bottom, size.y));
		}

		private void Collect(Bounds area) {
			sources.Clear();
			// the sea: a slab whose top rounds up to the surface. Its top sits half a voxel layer (a quarter voxel) under
			// it: right on a layer's edge it rounds a whole layer up, and the ship would ride 1.9 m above the water.
			float top = Surface - VoxelSize * 0.25f;
			sources.Add(new NavMeshBuildSource {
				shape = NavMeshBuildSourceShape.Box,
				size = new Vector3(area.size.x, VoxelSize, area.size.z),
				transform = Matrix4x4.Translate(new Vector3(area.center.x, top - VoxelSize * 0.5f, area.center.z)),
				area = Walkable,
			});
			// each island's ground raised by the draft, so wherever it's shallower than that it stands above the sea
			Matrix4x4 lift = Matrix4x4.Translate(Vector3.up * (draft + Surface - WaterLevel.Y));
			foreach (IslandRoot island in world.Islands) {
				if (island == null || !(island.Ground is MeshCollider ground) || ground.sharedMesh == null) continue;
				sources.Add(new NavMeshBuildSource {
					shape = NavMeshBuildSourceShape.Mesh,
					sourceObject = ground.sharedMesh,
					transform = lift * ground.transform.localToWorldMatrix,
					area = NotWalkable,
				});
			}
		}

		private void MoveShipOver() {
			instance = NavMesh.AddNavMeshData(data);
			Vector3 at = ship.transform.position;
			ship.agentTypeID = settings.agentTypeID;
			if (!ship.Warp(at) && NavMesh.SamplePosition(at, out NavMeshHit hit, radius * 4f, Filter)) ship.Warp(hit.position);
			if (!ship.isOnNavMesh) Debug.LogWarning("[SailingSea] the ship isn't on the new sea", ship);
			if (replaces != null) replaces.enabled = false;
			IsBuilt = true;
		}
	}
}
