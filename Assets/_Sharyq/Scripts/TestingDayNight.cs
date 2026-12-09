using UnityEngine;
using System.Collections;

public class TestingDayNight : MonoBehaviour
{
    [SerializeField]
    private bool keepRunning = true;
    private DayNightManager dayNightManager;
    private bool day = true;
    [SerializeField]
    private float _currentTime;

    private void Awake()
    {
        dayNightManager = GetComponent<DayNightManager>();
        if (dayNightManager)
            {
                Debug.Log("DayNightManager Found In Tester");
            }
    }

    private void Start()
    {
        dayNightManager.StartDay();
        //StartCoroutine(LoopDayNight());
    }

    private void Update()
    {
        _currentTime += Time.deltaTime;
        if (_currentTime > 30f)
        {
            Debug.Log("Switching");
            if (day) {
                dayNightManager.EndDay();
                day = false;
            }
            else {
                dayNightManager.StartDay();
                day = true;
            }
            _currentTime = 0f;
        }
    }

    private IEnumerator LoopDayNight()
    {
        if (keepRunning)
        {
            yield return new WaitForSeconds(30);
            Debug.Log("Switching");
            if (day) dayNightManager.EndDay();
            else dayNightManager.StartDay();
            LoopDayNight();
        }   
    }
}
