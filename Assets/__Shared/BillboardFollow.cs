using UnityEngine;

namespace Shared
{
    public class BillboardFollow : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Position relative to camera")]
        [SerializeField] private Vector3 offset = new Vector3(0f, -0.15f, 1.5f);

        [SerializeField] private float smoothSpeed = 10f;

        private const float MinSqrDistance = 0.0001f;

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
            SnapToTarget();
        }

        private void OnEnable()
        {
            SnapToTarget();
        }

        private bool EnsureTarget()
        {
            if (target == null && Camera.main != null)
                target = Camera.main.transform;

            return target != null;
        }

        private void SnapToTarget()
        {
            if (!EnsureTarget()) return;

            transform.position = target.TransformPoint(offset);
            FaceTarget();
        }

        private void FaceTarget()
        {
            Vector3 toTarget = target.position - transform.position;

            if (toTarget.sqrMagnitude < MinSqrDistance)
                return;

            transform.rotation = Quaternion.LookRotation(toTarget);
        }

        private void LateUpdate()
        {
            if (!EnsureTarget())
                return;

            Vector3 targetPosition = target.TransformPoint(offset);

            transform.position = Vector3.Lerp(
                transform.position,
                targetPosition,
                smoothSpeed * Time.unscaledDeltaTime
            );

            FaceTarget();
        }
    }
}