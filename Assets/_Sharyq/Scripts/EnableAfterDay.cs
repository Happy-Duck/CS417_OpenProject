using UnityEngine;
using UnityEngine.Serialization;

namespace _Sharyq {
    public class EnableAfterDay : MonoBehaviour
    {
        [SerializeField] private int dayToEnableAfter = 0;
        [SerializeField] private int daysPassed = 0;
        [FormerlySerializedAs("gameObject")]
        [SerializeField] private GameObject target;
        private DayNightManager dayNightManager;

        private void Start()
        {
            dayNightManager = FindAnyObjectByType<DayNightManager>();
            if (dayNightManager)
            {
                dayNightManager.OnDayStarted.AddListener(OnDay);
                if (target && daysPassed < dayToEnableAfter) target.SetActive(false);
            }
        }

        private void OnDay()
		{
			daysPassed++;
			if (daysPassed >= dayToEnableAfter && target)
			{
				target.SetActive(true);
			}
		}
    }
}