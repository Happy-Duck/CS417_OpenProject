using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace _Sharyq
{
    [RequireComponent(typeof(LineRenderer))]
    public class RopeBuilder : MonoBehaviour
    {
        [Header("Rod Objects")]
        [SerializeField] private Rigidbody anchor;
        [SerializeField] private Transform anchorPoint;
        public Rigidbody hook;

        [Header("Rope Settings")]
        [SerializeField] private int segments = 8;
        [SerializeField] private float heldLength = 0.5f;
        [SerializeField] private float castLength = 20f;
        [SerializeField] private float segmentMass = 0.08f;
        [SerializeField] private float airDamping = 0.6f;
        [SerializeField] private float airAngularDamping = 4f;
        [SerializeField] private float settledDamping = 6f;
        [SerializeField] private float settledAngularDamping = 15f;
        [SerializeField] private int solverIterations = 20;
        [SerializeField] private float reelInThreshold = 0.3f;
        [SerializeField] private Vector3 heldLocalDirection = new Vector3(0f, -1f, 0.3f);

        [Header("Physics")]
        [SerializeField] private float maxSpeed = 50f;

        [Header("Collision")]
        [SerializeField] private string fishLayerName = "Fish";

        [Header("Water Settle")]
        [SerializeField] private float settleSlack = 1.005f;
        [SerializeField] private float settleSlackExtra = 0.01f;
        [SerializeField] private float shortenSpeed = 25f;
        [SerializeField] private float waterLevelEstimate = -6f;

        private const float HookOffset = 0.05f;

        private Rigidbody[] bodies;
        private ConfigurableJoint[] joints;
        private ConfigurableJoint hookJoint;
        private ConfigurableJoint capJoint;
        private LineRenderer lineRenderer;
        private XRGrabInteractable rodGrab;
        private Hook hookScript;
        private bool isHeld;
        private bool destroyed;
        private float currentLength;
        private Vector3? pendingCast;

        // water settle state
        private bool settled;
        private float waterLevel;
        private float reelLimit;

        public bool IsHeld => isHeld;
        public float HeldLength => heldLength;
        public float CurrentLength => currentLength;
        public Vector3 AnchorPosition => anchorPoint.position;

        private void Awake()
        {
            rodGrab = GetComponentInParent<XRGrabInteractable>();
            hook.TryGetComponent(out hookScript);
        }

        private void OnEnable()
        {
            if (rodGrab != null) rodGrab.selectExited.AddListener(OnRodDropped);
        }

        private void OnDisable()
        {
            if (rodGrab != null) rodGrab.selectExited.RemoveListener(OnRodDropped);
        }

        private void OnDestroy()
        {
            DestroyRope();
        }

        private void OnRodDropped(SelectExitEventArgs args)
        {
            if (hookScript != null) hookScript.DiscardCatch();
        }

        /// <summary>Removes everything this rope owns: joints on the hook, all segments, and the line.</summary>
        public void DestroyRope()
        {
            if (destroyed) return;
            destroyed = true;

            if (hookJoint != null) Destroy(hookJoint);
            if (capJoint != null) Destroy(capJoint);

            if (bodies != null)
            {
                foreach (var b in bodies)
                    if (b != null) Destroy(b.gameObject);
            }

            bodies = null;
            joints = null;

            if (lineRenderer != null) lineRenderer.enabled = false;
        }

        private void Start()
        {
            // Init
            lineRenderer = GetComponent<LineRenderer>();
            bodies = new Rigidbody[segments];
            joints = new ConfigurableJoint[segments];
            reelLimit = castLength;
            float segLen = heldLength / segments;

            Vector3 dir = anchorPoint.TransformDirection(heldLocalDirection).normalized;
            Rigidbody prev = anchor;
            Vector3 pos = anchorPoint.position;

            // Chain Building
            for (int i = 0; i < segments; i++)
            {
                pos += dir * segLen;

                var go = new GameObject($"RopeSeg_{i}");
                go.layer = hook.gameObject.layer;
                go.transform.position = pos;
                go.transform.parent = null;

                var rb = go.AddComponent<Rigidbody>();
                rb.mass = segmentMass;
                rb.solverIterations = solverIterations;
                rb.maxLinearVelocity = maxSpeed;

                var joint = go.AddComponent<ConfigurableJoint>();
                joint.connectedBody = prev;
                joint.autoConfigureConnectedAnchor = false;
                joint.anchor = Vector3.zero;
                joint.connectedAnchor = (i == 0)
                    ? anchor.transform.InverseTransformPoint(anchorPoint.position)
                    : Vector3.zero;

                joint.xMotion = joint.yMotion = joint.zMotion = ConfigurableJointMotion.Limited;
                joint.linearLimit = new SoftJointLimit { limit = segLen };
                joint.angularXMotion = joint.angularYMotion = joint.angularZMotion = ConfigurableJointMotion.Free;
                joint.enablePreprocessing = false;

                joint.projectionMode = JointProjectionMode.PositionAndRotation;
                joint.projectionDistance = 0.01f;
                joint.projectionAngle = 5f;

                // the rod looks infinitely heavy to the rope
                if (i == 0) joint.connectedMassScale = 0f;

                joints[i] = joint;
                bodies[i] = rb;
                prev = rb;
            }

            // place hook
            hook.transform.position = pos + dir * HookOffset;
            hook.linearVelocity = Vector3.zero;
            hook.angularVelocity = Vector3.zero;

            hookJoint = hook.gameObject.AddComponent<ConfigurableJoint>();
            hookJoint.connectedBody = prev;
            hookJoint.xMotion = hookJoint.yMotion = hookJoint.zMotion = ConfigurableJointMotion.Locked;
            hookJoint.angularXMotion = hookJoint.angularYMotion = hookJoint.angularZMotion = ConfigurableJointMotion.Free;
            hookJoint.enablePreprocessing = false;

            // hard cap on total line len
            AddLengthCap();

            // hook wont hit rod
            var hookCols = hook.GetComponentsInChildren<Collider>();
            var rodCols = anchor.GetComponentsInChildren<Collider>();
            foreach (var h in hookCols)
            foreach (var r in rodCols)
                Physics.IgnoreCollision(h, r);

            int fishLayer = LayerMask.NameToLayer(fishLayerName);
            if (fishLayer >= 0)
            {
                Physics.IgnoreLayerCollision(fishLayer, hook.gameObject.layer);
                Physics.IgnoreLayerCollision(fishLayer, anchor.gameObject.layer);
            }

            lineRenderer.positionCount = segments + 2;
            lineRenderer.numCornerVertices = 4;

            hook.maxLinearVelocity = maxSpeed;
            hook.solverIterations = solverIterations;
            hook.interpolation = RigidbodyInterpolation.Interpolate;
            hook.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            SetDamping(airDamping, airAngularDamping);

            // start held
            SetHeld(true);
        }

        // the hook can never be farther than the rope length from the rod tip
        private void AddLengthCap()
        {
            capJoint = hook.gameObject.AddComponent<ConfigurableJoint>();
            capJoint.connectedBody = anchor;
            capJoint.autoConfigureConnectedAnchor = false;
            capJoint.anchor = Vector3.zero;
            capJoint.connectedAnchor = anchor.transform.InverseTransformPoint(anchorPoint.position);

            capJoint.xMotion = capJoint.yMotion = capJoint.zMotion = ConfigurableJointMotion.Limited;
            capJoint.angularXMotion = capJoint.angularYMotion = capJoint.angularZMotion = ConfigurableJointMotion.Free;
            capJoint.enablePreprocessing = false;

            // the rod looks infinitely heavy, so the cap can't drag it
            capJoint.connectedMassScale = 0f;
        }

        private void SetDamping(float linear, float angular)
        {
            foreach (var b in bodies)
            {
                b.linearDamping = linear;
                b.angularDamping = angular;
                b.maxAngularVelocity = 2f;
            }

            hook.linearDamping = linear * 0.5f;
            hook.angularDamping = angular;
        }

        private void SetRopeLength(float length)
        {
            currentLength = length;
            float seg = length / segments;
            foreach (var j in joints)
                j.linearLimit = new SoftJointLimit { limit = seg };

            capJoint.linearLimit = new SoftJointLimit { limit = length + HookOffset, bounciness = 0f };
        }

        private void SetSegmentGravity(bool on)
        {
            foreach (var b in bodies) b.useGravity = on;
        }

        private void FixedUpdate()
        {
            if (bodies == null) return;

            if (isHeld)
            {
                LayoutHeld();
                return;
            }

            // apply the cast velocity at the start of a physics step
            if (pendingCast is Vector3 v)
            {
                for (int i = 0; i < bodies.Length; i++)
                    bodies[i].linearVelocity = v * ((i + 1f) / (bodies.Length + 1f));
                hook.linearVelocity = v;
                pendingCast = null;
            }

            if (settled) UpdateSettled();
        }

        // Called by Hook when it lands in the water
        public void SettleOnWater(float level)
        {
            if (bodies == null) return;
            if (isHeld || settled) return;
            settled = true;
            waterLevel = level;
            SetSegmentGravity(false);
            SetDamping(settledDamping, settledAngularDamping);
        }

        private void UpdateSettled()
        {
            float d = Vector3.Distance(anchorPoint.position, hook.position);
            float target = Mathf.Clamp(d * settleSlack + settleSlackExtra, heldLength, reelLimit);

            // grow instantly shrink smoothly
            float next = target > currentLength
                ? target
                : Mathf.MoveTowards(currentLength, target, shortenSpeed * Time.fixedDeltaTime);

            if (Mathf.Abs(next - currentLength) > 0.001f)
                SetRopeLength(next);

            // keep rope segments from ever sinking below the water surface
            foreach (var b in bodies)
            {
                if (b.position.y >= waterLevel) continue;

                Vector3 p = b.position;
                p.y = waterLevel;
                b.position = p;

                Vector3 vel = b.linearVelocity;
                if (vel.y < 0f)
                {
                    vel.y = 0f;
                    b.linearVelocity = vel;
                }
            }

            foreach (var b in bodies)
            {
                if (b.linearVelocity.sqrMagnitude < 0.01f)
                    b.linearVelocity = Vector3.zero;
                b.angularVelocity = Vector3.zero;
            }
        }

        // fixed length, while held out
        private void LayoutHeld()
        {
            Vector3 dir = anchorPoint.TransformDirection(heldLocalDirection).normalized;
            Vector3 start = anchorPoint.position;
            float segLen = heldLength / segments;

            for (int i = 0; i < bodies.Length; i++)
                bodies[i].position = start + dir * (segLen * (i + 1));

            hook.position = start + dir * (heldLength + HookOffset);
            hook.rotation = Quaternion.LookRotation(dir);
        }

        public void SetHeld(bool held)
        {
            if (bodies == null) return;
            isHeld = held;

            if (held)
            {
                pendingCast = null;
                settled = false;
                SetSegmentGravity(true);
                SetRopeLength(heldLength);
                if (hookScript != null) hookScript.LeaveWater();
            }

            foreach (var b in bodies) ApplyState(b, held);
            ApplyState(hook, held);

            if (held) LayoutHeld();
        }

        private static void ApplyState(Rigidbody rb, bool held)
        {
            if (held)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
            }
            else
            {
                rb.isKinematic = false;
            }
        }

        public void Cast(Vector3 velocity)
        {
            if (bodies == null || !isHeld) return;

            if (hookScript != null) hookScript.DiscardCatch();

            SetHeld(false);
            settled = false;
            reelLimit = castLength;
            SetSegmentGravity(true);
            SetDamping(airDamping, airAngularDamping);

            float g = Mathf.Abs(Physics.gravity.y);
            float h = anchorPoint.position.y - waterLevelEstimate;
            float vy = velocity.y;
            float vh = new Vector3(velocity.x, 0f, velocity.z).magnitude;
            float t = (vy + Mathf.Sqrt(vy * vy + 2f * g * Mathf.Max(h, 0f))) / g;
            float range = vh * t;

            SetRopeLength(Mathf.Clamp(range * 1.2f + 1f, heldLength, castLength));
            pendingCast = velocity;
        }

        public void ReelTo(float length)
        {
            if (bodies == null || isHeld) return;
            length = Mathf.Max(heldLength, length);
            reelLimit = Mathf.Min(length, castLength);
            SetRopeLength(length);
            if (length <= heldLength + reelInThreshold) SetHeld(true);
        }

        //retrieve
        public void ResetToHeld() => SetHeld(true);

        private void LateUpdate()
        {
            if (bodies == null) return;

            lineRenderer.SetPosition(0, anchorPoint.position);
            for (int i = 0; i < bodies.Length; i++)
                lineRenderer.SetPosition(i + 1, bodies[i].transform.position);
            lineRenderer.SetPosition(bodies.Length + 1, hook.transform.position);
        }
    }
}