using UnityEngine;

namespace Shared
{
    public class Billboard : MonoBehaviour
    {
        Camera camera;

        private void Start()
        {
            camera = Camera.main;
        }

        private void LateUpdate()
        {
            transform.LookAt(camera.transform);
            transform.Rotate(Vector3.up, 180);
        }
    }
}