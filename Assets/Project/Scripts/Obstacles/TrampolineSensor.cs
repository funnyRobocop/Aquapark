using UnityEngine;


namespace NonameGame
{
    public class TrampolineSensor : MonoBehaviour
    {
        [SerializeField] private Trampoline _trampoline;


        private void OnTriggerEnter(Collider other)
        {
            if (_trampoline == null)
                return;

            var rb = other.attachedRigidbody;
            if (rb == null)
                rb = other.GetComponentInParent<Rigidbody>();

            if (rb == null)
                return;

            // Не регистрируем сам батут
            if (rb.transform == _trampoline.transform)
                return;

            _trampoline.Add(rb);
        }

        private void OnTriggerExit(Collider other)
        {
            if (_trampoline == null)
                return;

            var rb = other.attachedRigidbody;
            if (rb == null)
                rb = other.GetComponentInParent<Rigidbody>();

            if (rb == null)
                return;

            _trampoline.Remove(rb);
        }
    }
}