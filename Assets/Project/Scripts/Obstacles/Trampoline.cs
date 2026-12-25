using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace NonameGame
{
    public class Trampoline : MonoBehaviour
    {
        [Header("Настройки батута")]
        [SerializeField] private float bounceStrength = 2f;
        [SerializeField] private float viewScale = 1.1f;
        [SerializeField] private float viewScaleSpeed = 5f;
        [SerializeField] private float controlLockTime = 0.35f;
        [SerializeField] private string playerTag = "Player";
        [SerializeField] private Transform view;

        [Header("Направление вылета")]
        [Tooltip("Локальная ось объекта, перпендикулярная поверхности батута (обычно (0, 1, 0))")]
        [SerializeField] private Vector3 localBounceAxis = Vector3.up;
        [Tooltip("Дополнительный вертикальный подброс, чтобы игрок не цеплялся за край следующего батута")]
        [SerializeField] private float extraUpwardLift = 0.25f;

        private readonly List<Rigidbody> _rigidbodies = new List<Rigidbody>();
        private float initViewScale; 

        void Awake()
        {
            initViewScale = view.transform.localScale.x;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!collision.gameObject.CompareTag(playerTag))
                return;

            var rb = collision.rigidbody;
            if (rb == null)
                rb = collision.transform.GetComponentInParent<Rigidbody>();

            if (rb == null)
                return;

            var netObj = rb.GetComponentInParent<NetworkObject>();
            if (netObj == null)
                return;

            if (netObj.HasStateAuthority)
            {
                // Вычисляем вектор строго перпендикулярно наклону шляпки батута
                Vector3 bounceDir = transform.TransformDirection(localBounceAxis.normalized);
                bounceDir += Vector3.up * extraUpwardLift;
                bounceDir.Normalize();

                Vector3 launchVelocity = bounceDir * bounceStrength;

                var controller = rb.GetComponentInParent<PlayerController>();
                if (controller != null)
                {
                    controller.LaunchFromTrampoline(launchVelocity, controlLockTime);
                }
                else
                {
                    rb.linearVelocity = launchVelocity;
                }
            }

            if (view != null)
                view.localScale = Vector3.one * initViewScale * viewScale;
        }
        
        void Update()
        {
            if (view.localScale.x > initViewScale)
            {
                var scale = view.localScale.x - Time.deltaTime * viewScaleSpeed;
                view.localScale = Vector3.one * scale;
            }
        }

        public void Add(Rigidbody rb)
        {
            int index = _rigidbodies.IndexOf(rb);
            if (index < 0)
            {
                _rigidbodies.Add(rb);
            }
        }

        public void Remove(Rigidbody rb)
        {
            int index = _rigidbodies.IndexOf(rb);
            if (index < 0)
                return;

            _rigidbodies.RemoveAt(index);
        }

        // Визуализация направления вылета в окне Scene
        private void OnDrawGizmosSelected()
        {
            Vector3 dir = transform.TransformDirection(localBounceAxis.normalized);
            dir = (dir + Vector3.up * extraUpwardLift).normalized;

            Gizmos.color = Color.cyan;
            Gizmos.DrawRay(transform.position, dir * 3f);
            Gizmos.DrawSphere(transform.position + dir * 3f, 0.2f);
        }
    }
}
