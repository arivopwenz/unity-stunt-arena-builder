using UnityEngine;

namespace StuntCharacters
{
    /// Kamera yang mengikuti pengendara dari belakang.
    public class StuntCamera : MonoBehaviour
    {
        public BikeRider target;
        public float distance = 5.5f;
        public float height = 2.2f;
        public float smooth = 6f;

        void LateUpdate()
        {
            if (target == null) return;
            Transform t = target.OnBike && target.bike != null ? target.bike.transform : target.transform;
            Vector3 up = target.OnBike ? t.up : Vector3.up;
            Vector3 goal = t.position - t.forward * distance + up * height;
            float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, goal, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(t.position + up * 1.1f - transform.position, up), k);
        }
    }
}
