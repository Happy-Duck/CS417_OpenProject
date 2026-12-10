using UnityEngine;
using UnityEngine.AI;

namespace Rishi {
	// A NavMesh obstacle that follows the player's head, so villagers and animals steer around the player.
	// Not carving: a moving carver keeps re-cutting the NavMesh (and would cut the ship's ocean NavMesh too).
	[RequireComponent(typeof(NavMeshObstacle))]
	public class PlayerNavObstacle : MonoBehaviour {

		[SerializeField] float headHeight = 1.6f;

		private Transform head;

		void Awake() {
			NavMeshObstacle obstacle = GetComponent<NavMeshObstacle>();
			obstacle.shape = NavMeshObstacleShape.Capsule;
			obstacle.radius = 0.35f;
			obstacle.height = 1.8f;
			obstacle.center = new Vector3(0f, 0.9f, 0f);
			obstacle.carving = false;
		}

		void LateUpdate() {
			if (head == null) {
				if (Camera.main == null) return;
				head = Camera.main.transform;
			}
			transform.position = head.position - Vector3.up * headHeight;
		}
	}
}
