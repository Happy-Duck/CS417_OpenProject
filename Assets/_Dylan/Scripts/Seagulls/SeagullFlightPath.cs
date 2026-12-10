using System;
using System.Collections.Generic;
using UnityEngine;

namespace Dylan
{
    public class SeagullFlightPath : MonoBehaviour
    {
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Vector2Int[] connections;

        private List<int>[] neighbours;
        private float[] distances;
        private int[] previous;
        private bool[] visited;

        private void Awake()
        {
            int count = waypoints.Length;
            neighbours = new List<int>[count];
            distances = new float[count];
            previous = new int[count];
            visited = new bool[count];

            for (int index = 0; index < count; index++)
                neighbours[index] = new List<int>();

            foreach (Vector2Int connection in connections)
            {
                neighbours[connection.x].Add(connection.y);
                neighbours[connection.y].Add(connection.x);
            }
        }

        internal void FindRoute(Vector3 start, Transform destination,
            Func<Vector3, Transform, bool> canFlyTo, List<Transform> route)
        {
            route.Clear();
            Array.Fill(distances, float.PositiveInfinity);
            Array.Fill(previous, -1);
            Array.Clear(visited, 0, visited.Length);

            for (int index = 0; index < waypoints.Length; index++)
                if (canFlyTo(start, waypoints[index]))
                    distances[index] = Vector3.Distance(start, waypoints[index].position);

            int current;
            while ((current = ClosestUnvisited(destination.position)) >= 0)
            {
                Vector3 position = waypoints[current].position;
                if (canFlyTo(position, destination))
                {
                    for (int index = current; index >= 0; index = previous[index])
                        route.Add(waypoints[index]);
                    return;
                }

                visited[current] = true;
                foreach (int next in neighbours[current])
                {
                    float distance = distances[current] + Vector3.Distance(position, waypoints[next].position);
                    if (visited[next] || distance >= distances[next] || !canFlyTo(position, waypoints[next]))
                        continue;

                    distances[next] = distance;
                    previous[next] = current;
                }
            }
        }

        private int ClosestUnvisited(Vector3 destination)
        {
            int closest = -1;
            float bestScore = float.PositiveInfinity;
            for (int index = 0; index < waypoints.Length; index++)
            {
                if (visited[index] || distances[index] >= bestScore) continue;
                float score = distances[index] + Vector3.Distance(waypoints[index].position, destination);
                if (score >= bestScore) continue;

                closest = index;
                bestScore = score;
            }
            return closest;
        }
    }
}
