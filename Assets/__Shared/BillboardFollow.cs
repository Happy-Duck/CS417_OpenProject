using UnityEngine;

namespace Shared
{
    public class BillboardFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Position relative to camera")]
        [SerializeField] private Vector3 offset = new Vector3(0f, -0.15f, 1.5f);

        [SerializeField] private float smoothSpeed = 10f;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void LateUpdate()
        {
            // Find the camera if it wasn't available when the popup spawned.
            if (target == null && Camera.main != null)
                target = Camera.main.transform;

            if (target == null)
                return;

            Vector3 targetPosition = target.TransformPoint(offset);

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                smoothSpeed * Time.unscaledDeltaTime
            );

            // Face the camera.
            transform.rotation = Quaternion.LookRotation(
                target.position - transform.position
            );
        }
    }
}