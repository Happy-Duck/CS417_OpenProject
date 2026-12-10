using TMPro;
using UnityEngine;

namespace _Sharyq
{
    public class CatchNotif : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _text;
        [SerializeField]
        private FadeInOnEvent _fade;
        [Tooltip("Hook to listen to. If empty, the first Hook in the scene is used.")]
        [SerializeField]
        private Hook _hook;

        private void Awake()
        {
            if (_fade == null) _fade = GetComponent<FadeInOnEvent>();
        }

        private void OnEnable()
        {
            if (_hook == null) _hook = FindFirstObjectByType<Hook>();

            if (_hook == null)
            {
                Debug.LogWarning($"{nameof(CatchNotif)} on {name} could not find a Hook.", this);
                return;
            }

            _hook.OnCatchRanked += OnCatch;
        }

        private void OnDisable()
        {
            if (_hook != null)
                _hook.OnCatchRanked -= OnCatch;
        }

        private void OnCatch(FishResource fish, CatchRank c, float time)
        {
            string label;
            switch (c)
            {
                case CatchRank.Perfect:
                    label = "PERFECT";
                    break;
                case CatchRank.Good:
                    label = "OKAY";
                    break;
                default:
                    label = "FAILED";
                    break;
            }


            _fade.Enqueue(() => _text.text = label);
        }
    }
}