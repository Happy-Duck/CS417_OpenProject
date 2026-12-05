using UnityEngine;

namespace _Sharyq
{
    public class RodStats : MonoBehaviour
    {
        [SerializeField] float perfectTimeScale = 1f;
        [SerializeField] float failTimeScale = 1f;

        public float PerfectTimeScale => perfectTimeScale;
        public float FailTimeScale => failTimeScale;
    }
}