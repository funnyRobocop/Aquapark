using System.Collections;
using UnityEngine;

namespace NonameGame
{
    public class LocalRotatorSmart : MonoBehaviour
    {
        [Header("Настройки локального вращения")]
        [Tooltip("Средняя скорость вращения в градусах в секунду")]
        [SerializeField] private float rotationSpeed = 150f;

        [Tooltip("Вращение по часовой стрелке?")]
        [SerializeField] private bool clockWise = true;

        [Tooltip("Локальная ось, вокруг которой будет крутиться объект")]
        [SerializeField] private Vector3 rotationAxis = Vector3.up;

        [Header("Настройки цикла и паузы")]
        [Tooltip("Пауза в секундах после каждой четверти оборота (90°)")]
        [SerializeField] private float pauseDuration = 2f;

        private Coroutine _rotationCoroutine;

        private void OnEnable()
        {
            _rotationCoroutine = StartCoroutine(RotateLoop());
        }

        private void OnDisable()
        {
            if (_rotationCoroutine != null)
            {
                StopCoroutine(_rotationCoroutine);
            }
        }

        private IEnumerator RotateLoop()
        {
            const float stepAngle = 90f; // 1/4 круга

            while (true)
            {
                Vector3 normalizedAxis = rotationAxis.normalized;
                float duration = stepAngle / Mathf.Max(rotationSpeed, 0.01f);
                float directionSign = clockWise ? 1f : -1f;

                // Фиксируем поворот перед началом текущей четверти круга
                Quaternion startRotation = transform.localRotation;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);

                    // Плавное ускорение до середины четверти (45°) и замедление к концу (90°)
                    float easedT = Mathf.SmoothStep(0f, 1f, t);
                    float currentAngle = stepAngle * easedT * directionSign;

                    transform.localRotation = startRotation * Quaternion.AngleAxis(currentAngle, normalizedAxis);

                    yield return null;
                }

                // Жестко фиксируем точный конечный поворот ровно на 90° от старта шага, чтобы не копилась погрешность
                transform.localRotation = startRotation * Quaternion.AngleAxis(stepAngle * directionSign, normalizedAxis);

                if (pauseDuration > 0f)
                {
                    yield return new WaitForSeconds(pauseDuration);
                }
            }
        }
    }
}

