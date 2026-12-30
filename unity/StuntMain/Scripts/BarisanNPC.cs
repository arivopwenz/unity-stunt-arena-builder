using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Mengatur semua NPC: yang jauh memakai model diam yang sangat ringan, yang dekat beranimasi dan bisa jadi ragdoll.
    public class BarisanNPC : MonoBehaviour
    {
        [Tooltip("Jarak (m) NPC mulai beranimasi")] public float jarakDekat = 70f;
        public AudioClip tabrak, jatuh, teriak;
        [Range(0f, 1f)] public float volume = 0.7f;

        NPC[] semua;
        GantiKarakter ganti;
        AudioSource[] suara;
        int giliran, saluran;
        float jedaTabrak, jedaTeriak;

        public int Jatuh { get { int n = 0; if (semua != null) foreach (NPC x in semua) if (!x.Berdiri) n++; return n; } }

        void Start()
        {
            semua = GetComponentsInChildren<NPC>(true);
            if (Camera.main != null) ganti = Camera.main.GetComponent<GantiKarakter>();
            if (suara == null || suara.Length == 0 || suara[0] == null)
            {
                suara = new AudioSource[5];
                for (int i = 0; i < suara.Length; i++)
                {
                    AudioSource s = suara[i] = new GameObject("Suara NPC").AddComponent<AudioSource>();
                    s.transform.SetParent(transform, false);
                    s.playOnAwake = false; s.spatialBlend = 0.85f; s.minDistance = 7f; s.maxDistance = 120f; s.rolloffMode = AudioRolloffMode.Linear; s.dopplerLevel = 0f;
                }
            }
            foreach (NPC x in semua) x.Siap(this);
        }

        public void Terkena(Vector3 p, float laju, bool keras)
        {
            if (jedaTabrak <= 0f)
            {
                jedaTabrak = 0.05f;
                Bunyi(keras ? tabrak : jatuh, p, Mathf.Clamp01(0.25f + laju / 30f), Random.Range(0.75f, 1.05f));
            }
            if (jedaTeriak <= 0f) { jedaTeriak = Random.Range(0.5f, 0.9f); Bunyi(teriak, p, 0.4f, Random.Range(0.85f, 1.15f)); }
        }

        void Bunyi(AudioClip k, Vector3 p, float v, float nada)
        {
            if (k == null) return;
            saluran = (saluran + 1) % suara.Length;
            AudioSource s = suara[saluran];
            s.Stop(); s.transform.position = p; s.clip = k; s.pitch = nada; s.volume = v * volume; s.Play();
        }

        void Update()
        {
            if (semua == null || semua.Length == 0) return;
            float dt = Time.deltaTime;
            jedaTabrak -= dt; jedaTeriak -= dt;
            Camera cam = Camera.main;
            Vector3 mata = cam != null ? cam.transform.position : Vector3.zero;
            // bergiliran supaya tidak tersendat saat satu barisan masuk jarak dekat
            for (int i = 0; i < 6; i++)
            {
                giliran = (giliran + 1) % semua.Length;
                NPC x = semua[giliran];
                float d = (x.transform.position - mata).magnitude;
                x.Tampilkan(d < (x.TampilDekat ? jarakDekat * 1.12f : jarakDekat));
            }
            BikeRider p = ganti != null ? ganti.Pemain : null;
            bool kaki = p != null && p.isActiveAndEnabled && !p.OnBike && !p.Busy && !p.Jatuh;
            Vector3 pos = kaki ? p.transform.position : Vector3.zero;
            for (int i = 0; i < semua.Length; i++)
            {
                NPC x = semua[i];
                if (x.Sekarang != NPC.Keadaan.Baris) { x.Jalankan(dt); x.DekatLensa(mata); }
                if (!kaki || !x.Berdiri) continue;
                Vector3 d = x.transform.position - pos;
                if (Mathf.Abs(d.y) > 1.8f) continue;
                d.y = 0f;
                if (d.sqrMagnitude < (x.jari + 0.35f) * (x.jari + 0.35f) && p.LajuJalan > 0.3f)
                    x.Jatuhkan(d.normalized * (1.4f + p.LajuJalan * 1.1f) + Vector3.up * 0.4f, pos + Vector3.up * 1.2f, false);
            }
        }
    }
}
