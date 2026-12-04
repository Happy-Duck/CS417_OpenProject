using UnityEngine;

namespace Dylan {
    public enum SeagullState
    {
        Circling, Chasing, Escaping
    }


    public class SeagullAI : MonoBehaviour
    {
        public Transform target;
        public SeagullState currentState = SeagullState.Circling;

        [Header("Flight")]
        public float flySpeed = 3f;
        public float rotationSpeed = 180f;
        private Vector3 FlightForward => -transform.forward;  // The seagull model faces local -Z.
        private float CurrentSpeed => currentState == SeagullState.Escaping
            ? flySpeed * 0.5f : flySpeed;

        [Header("Circling")]
        public float circleRadius = 5f;
        public float circleSpeed = 60f; // Degrees per second
        private Vector3 circleCenter;
        private int circleDirection;
        private float circleTimeRemaining;

        [Header("Escaping")]
        public float escapeDistance = 20f;
        private Vector3 escapeDirection;
        private Vector3 escapeStartPosition;

        [Header("Stat")]
        private int hp = 3;
        public int Hp => hp;
        private StealableDish carriedDish;

        void Awake()
        {
            circleDirection = Random.value < 0.5f ? 1 : -1;
            StartCircling();
        }

        void Update()
        {
            CheckTarget();
            switch(currentState)
            {
                case SeagullState.Circling:
                    Circle();
                    circleTimeRemaining -= Time.deltaTime;
                    if (circleTimeRemaining <= 0f) Destroy(gameObject);
                    break;
                case SeagullState.Chasing:
                    ChaseTarget();
                    break;
                case SeagullState.Escaping:
                    Escape();
                    break;
            }
        }

        void ChangeState(SeagullState newState)
        {
            if (currentState == newState) return;

            currentState = newState;

            switch (newState)
            {
                case SeagullState.Circling:
                    StartCircling();
                    break;
                case SeagullState.Chasing:
                    break;
                case SeagullState.Escaping:
                    StartEscaping();
                    break;
            }
        }

        internal void ChaseDish(Transform dish)
        {
            target = dish;
            ChangeState(SeagullState.Chasing);
        }

        void CheckTarget()
        {
            if (currentState == SeagullState.Escaping) return;
            if (target != null) ChangeState(SeagullState.Chasing);
            else ChangeState(SeagullState.Circling);
        }

        void ChaseTarget()
        {
            Vector3 direction = target.position - transform.position;
            if (direction.sqrMagnitude < 1e-4f) return;

            Quaternion targetRotation = Quaternion.LookRotation(-direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );

            transform.position += FlightForward * CurrentSpeed * Time.deltaTime;
        }

        void StartCircling()
        {
            circleCenter = transform.position - transform.right * circleRadius * circleDirection;
            circleTimeRemaining = 30f;
        }

        void Circle() => transform.RotateAround(
            circleCenter,
            Vector3.up,
            circleDirection * circleSpeed * Time.deltaTime
            );

        void StartEscaping()
        {
            target = null;
            escapeStartPosition = transform.position;
            escapeDirection = -FlightForward;
            transform.rotation = Quaternion.LookRotation(-escapeDirection);
        }

        void Escape(){
            transform.rotation = Quaternion.LookRotation(-escapeDirection);
            transform.position += FlightForward * CurrentSpeed * Time.deltaTime;

            if (Vector3.Distance(transform.position, escapeStartPosition) >= escapeDistance) 
                Destroy(gameObject);
        }

        void OnTriggerEnter(Collider other)
        {
            var dish = other.GetComponentInParent<StealableDish>();
            if (dish && (other == dish.Zone || dish == carriedDish)) return;

            switch (currentState)
            {
                case SeagullState.Circling:
                    ChangeState(SeagullState.Escaping);
                    break;
                case SeagullState.Chasing:
                    bool steal = dish && dish.transform == target && !dish.IsCarried;
                    ChangeState(SeagullState.Escaping);
                    if (steal)
                    {
                        carriedDish = dish;
                        dish.Carry(transform);
                    }
                    else SailingAchievements.Complete(SailingAchievements.DishDefender);
                    break;
                case SeagullState.Escaping:
                    if (hp <= 0) break;
                    hp--;
                    if (hp > 0) break;
                    if (carriedDish) carriedDish.Drop();
                    Destroy(gameObject);
                    SailingAchievements.Complete(SailingAchievements.GullDown);
                    if (carriedDish) SailingAchievements.Complete(SailingAchievements.DishDefender);
                    break;
            }
        }
    }
}
