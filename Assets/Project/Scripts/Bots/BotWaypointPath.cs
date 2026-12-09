using System.Collections.Generic;
using UnityEngine;

namespace NonameGame
{
    /// <summary>
    /// Упорядоченная цепочка маршрутных точек уровня.
    /// </summary>
    public class BotWaypointPath : MonoBehaviour
    {
        [SerializeField] private List<BotWaypoint> _waypoints = new List<BotWaypoint>();

        public int Count => _waypoints.Count;

        public BotWaypoint this[int index] => _waypoints[index];

        /// <summary>
        /// Заполняет список дочерними точками, если он не задан вручную.
        /// </summary>
        public void EnsureInitialized()
        {
            if (_waypoints.Count > 0)
                return;

            _waypoints.AddRange(GetComponentsInChildren<BotWaypoint>(true));
        }

        /// <summary>
        /// Ближайшая точка, начиная с указанного индекса.
        /// </summary>
        public int FindClosestIndex(Vector3 position, int fromIndex = 0)
        {
            EnsureInitialized();
            if (Count == 0)
                return -1;

            int start = Mathf.Clamp(fromIndex, 0, Count - 1);
            int bestIndex = start;
            float bestSqrDistance = float.MaxValue;

            for (int i = start; i < Count; i++)
            {
                float sqrDistance = (position - _waypoints[i].Position).sqrMagnitude;
                if (sqrDistance >= bestSqrDistance)
                    continue;

                bestSqrDistance = sqrDistance;
                bestIndex = i;
            }

            return bestIndex;
        }
    }
}