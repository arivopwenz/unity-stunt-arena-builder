using StuntCharacters;
using UnityEngine;

namespace StuntSuara
{
    /// Angin, laut, langkah kaki, konfeti pembuka. F7 = hitung mundur 3-2-1-GO.
    public class SuaraLatar : MonoBehaviour
    {
        public BikeRider pemain;
        public AudioClip angin, laut, langkah, konfeti, hitung, hitungGo;
        [Range(0f, 1f)] public float volumeAngin = 0.35f, volumeLaut = 0.16f, volumeLangkah = 0.45f;
        AudioSource a, l, efek;
        Vector3 posKamera, posPemain;
        float laju, tempuh, mulai;
        int hitungan = -1;

        void OnEnable()
        {
            if (efek == null) { a = Buat(angin, true); l = Buat(laut, true); efek = Buat(null, false); }
            efek.volume = 1f; a.Play(); l.Play();
            posKamera = transform.position; posPemain = pemain != null ? pemain.transform.position : Vector3.zero;
            hitungan = -1; laju = tempuh = 0f;
            efek.PlayOneShot(konfeti, 0.7f);
        }

        AudioSource Buat(AudioClip k, bool ulang)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.clip = k; s.loop = ulang; s.playOnAwake = false; s.spatialBlend = 0f; s.volume = 0f; s.priority = 5;
            return s;
        }

        /// Hitung mundur 3-2-1-GO (juga F7)
        public void MulaiHitung() { if (hitungan < 0) { hitungan = 0; mulai = Time.time; } }

        void OnGUI()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F7 && hitungan < 0) { hitungan = 0; mulai = Time.time; e.Use(); }
        }

        void Update()
        {
            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            laju = Mathf.Lerp(laju, Mathf.Min(60f, (transform.position - posKamera).magnitude / dt), 1f - Mathf.Exp(-4f * dt));
            posKamera = transform.position;
            float k = Mathf.Clamp01(laju / 30f);
            a.volume = volumeAngin * (0.15f + 0.85f * k); a.pitch = 0.8f + 0.55f * k;
            l.volume = volumeLaut * Mathf.Lerp(2f, 0.5f, Mathf.Clamp01(transform.position.y / 120f));

            if (hitungan >= 0 && Time.time >= mulai + hitungan)
            {
                efek.pitch = 1f;
                efek.PlayOneShot(hitungan < 3 ? hitung : hitungGo, 0.8f);
                hitungan = hitungan < 3 ? hitungan + 1 : -1;
            }

            if (pemain != null)
            {
                Vector3 g = pemain.transform.position - posPemain; g.y = 0f;
                posPemain = pemain.transform.position;
                if (!pemain.OnBike && g.magnitude < 1f) tempuh += g.magnitude; else tempuh = 0f;
                if (tempuh > 0.85f) { tempuh = 0f; efek.pitch = Random.Range(0.9f, 1.12f); efek.PlayOneShot(langkah, volumeLangkah); }
            }
        }
    }
}
