using UnityEngine;

namespace Dylan
{
    public class FireExtinguisherTutorial : MonoBehaviour
    {
        [SerializeField] private FireExtinguisherSpray extinguisher;
        [SerializeField] private TutorialDirector director;
        [SerializeField] private GraphicalTutorialPopup tutorial;

        private void OnEnable() => extinguisher.PickedUpByHand += QueueLesson;
        private void OnDisable() => extinguisher.PickedUpByHand -= QueueLesson;

        private void QueueLesson() => director.QueueLesson(tutorial);
    }
}
