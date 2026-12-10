using System.Collections.Generic;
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
        private Vector3 FlightForward => -transform.forward;
        private float CurrentSpeed => currentState == SeagullState.Escaping
            ? flySpeed * 0.5f : flySpeed;

        [Header("Circling")]
        public float circleRadius = 5f;
        public float circleSpeed = 60f;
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

        private readonly List<Transform> route = new();
        private readonly Collider[] turnContacts = new Collider[8];
        private SeagullFlightPath flightPath;
        private Vector3 flightHalfExtents;
        private Vector3 clearanceHalfExtents;
        private Vector3 flightCenter;
        private int obstacleMask;
        private float nextRouteUpdate;

        void Awake()
        {
            var flightBox = GetComponent<BoxCollider>();
            Vector3 scale = transform.lossyScale;
            flightHalfExtents = Vector3.Scale(flightBox.size, scale) * 0.5f;
            float turnClearance = 2f * (flightBox.contactOffset + Physics.defaultContactOffset);
            clearanceHalfExtents = flightHalfExtents + Vector3.one * turnClearance;
            flightCenter = Vector3.Scale(flightBox.center, scale);
            for (int layer = 0; layer < 32; layer++)
                if (!Physics.GetIgnoreLayerCollision(gameObject.layer, layer)) obstacleMask |= 1 << layer;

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

        internal void ChaseDish(Transform dish, SeagullFlightPath path)
        {
            target = dish;
            flightPath = path;
            route.Clear();
            nextRouteUpdate = 0f;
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
            var destination = GetChasePoint();
            if (!destination) return;

            Vector3 position = transform.position;
            Vector3 direction = destination.position - position;
            if (direction.sqrMagnitude < 1e-4f) return;

            Quaternion facing = Quaternion.LookRotation(-direction);
            Quaternion rotation = Quaternion.RotateTowards(
                transform.rotation, facing, rotationSpeed * Time.deltaTime);
            float step = CurrentSpeed * Time.deltaTime;

            if (!flightPath)
            {
                transform.rotation = rotation;
                transform.position += FlightForward * step;
                return;
            }

            if (step == 0f) return;
            Vector3 next = Vector3.MoveTowards(position, destination.position, step);
            bool approachingDish = destination == target;
            if (CanMove(position, next, rotation, approachingDish))
                transform.SetPositionAndRotation(next, rotation);
            else if (CanMove(position, next, facing, approachingDish))
                transform.SetPositionAndRotation(next, facing);
        }

        private bool CanMove(Vector3 from, Vector3 to, Quaternion rotation, bool approachingDish) =>
            CanOccupy(to, rotation, flightHalfExtents, approachingDish)
            && HasClearance(from, to, rotation, approachingDish);

        private Transform GetChasePoint()
        {
            Vector3 position = transform.position;
            if (!flightPath || CanFlyTo(position, target))
            {
                route.Clear();
                nextRouteUpdate = 0f;
                return target;
            }

            if (Time.time >= nextRouteUpdate)
            {
                nextRouteUpdate = Time.time + 0.25f;
                flightPath.FindRoute(position, target, CanFlyTo, route);
            }

            while (route.Count > 0 && (route[^1].position - position).sqrMagnitude < 1e-4f)
                route.RemoveAt(route.Count - 1);

            return route.Count > 0 && CanFlyTo(position, route[^1]) ? route[^1] : null;
        }

        private bool CanFlyTo(Vector3 position, Transform destination)
        {
            Vector3 direction = destination.position - position;
            if (direction.sqrMagnitude < 1e-4f) return true;
            Quaternion facing = Quaternion.LookRotation(-direction);
            bool approachingDish = destination == target;
            return (approachingDish || CanOccupy(destination.position, facing, clearanceHalfExtents, false))
                && HasClearance(position, destination.position, facing, approachingDish);
        }

        private bool HasClearance(Vector3 from, Vector3 to, Quaternion rotation, bool approachingDish)
        {
            Vector3 direction = to - from;
            float distance = direction.magnitude;
            if (distance == 0f) return true;
            if (!CanOccupy(from, rotation, clearanceHalfExtents, approachingDish)) return false;
            return !Physics.BoxCast(from + rotation * flightCenter, clearanceHalfExtents, direction / distance,
                       out RaycastHit hit, rotation, distance, obstacleMask, QueryTriggerInteraction.Ignore)
                   || IsDestinationDish(hit.collider, approachingDish);
        }

        private bool CanOccupy(Vector3 position, Quaternion rotation, Vector3 halfExtents, bool approachingDish)
        {
            int count = Physics.OverlapBoxNonAlloc(position + rotation * flightCenter, halfExtents,
                turnContacts, rotation, obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (!IsDestinationDish(turnContacts[i], approachingDish)) return false;
            return true;
        }

        private bool IsDestinationDish(Collider collider, bool approachingDish) =>
            approachingDish && collider.transform.IsChildOf(target);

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
                    else SailingAchievements.CompleteInDylanScene(SailingAchievements.DishDefender);
                    break;
                case SeagullState.Escaping:
                    if (hp <= 0) break;
                    hp--;
                    if (hp > 0) break;
                    SailingAchievements.CompleteInDylanScene(SailingAchievements.GullDown);
                    if (carriedDish)
                    {
                        carriedDish.Drop();
                        SailingAchievements.CompleteInDylanScene(SailingAchievements.DishDefender);
                    }
                    Destroy(gameObject);
                    break;
            }
        }
    }
}
