using UnityEngine;
using UnityEngine.UI;

namespace _Sharyq
{
    public class CatchTimer : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Hook hook;
        [SerializeField] private Image fillImage;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private FadeControl _fade;

        [Header("Colors")]
        [SerializeField] private Color perfectColor = new Color32(0x00, 0xFF, 0x68, 0xFF);
        [SerializeField] private Color failColor = new Color32(0xFF, 0x10, 0x00, 0xFF);

        private FishResource current;

        private void Awake()
        {
            if (fillImage != null)
            {
                fillImage.type = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = (int)Image.OriginHorizontal.Left;
            }

            if (_fade == null) SetVisible(false);
        }

        private void OnEnable()
        {
            if (hook == null) return;
            hook.OnCatchStarted += HandleCatchStarted;
            hook.OnCatchRanked += HandleCatchEnded;
        }

        private void OnDisable()
        {
            if (hook == null) return;
            hook.OnCatchStarted -= HandleCatchStarted;
            hook.OnCatchRanked -= HandleCatchEnded;
        }

        private void HandleCatchStarted(FishResource fish)
        {
            current = fish;
            SetVisible(true);
            Refresh();
        }

        private void HandleCatchEnded(FishResource fish, CatchRank rank, float time)
        {
            current = null;
            SetVisible(false);
        }

        private void Update()
        {
            if (current == null) return;

            if (!current.IsCatching)
            {
                current = null;
                SetVisible(false);
                return;
            }

            Refresh();
        }

        private void Refresh()
        {
            if (fillImage == null || current == null) return;

            float perfect = current.ActivePerfectTime;
            float fail = current.ActiveFailTime;
            float elapsed = current.Elapsed;

            fillImage.fillAmount = fail > 0f ? Mathf.Clamp01(1f - elapsed / fail) : 0f;

            float span = Mathf.Max(0.0001f, fail - perfect);
            float t = Mathf.Clamp01((elapsed - perfect) / span);
            fillImage.color = Color.Lerp(perfectColor, failColor, t);
        }

        private void SetVisible(bool visible)
        {
            if (_fade != null)
            {
                if (visible) _fade.FadeIn();
                else _fade.FadeOut();
                return;
            }

            if (visualRoot != null) visualRoot.SetActive(visible);
            else if (fillImage != null) fillImage.enabled = visible;
        }
    }
}