using UnityEngine;

namespace _Sharyq
{
    public class CatchNotif : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _text;

        public void OnCatch(FishResource fish, CatchRank catch, float time)
        {
            switch (catch)
            {
                case CatchRank.Perfect:
                    _text.text = "PERFECT";
                    break;
                case CatchRank.Good:
                    _text.text = "OKAY";
                    break;
                default:
                    _text.text = "FAILED";
                    break;
            }
        }
    }
}


