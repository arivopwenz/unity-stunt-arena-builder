using UnityEngine;

namespace StuntMain
{
    /// Kepala raksasa yang melayang di pinggir lintasan: naik turun, menoleh pelan mengikuti kamera, dan mengaum kalau didekati.
    public class KepalaRaksasa : MonoBehaviour
    {
        public Transform model;
        public bool mengaum;
        public AudioClip roar;
        [Tooltip("Jarak (m) mulai mengaum")] public float jarakRoar = 95f;
        public float jeda = 13f;
        [Range(0f, 1f)] public float volume = 0.9f;

        [Tooltip("Tinggi ayunan melayang (m)")] public float apung = 1f;
        public float kaliSuara = 1f;

        Vector3 skala;
        float toleh, lagi, waktu = 99f, fase;
        AudioSource suara;
        static float globalJeda;

        void OnEnable()
        {
            skala = Vector3.zero; waktu = 99f; lagi = 0f; globalJeda = 0f;
            fase = transform.position.x * 0.13f + transform.position.z * 0.07f;
        }

        public void Aum()
        {
            if (waktu < 3.2f) return;
            waktu = 0f; lagi = Time.time + jeda; globalJeda = Time.time + 2.5f;
            if (roar == null) return;
            if (suara == null)
            {
                suara = gameObject.AddComponent<AudioSource>();
                suara.playOnAwake = false; suara.spatialBlend = 0.8f; suara.minDistance = 35f * kaliSuara; suara.maxDistance = 320f * kaliSuara; suara.rolloffMode = AudioRolloffMode.Linear; suara.dopplerLevel = 0f; suara.priority = 20;
            }
            suara.pitch = Random.Range(0.68f, 0.78f) / (kaliSuara > 1f ? 1.18f : 1f); // lebih berat daripada roar ukuran manusia
            suara.PlayOneShot(roar, volume);
        }

        void Update()
        {
            Camera cam = Camera.main;
            if (cam == null || model == null) return;
            if (skala == Vector3.zero) skala = model.localScale;
            Vector3 d = cam.transform.position - transform.position; d.y = 0f;
            float jarak = d.magnitude, dt = Time.deltaTime;
            if (jarak > 700f) return;
            waktu += dt;
            if (mengaum && jarak < jarakRoar && Time.time > lagi && Time.time > globalJeda && Vector3.Dot(cam.transform.forward, -d) > 0f) Aum();
            float mau = Mathf.Clamp(Vector3.SignedAngle(transform.forward, d, Vector3.up), -26f, 26f);
            toleh = Mathf.Lerp(toleh, mau, 1f - Mathf.Exp(-1.6f * dt));
            float a = Halus(waktu / 0.5f) * (1f - Halus((waktu - 2.2f) / 0.9f)), t = Time.time;
            float getar = a * (Mathf.Sin(t * 58f) * 0.6f + Mathf.Sin(t * 41f) * 0.4f);
            model.localRotation = Quaternion.Euler(Mathf.Sin(t * 0.7f + fase) * 1.6f - 11f * a + getar * 0.7f, toleh + getar * 0.9f, Mathf.Sin(t * 0.5f + fase) * 1.8f);
            model.localPosition = new Vector3(0f, Mathf.Sin(t * (kaliSuara > 1f ? 0.45f : 0.8f) + fase * 2f) * apung, 0f);
            model.localScale = skala * (1f + 0.055f * a);
        }

        static float Halus(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
    }
}
