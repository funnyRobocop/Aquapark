using UnityEngine;

namespace NonameGame
{
    public class ConveyorBelt : MonoBehaviour
    {
        [Header("Настройки конвейера")]
        [Tooltip("Направление и скорость в локальных координатах объекта (например, (1, 0, 0) для оси X)")]
        [SerializeField] private Vector3 localDirection = Vector3.right;
        [SerializeField] private float speed = 6f;

        [SerializeField] private bool isTrigger = false;

        private Rotator _rotator;

        private void Awake()
        {
            _rotator = GetComponent<Rotator>();
            if (_rotator == null && transform.parent != null)
                _rotator = transform.parent.GetComponentInChildren<Rotator>();
            if (_rotator == null)
                _rotator = GetComponentInChildren<Rotator>();
        }

        public Vector3 GetConveyorVelocity()
        {
            return transform.TransformDirection(localDirection.normalized) * speed;
        }

        /// <summary>
        /// Скорость точки на поверхности вращающегося бревна.
        /// Направление берётся из фактического вращения Rotator, а не из localDirection.
        /// </summary>
        private Vector3 GetRotationVelocity(PlayerController player)
        {
            if (_rotator == null || Mathf.Approximately(_rotator.RotationSpeed, 0f))
                return Vector3.zero;

            Vector3 axis = _rotator.transform.TransformDirection(_rotator.RotationAxis.normalized);
            if (axis.sqrMagnitude < 0.0001f)
                return Vector3.zero;

            Vector3 axisPoint = _rotator.transform.position;
            Vector3 toPlayer = player.transform.position - axisPoint;
            Vector3 closestPoint = axisPoint + Vector3.Project(toPlayer, axis);

            // Вектор от оси бревна к игроку (показывает, с какой стороны бревна находится игрок)
            Vector3 radial = player.transform.position - closestPoint;
            if (radial.sqrMagnitude < 0.0001f)
                return Vector3.zero;

            // Если игрок сполз слишком далеко от верхней части бревна (угол > ~45°),
            // перестаём толкать его конвейером — пусть свободно падает вниз под гравитацией.
            float topAlignment = Vector3.Dot(radial.normalized, Vector3.up);
            if (topAlignment < 0.7f) // 0.7 ≈ cos(45°). Поставьте 0.75–0.8, если нужно сбрасывать ещё раньше
                return Vector3.zero;

            float sign = Mathf.Sign(_rotator.RotationSpeed);

            // Направление строго вбок поперёк бревна в горизонтальной плоскости
            Vector3 sideDir = Vector3.Cross(axis, Vector3.up).normalized * sign;

            return sideDir * speed;
        }

        private void OnCollisionStay(Collision collision)
        {
            if (isTrigger) return;

            // Проверяем, что столкновение произошло с ногами игрока (нормаль контакта направлена вверх)
            bool isStandingOnTop = false;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < -0.5f)
                {
                    isStandingOnTop = true;
                    break;
                }
            }

            if (!isStandingOnTop) return;

            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null && player.HasStateAuthority)
            {
                player.SetExternalVelocity(_rotator != null
                    ? GetRotationVelocity(player)
                    : GetConveyorVelocity());
            }
        }

        private void OnTriggerStay(Collider other)
        {
            if (!isTrigger) return;

            var player = other.GetComponentInParent<PlayerController>();
            if (player != null && player.HasStateAuthority)
            {
                player.SetExternalVelocity(_rotator != null
                    ? GetRotationVelocity(player)
                    : GetConveyorVelocity());
            }
        }
    }
}