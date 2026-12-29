using UnityEngine;

namespace StuntArena
{
    /// Gerakan rintangan: berputar, berayun, atau bolak-balik. Semua nilai bisa diubah di Inspector.
    public class ObstacleMotion : MonoBehaviour
    {
        public enum Mode { Spin, Swing, Move }
        public Mode mode = Mode.Spin;
        [Tooltip("Sumbu lokal gerakan")] public Vector3 axis = Vector3.up;
        [Tooltip("Spin: derajat per detik")] public float speed = 60f;
        [Tooltip("Swing: sudut maksimum. Move: jarak maksimum (meter)")] public float amount = 40f;
        [Tooltip("Swing/Move: detik per satu siklus")] public float period = 3f;
        [Range(0f, 1f)] public float phase;

        Vector3 startPos;
        Quaternion startRot;
        Rigidbody body;
        float time;

        void Awake()
        {
            startPos = transform.position;
            startRot = transform.rotation;
            body = GetComponent<Rigidbody>();
        }

        void FixedUpdate()
        {
            time += Time.fixedDeltaTime;
            Vector3 pos = startPos;
            Quaternion rot = startRot;
            float wave = Mathf.Sin((time / Mathf.Max(0.01f, period) + phase) * Mathf.PI * 2f);
            if (mode == Mode.Spin) rot = startRot * Quaternion.AngleAxis(Mathf.Repeat(speed * time + phase * 360f, 360f), axis);
            else if (mode == Mode.Swing) rot = startRot * Quaternion.AngleAxis(amount * wave, axis);
            else pos = startPos + startRot * (axis * (amount * wave));

            if (body != null) { body.MovePosition(pos); body.MoveRotation(rot); }
            else transform.SetPositionAndRotation(pos, rot);
        }
    }
}
