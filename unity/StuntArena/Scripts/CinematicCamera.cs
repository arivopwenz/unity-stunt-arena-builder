using UnityEngine;

namespace StuntArena
{
    /// Kamera keliling arena saat Play. Matikan komponen ini kalau memakai kamera sendiri.
    public class CinematicCamera : MonoBehaviour
    {
        public Vector3[] positions;
        public Vector3[] targets;
        [Tooltip("Durasi satu putaran penuh (detik)")] public float duration = 80f;
        public bool loop = true;
        float time;

        void LateUpdate()
        {
            if (positions == null || targets == null || positions.Length < 2 || targets.Length != positions.Length) return;
            time += Time.deltaTime;
            float t = time / Mathf.Max(1f, duration);
            t = loop ? Mathf.Repeat(t, 1f) : Mathf.Clamp01(t);
            float f = t * (loop ? positions.Length : positions.Length - 1);
            transform.position = Sample(positions, f);
            transform.LookAt(Sample(targets, f));
        }

        Vector3 Sample(Vector3[] p, float f)
        {
            int i = Mathf.FloorToInt(f);
            float t = f - i;
            Vector3 a = At(p, i - 1), b = At(p, i), c = At(p, i + 1), d = At(p, i + 2);
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }

        Vector3 At(Vector3[] p, int i)
        {
            int n = p.Length;
            return loop ? p[((i % n) + n) % n] : p[Mathf.Clamp(i, 0, n - 1)];
        }
    }
}
