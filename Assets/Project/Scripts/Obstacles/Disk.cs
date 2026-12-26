using System.Collections.Generic;
using UnityEngine;

namespace NonameGame
{
    public class Disk : MonoBehaviour
    {
        [SerializeField]
        private Rotator _rotator;

        private readonly HashSet<PlayerController> _playersOnDisk = new HashSet<PlayerController>();
        private float _lastTime;

        private void Awake()
        {
            if (_rotator == null)
                _rotator = GetComponentInChildren<Rotator>();
            _lastTime = GetTime();
        }

        private float GetTime()
        {
            return SimulationTimeProvider.Instance != null
                ? SimulationTimeProvider.Time
                : Time.time;
        }

        private void OnCollisionEnter(Collision collision)
        {
            HandleCollision(collision);
        }

        private void OnCollisionStay(Collision collision)
        {
            HandleCollision(collision);
        }

        private void OnCollisionExit(Collision collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player != null)
                _playersOnDisk.Remove(player);
        }

        private void HandleCollision(Collision collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            if (IsStandingOnTop(collision))
            {
                if (player.HasStateAuthority)
                    _playersOnDisk.Add(player);
            }
            else
            {
                _playersOnDisk.Remove(player);
            }
        }

        private bool IsStandingOnTop(Collision collision)
        {
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < -0.5f)
                    return true;
            }
            return false;
        }

        private void FixedUpdate()
        {
            float now = GetTime();
            float deltaTime = now - _lastTime;
            _lastTime = now;

            if (_playersOnDisk.Count == 0)
                return;

            if (_rotator == null || Mathf.Approximately(_rotator.RotationSpeed, 0f))
                return;

            if (deltaTime <= 0f || deltaTime > 0.25f)
                return;

            Vector3 axis = _rotator.transform.TransformDirection(_rotator.RotationAxis.normalized);
            if (axis.sqrMagnitude < 0.0001f)
                return;
            axis.Normalize();

            Vector3 pivot = _rotator.transform.position;
            float deltaAngle = _rotator.RotationSpeed * deltaTime;

            _playersOnDisk.RemoveWhere(p => p == null || !p.HasStateAuthority);

            foreach (var player in _playersOnDisk)
                player.ApplyPlatformRotation(pivot, axis, deltaAngle);
        }
    }
}
