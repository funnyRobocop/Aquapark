using System.Collections.Generic;
using UnityEngine;

namespace NonameGame
{
    public class Disk : MonoBehaviour
    {
        [SerializeField]
        private Rotator _rotator;

        private readonly HashSet<PlayerController> _playersOnDisk = new HashSet<PlayerController>();

        private void Awake()
        {
            if (_rotator == null)
                _rotator = GetComponentInChildren<Rotator>();
        }

        private void OnDisable()
        {
            foreach (var player in _playersOnDisk)
            {
                if (player != null)
                    player.ClearDiskPlatform(_rotator);
            }
            _playersOnDisk.Clear();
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
                RemovePlayer(player);
        }

        private void HandleCollision(Collision collision)
        {
            var player = collision.collider.GetComponentInParent<PlayerController>();
            if (player == null)
                return;

            if (IsStandingOnTop(collision))
            {
                if (player.HasStateAuthority && _rotator != null)
                {
                    _playersOnDisk.Add(player);
                    player.SetDiskPlatform(_rotator);
                }
            }
            else
            {
                RemovePlayer(player);
            }
        }

        private void RemovePlayer(PlayerController player)
        {
            _playersOnDisk.Remove(player);
            if (player != null)
                player.ClearDiskPlatform(_rotator);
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
    }
}
