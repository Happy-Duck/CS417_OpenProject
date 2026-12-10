using TMPro;
using UnityEngine;
using Unity.XR.CoreUtils;

namespace _Sharyq
{
    public class PortalTeleport : MonoBehaviour
    {
        [SerializeField] private Transform teleportPoint;
        [Header("Usage")]
        [SerializeField] private bool limitUses = false;
        [SerializeField] private int limitUsesValue = 3;
        [SerializeField] private GameObject portalDisplay;
        [SerializeField] private TMP_Text text;
        
        private int _uses = 0;
        private Collider _collider;
        private DayNightManager dayNightManager;

        private void Awake()
        {
            _collider = GetComponent<Collider>();
            TextUpdate();
        }

        private void Start()
        {
            dayNightManager = FindAnyObjectByType<DayNightManager>();
            if (dayNightManager)
            {
                dayNightManager.OnDayStarted.AddListener(OnDay);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag("Player"))
            {
                Teleport(other.transform);
            }
        }

        private void Teleport(Transform player)
        {
            var xrOrigin = player.GetComponentInParent<XROrigin>();
            if (!xrOrigin) return;

            var controller = xrOrigin.GetComponent<CharacterController>();
            if (controller) controller.enabled = false;

            xrOrigin.MatchOriginUpCameraForward(teleportPoint.up, teleportPoint.forward);

            var target = teleportPoint.position;
            target.y += xrOrigin.CameraInOriginSpaceHeight;
            xrOrigin.MoveCameraToWorldLocation(target);

            if (controller) controller.enabled = true;

            _uses++;
            if (limitUses && _uses >= limitUsesValue)
            {
                _collider.enabled = false;
                if (portalDisplay) portalDisplay.SetActive(false);
            }
            TextUpdate();
        }

        private void TextUpdate()
        {
            if (text) text.text = $"{_uses}/{limitUsesValue} Uses Left";
        }

        private void OnDay()
        {
            _uses = 0;
            if (_collider) _collider.enabled = true;
            if (portalDisplay) portalDisplay.SetActive(true);
            TextUpdate();
        }
    }
}
