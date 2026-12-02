using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace _Sharyq
{
    [RequireComponent(typeof(Rigidbody))]
    public class Hook : MonoBehaviour
    {
        public FishNavigation Fish;

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform rodTip;
        [SerializeField] private RopeBuilder rope;

        [Header("Water")]
        [SerializeField] private bool inWater;
        [SerializeField] private float waterLevel = -6f;

        [Header("Distance From Player")]
        [SerializeField] private bool useFixedDistance = false;
        [SerializeField] private float fixedDistance = 6f;

        [Header("Rod Steering")]
        [SerializeField, Range(0f, 1f)] private float steerStrength = 0.4f;
        [SerializeField] private float maxSteerAngle = 20f;
        [SerializeField] private float steerSmoothing = 6f;

        private Rigidbody rb;
        private BaitInteractor interactor;
        private float lockedDistance;

        private float baseYaw;
        private float referenceRodYaw;
        private float steerOffset;

        public bool CanFishAttach = false;

        private Transform Player => player != null
            ? player
            : (Camera.main != null ? Camera.main.transform : null);

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            interactor = GetComponent<BaitInteractor>();
            interactor.selectEntered.AddListener(AttachFish);
            interactor.selectEntered.AddListener(AttachBait);
        }

        private void FixedUpdate()
        {
            if (!inWater)
            {
                if (rb.position.y <= waterLevel)
                    EnterWater();
                return;
            }

            LockToSurface();
        }

        private void EnterWater()
        {
            inWater = true;

            Transform p = Player;
            if (p != null)
            {
                Vector3 flat = Flat(rb.position - p.position);
                lockedDistance = useFixedDistance ? fixedDistance : flat.magnitude;
                baseYaw = flat.sqrMagnitude > 0.0001f
                    ? YawOf(flat)
                    : YawOf(SafeForward(p));
            }

            referenceRodYaw = TryGetRodYaw(out float rodYaw) ? rodYaw : 0f;
            steerOffset = 0f;

            rb.useGravity = false;
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        public void LeaveWater()
        {
            inWater = false;
            CanFishAttach = false;
            rb.useGravity = true;
        }

        private void LockToSurface()
        {
            Transform p = Player;
            if (p == null) return;

            // lets reeling shorten the distance
            if (rope != null)
                lockedDistance = Mathf.Min(lockedDistance, rope.CurrentLength);

            // steering
            if (TryGetRodYaw(out float rodYaw))
            {
                float delta = Mathf.DeltaAngle(referenceRodYaw, rodYaw);
                float target = Mathf.Clamp(delta * steerStrength, -maxSteerAngle, maxSteerAngle);
                float t = 1f - Mathf.Exp(-steerSmoothing * Time.fixedDeltaTime);
                steerOffset = Mathf.Lerp(steerOffset, target, t);
            }

            float yawRad = (baseYaw + steerOffset) * Mathf.Deg2Rad;
            Vector3 bearing = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));

            // distance from the player never changes
            Vector3 pos = p.position + bearing * lockedDistance;
            pos.y = waterLevel;

            rb.position = pos;
            if (!rb.isKinematic)
                rb.linearVelocity = Vector3.zero;
        }

        // Rod heading on the horizontal plane. Returns false if the rod points almost straight up/down.
        private bool TryGetRodYaw(out float yaw)
        {
            yaw = 0f;
            if (rodTip == null) return false;

            Vector3 f = Flat(rodTip.forward);
            if (f.sqrMagnitude < 0.0001f) return false;

            yaw = YawOf(f);
            return true;
        }

        private static float YawOf(Vector3 flat) => Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 SafeForward(Transform t)
        {
            Vector3 f = Flat(t.forward);
            return f.sqrMagnitude > 0.0001f ? f.normalized : Vector3.forward;
        }

        private void AttachFish(SelectEnterEventArgs args)
        {
            var fishObj = args.interactableObject.transform;
            if (fishObj.GetComponent<FishResource>() && CanFishAttach)
                Fish = fishObj.GetComponent<FishNavigation>();
        }

        private void AttachBait(SelectEnterEventArgs args)
        {
            var baitObj = args.interactableObject.transform;
            if (baitObj.GetComponent<Bait>() && !CanFishAttach)
            {
                CanFishAttach = true;
                Destroy(baitObj);
            }
            else
            {
                interactor.interactionManager.SelectExit(
                    interactor,
                    args.interactableObject
                );
            }

        }
    }
}