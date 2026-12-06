using UnityEngine;
using TMPro;

namespace _Sharyq {
    public class LevelDisplay : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text text;

        private void Awake()
        {
            text.enabled = false;
        }

        public void UpdateText(int level)
        {
            if (!text.enabled) text.enabled = true;
            text.text = "Level " + level;
        }
    }
}
