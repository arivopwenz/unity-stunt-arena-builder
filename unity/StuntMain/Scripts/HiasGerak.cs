using UnityEngine;

namespace StuntMain
{
    /// Hiasan peta yang berputar atau melayang pelan. Tidak punya fisika, jadi sangat ringan.
    public class HiasGerak : MonoBehaviour
    {
        public Vector3 sumbu = Vector3.up;
        [Tooltip("Derajat per detik")] public float putar = 4f;
        [Tooltip("Tinggi ayunan (m)")] public float apung;
        public float detik = 7f;
        [Tooltip("Terbang mengelilingi titik awal (m)")] public float edar;
        Vector3 p0; Quaternion r0; float fase; bool siap;

        void OnEnable() { if (!siap) { p0 = transform.localPosition; r0 = transform.localRotation; siap = true; } fase = (p0.x * 0.37f + p0.z * 0.21f) % 6.28f; }
        void Update()
        {
            float t = Time.time; Vector3 p = p0;
            if (apung > 0f) p.y += Mathf.Sin(t / detik * 6.2832f + fase) * apung;
            if (edar > 0f)
            {
                float a = t / detik + fase; p += new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * edar;
                transform.localRotation = Quaternion.LookRotation(new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a))) * Quaternion.Euler(0f, 0f, -8f);
            }
            else transform.localRotation = r0 * Quaternion.AngleAxis((t * putar + fase * 30f) % 360f, sumbu);
            transform.localPosition = p;
        }
    }
}
