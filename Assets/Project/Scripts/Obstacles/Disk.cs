using UnityEngine;

namespace NonameGame
{
    public class Disk : MonoBehaviour
    {

        [SerializeField]
        private Rotator _rotator;

        private void OnCollisionStay(Collision collision)
        {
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
                player.SetExternalVelocity(GetRotationVelocity(player));
            }
        }

        private Vector3 GetRotationVelocity(PlayerController player)
        {
            return Vector3.zero;
        }
    }
}
