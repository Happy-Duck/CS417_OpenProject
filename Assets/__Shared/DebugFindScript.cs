using UnityEngine;

public class DisableWatch : MonoBehaviour
{
    void OnDisable()
    {
        Debug.Log(name + " was disabled\n" + StackTraceUtility.ExtractStackTrace(), this);
    }
}