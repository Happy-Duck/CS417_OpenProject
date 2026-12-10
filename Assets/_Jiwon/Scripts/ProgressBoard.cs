using TMPro;
using UnityEngine;

public class ProgressBoard : MonoBehaviour
{
    public CustomerSpawner spawner;
    public TMP_Text text;

    private void Update()
    {
        text.text = "Progress Board\n\nServed: " + spawner.served + "\n\nIn Line: " + spawner.queue.Count + "\n\nLeft: " + spawner.left
            + "\n\nDubloons: " + spawner.dubloons.dubloons;
    }
}
