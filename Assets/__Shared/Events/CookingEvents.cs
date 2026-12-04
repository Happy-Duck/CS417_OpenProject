using UnityEngine;
using UnityEngine.Events;

namespace Shared
{
    [CreateAssetMenu(fileName = "Cooking Events", menuName = "Events/Cooking Events")]
    public class CookingEvents : ScriptableObject
    {
        [SerializeField] private UnityEvent dishCompleted = new();
        [SerializeField] private UnityEvent<Transform> plateCompleted = new();

        public UnityEvent OnCompleted => dishCompleted;
        public UnityEvent<Transform> OnPlateCompleted => plateCompleted;
    }
}
