using UnityEngine;
using TMPro;

namespace _Sharyq {
    public class LevelDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text text;
        [SerializeField] private AudioClip levelUpSound;

        private void Awake()
        {
            text.enabled = false;
        }

        public void UpdateText(int level)
        {
            if (!text.enabled) text.enabled = true;
            text.text = "Level " + level;

            if (levelUpSound)
                AudioSource.PlayClipAtPoint(levelUpSound, transform.position);
        }
    }
}
