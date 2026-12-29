using UnityEngine;

namespace StuntArena
{
    /// Panah kuning: menambah kecepatan Rigidbody (kendaraan) searah panah.
    [RequireComponent(typeof(BoxCollider))]
    public class BoostPad : MonoBehaviour
    {
        [Tooltip("Arah dorongan, lokal")] public Vector3 localDirection = Vector3.back;
        [Tooltip("Percepatan m/s2")] public float acceleration = 45f;

        void OnTriggerStay(Collider other)
        {
            Rigidbody rb = other.attachedRigidbody;
            if (rb != null && !rb.isKinematic)
                rb.AddForce(transform.TransformDirection(localDirection) * acceleration, ForceMode.Acceleration);
        }
    }
}
