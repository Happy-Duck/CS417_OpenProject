using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Shared;
using Random = UnityEngine.Random;

namespace _Sharyq
{
    [RequireComponent(typeof(Rigidbody))]
    public class Hook : MonoBehaviour
    {
        public FishNavigation Fish;

        /// <summary>Fired when a ranked fish is landed: (fish, rank, seconds taken)</summary>
        public event Action<FishResource, CatchRank, float> OnCatchRanked;

        public event Action<FishResource> OnCatchStarted;

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private Transform rodTip;
        [SerializeField] private RopeBuilder rope;
        [SerializeField] private RodStats rodStats;
        [Header("Alternate Rod")]
        [SerializeField] private RopeBuilder altRope;
        [SerializeField] private RodStats altRodStats;
        [SerializeField] private Transform altRodTip;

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

        [Header("Reel")]
        [SerializeField] private float landDistance = 0.5f;

        [Header("Effects")]
        [SerializeField] private ParticleSystem splashPrefab;
        [SerializeField] private ParticleSystem bitePrefab;

        [Header("Audio")]
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private AudioSource uiSource;
        [SerializeField] private AudioClip splashClip;
        [SerializeField] private AudioClip baitAttachClip;
        [SerializeField] private AudioClip biteClip;
        [SerializeField] private AudioClip successClip;
        [SerializeField] private AudioClip failClip;

        private Rigidbody rb;
        private BaitInteractor interactor;
        private GameObject baitInHook;
        private FishResource catchResource;
        private GameObject landedFish;
        private float lockedDistance;

        private float baseYaw;
        private float referenceRodYaw;
        private float steerOffset;
        private AchievementsManager am;

        //achievements
        private bool firstCatch = true;
        private bool firstPerfectCatch = true;
        private bool firstSecretCatch = true;

        public bool CanFishAttach => baitInHook != null && inWater;

        private Transform Player => player != null
            ? player
            : (Camera.main != null ? Camera.main.transform : null);

        private void Awake()
        {
            am = AchievementsManager.Instance;
            rb = GetComponent<Rigidbody>();
            if (sfxSource == null) sfxSource = GetComponent<AudioSource>();
            if (rodStats == null && rodTip != null) rodStats = rodTip.GetComponentInParent<RodStats>();
            interactor = GetComponent<BaitInteractor>();
            interactor.selectEntered.AddListener(OnSelectEntered);
            interactor.selectExited.AddListener(OnSelectExited);
        }

        private void OnDestroy()
        {
            if (interactor == null) return;
            interactor.selectEntered.RemoveListener(OnSelectEntered);
            interactor.selectExited.RemoveListener(OnSelectExited);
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

        public void SetNewRod()
        {
            if (altRope == null && altRodTip == null && altRodStats == null) return;

            if (inWater)
            {
                baseYaw += steerOffset;
                steerOffset = 0f;
            }

            (rope, altRope) = (altRope, rope);
            (rodTip, altRodTip) = (altRodTip, rodTip);
            (rodStats, altRodStats) = (altRodStats, rodStats);

            if (rodStats == null && rodTip != null)
                rodStats = rodTip.GetComponentInParent<RodStats>();

            referenceRodYaw = TryGetRodYaw(out float rodYaw) ? rodYaw : 0f;

            if (inWater && rope != null)
            {
                float h = Mathf.Max(0f, rope.AnchorPosition.y - waterLevel);
                float len = rope.CurrentLength;
                float maxHoriz = Mathf.Sqrt(Mathf.Max(0f, len * len - h * h));
                lockedDistance = Mathf.Min(lockedDistance, maxHoriz);
            }
        }

        private void PlaySfx(AudioClip clip, float pitchVariance = 0.08f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = 1f + Random.Range(-pitchVariance, pitchVariance);
            sfxSource.PlayOneShot(clip);
        }

        private void SpawnSplash()
        {
            SpawnEffect(splashPrefab, new Vector3(rb.position.x, waterLevel, rb.position.z));
        }

        private void SpawnEffect(ParticleSystem prefab, Vector3 pos)
        {
            if (prefab == null) return;

            ParticleSystem fx = Instantiate(prefab, pos, Quaternion.identity);
            fx.Play();

            var main = fx.main;
            Destroy(fx.gameObject, main.duration + main.startLifetime.constantMax);
        }

        private void PlayStinger(AudioClip clip)
        {
            AudioSource src = uiSource != null ? uiSource : sfxSource;
            if (clip == null || src == null) return;
            src.pitch = 1f;
            src.PlayOneShot(clip);
        }

        private void EnterWater()
        {
            inWater = true;
            PlaySfx(splashClip);
            SpawnSplash();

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
            rb.isKinematic = true;
        }

        public void LeaveWater()
        {
            inWater = false;
            rb.useGravity = true;

            if (Fish != null)
            {
                bool failed = false;
                GameObject failedFish = null;

                if (catchResource != null)
                {
                    CatchRank rank = catchResource.EndCatch();
                    Debug.Log($"{catchResource.GetResource()}: {rank} in {catchResource.LastCatchTime:F1}s");

                    OnCatchRanked?.Invoke(catchResource, rank, catchResource.LastCatchTime);

                    if (rank == CatchRank.Failure)
                    {
                        failed = true;
                        failedFish = catchResource.gameObject;
                    }
                    else if (rank == CatchRank.Perfect && firstPerfectCatch)
                    {
                        firstPerfectCatch = false;
                        am.CompleteAchievement("Bass Pro Shop");
                    }

                    if (firstSecretCatch && rank != CatchRank.Failure && catchResource.GetResource() == "Secret")
                    {
                        firstSecretCatch = false;
                        am.CompleteAchievement("Thats not a fish?");
                    }
                }

                if (failed)
                {
                    PlayStinger(failClip);
                    Destroy(failedFish);
                }
                else
                {
                    PlayStinger(successClip);
                    landedFish = Fish.gameObject;
                    Fish.OnCaught();
                    if (firstCatch)
                    {
                        firstCatch = false;
                        am.CompleteAchievement("Every good game has a fishing minigame");
                    }
                        
                }

                Fish = null;
            }

            catchResource = null;
        }

        public void DiscardCatch()
        {
            if (Fish != null)
            {
                GameObject fishObj = Fish.gameObject;

                if (catchResource != null)
                {
                    catchResource.EndCatch();
                    OnCatchRanked?.Invoke(catchResource, CatchRank.Failure, catchResource.LastCatchTime);
                    PlayStinger(failClip);
                    fishObj = catchResource.gameObject;
                }

                Destroy(fishObj);
                Fish = null;
                catchResource = null;
            }

            if (landedFish != null && landedFish.transform.IsChildOf(transform))
                Destroy(landedFish);

            landedFish = null;
        }

        private void LockToSurface()
        {
            Transform p = Player;
            if (p == null) return;

            if (rope != null)
            {
                float h = Mathf.Max(0f, rope.AnchorPosition.y - waterLevel);
                float len = rope.CurrentLength;
                float maxHoriz = Mathf.Sqrt(Mathf.Max(0f, len * len - h * h));

                if (maxHoriz <= landDistance)
                {
                    rope.ResetToHeld();
                    return;
                }

                lockedDistance = Mathf.Min(lockedDistance, maxHoriz);
            }

            if (TryGetRodYaw(out float rodYaw))
            {
                float delta = Mathf.DeltaAngle(referenceRodYaw, rodYaw);
                float target = Mathf.Clamp(delta * steerStrength, -maxSteerAngle, maxSteerAngle);
                float t = 1f - Mathf.Exp(-steerSmoothing * Time.fixedDeltaTime);
                steerOffset = Mathf.Lerp(steerOffset, target, t);
            }

            float yawRad = (baseYaw + steerOffset) * Mathf.Deg2Rad;
            Vector3 bearing = new Vector3(Mathf.Sin(yawRad), 0f, Mathf.Cos(yawRad));

            Vector3 pos = p.position + bearing * lockedDistance;
            pos.y = waterLevel;

            rb.MovePosition(pos);

            if (rope != null)
            {
                Vector3 toRod = rope.AnchorPosition - pos;
                if (toRod.sqrMagnitude > 0.0001f)
                    rb.MoveRotation(Quaternion.LookRotation(toRod));
            }
        }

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

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            Transform t = args.interactableObject.transform;
            if (t.GetComponent<Bait>() != null)
            {
                baitInHook = t.gameObject;
                PlaySfx(baitAttachClip);
            }
            else
                interactor.interactionManager.SelectExit(interactor, args.interactableObject);
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            if (args.interactableObject.transform.gameObject == baitInHook)
                baitInHook = null;
        }

        public bool TryBite(FishNavigation fish)
        {
            if (!CanFishAttach || Fish != null) return false;

            ConsumeBait();
            Fish = fish;
            fish.OnHooked(transform);
            PlaySfx(biteClip, 0f);
            SpawnEffect(bitePrefab, new Vector3(rb.position.x, waterLevel, rb.position.z));

            // Only ranked fish get a timer, everything else is caught unranked
            catchResource = fish.GetComponentInParent<FishResource>();
            if (catchResource != null && catchResource.IsRanked)
            {
                float perfectScale = rodStats != null ? rodStats.PerfectTimeScale : 1f;
                float failScale = rodStats != null ? rodStats.FailTimeScale : 1f;
                catchResource.BeginCatch(perfectScale, failScale);
                OnCatchStarted?.Invoke(catchResource);
            }
            else
            {
                catchResource = null;
            }

            return true;
        }

        private void ConsumeBait()
        {
            GameObject bait = baitInHook;
            baitInHook = null;
            if (bait == null) return;

            if (bait.TryGetComponent(out IXRSelectInteractable selectable) && interactor.IsSelecting(selectable))
                interactor.interactionManager.SelectExit(interactor, selectable);

            Destroy(bait);
        }
    }
}