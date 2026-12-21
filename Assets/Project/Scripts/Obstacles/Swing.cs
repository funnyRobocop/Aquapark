using UnityEngine;

namespace NonameGame
{
    public class Swing : MonoBehaviour
    {
        [Header("Настройки качелей")]
        [SerializeField] private float minAngle = 15f;
        [SerializeField] private float maxAngle = 45f;
        [SerializeField] private float swingDuration = 1.5f;
        [SerializeField] private float holdDuration = 2f;
        [SerializeField] private Vector3 rotationAxis = Vector3.forward;

        private Quaternion _startLocalRotation;
        private Rigidbody _rb;
        private int _seed;
        private float _phaseOffset01;

        private void Awake()
        {
            _startLocalRotation = transform.localRotation;

            unchecked
            {
                int hash = 17;
                Vector3 p = transform.position;
                hash = hash * 31 + Mathf.RoundToInt(p.x * 100f);
                hash = hash * 31 + Mathf.RoundToInt(p.y * 100f);
                hash = hash * 31 + Mathf.RoundToInt(p.z * 100f);
                _seed = hash;
            }

            _phaseOffset01 = (GetHash(0, 0x27D4EB2Fu) & 0x00FFFFFFu) / (float)0x00FFFFFFu;

            _rb = GetComponent<Rigidbody>();
            if (_rb != null)
            {
                _rb.isKinematic = true;
                _rb.useGravity = false;
            }
        }

        private void FixedUpdate()
        {
            float time = SimulationTimeProvider.Instance != null
                ? SimulationTimeProvider.Time
                : Time.time;

            float swing = Mathf.Max(swingDuration, 0f);
            float hold = Mathf.Max(holdDuration, 0f);
            float phaseDuration = Mathf.Max(swing + hold, 0.0001f);

            float phaseTime = Mathf.Max(0f, time) + _phaseOffset01 * phaseDuration;
            int phaseIndex = Mathf.FloorToInt(phaseTime / phaseDuration);
            float timeInPhase = phaseTime - phaseIndex * phaseDuration;

            float targetAngle = GetTargetAngle(phaseIndex);
            float previousAngle = phaseIndex == 0 ? 0f : GetTargetAngle(phaseIndex - 1);

            float angle;
            if (swing <= 0.0001f || timeInPhase >= swing)
            {
                angle = targetAngle;
            }
            else
            {
                float t = Mathf.Clamp01(timeInPhase / swing);
                float eased = Mathf.SmoothStep(0f, 1f, t);
                angle = Mathf.Lerp(previousAngle, targetAngle, eased);
            }

            Quaternion nextLocal = _startLocalRotation *
                                   Quaternion.AngleAxis(angle, rotationAxis.normalized);
            ApplyRotation(nextLocal);
        }

        private float GetTargetAngle(int phaseIndex)
        {
            float magnitude = GetMagnitude(phaseIndex);
            bool positive = (GetHash(phaseIndex, 0x7F4A7C15u) & 1u) != 0;
            return positive ? magnitude : -magnitude;
        }

        private float GetMagnitude(int phaseIndex)
        {
            uint h = GetHash(phaseIndex, 0x9E3779B9u);
            float t = (h & 0x00FFFFFFu) / (float)0x00FFFFFFu;

            float a = Mathf.Abs(minAngle);
            float b = Mathf.Abs(maxAngle);
            float low = Mathf.Min(a, b);
            float high = Mathf.Max(a, b);

            return Mathf.Lerp(low, high, t);
        }

        private uint GetHash(int phaseIndex, uint salt)
        {
            unchecked
            {
                uint h = (uint)_seed ^ salt;
                h ^= (uint)(phaseIndex + 1) * 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        private void ApplyRotation(Quaternion localRot)
        {
            if (_rb != null)
            {
                Quaternion worldRot = transform.parent != null
                    ? transform.parent.rotation * localRot
                    : localRot;

                _rb.MoveRotation(worldRot);
            }
            else
            {
                transform.localRotation = localRot;
            }
        }
    }
}
