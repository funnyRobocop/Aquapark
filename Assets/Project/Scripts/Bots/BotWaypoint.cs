using UnityEngine;

namespace NonameGame
{
    /// <summary>
    /// Одна точка маршрута бота. Не содержит коллайдеров и не участвует в физике.
    /// </summary>
    public class BotWaypoint : MonoBehaviour
    {
        [SerializeField] private float _radius = 1.5f;

        public float Radius => _radius;
        public Vector3 Position => transform.position;

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.8f);
            Gizmos.DrawWireSphere(transform.position, _radius);
        }
    }
}