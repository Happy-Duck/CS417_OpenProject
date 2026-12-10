using UnityEngine;

namespace _Sharyq {
    public class EnableAfterDay : MonoBehaviour
    {
        [SerializeField] private int dayToEnableAfter = 0;
        [SerializeField] private int daysPassed = 0;
        [SerializeField] private GameObject gameObject;
        private DayNightManager dayNightManager;

        private void Start()
        {
            dayNightManager = FindObjectOfType<DayNightManager>();
            if (dayNightManager)
            {
                dayNightManager.OnDayStarted.AddListener(OnDay);
                if (gameObject && daysPassed < dayToEnableAfter) gameObject.SetActive(false);
            }
        }

        private void OnDay()
		{
			daysPassed++;
			if (daysPassed >= dayToEnableAfter)
			{
				gameObject.SetActive(true);
			}
		}
    }
}