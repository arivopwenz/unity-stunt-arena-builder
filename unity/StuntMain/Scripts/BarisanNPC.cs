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
        [Tooltip("Teriakan pendek saat ditabrak, dipilih acak")] public AudioClip[] kaget;
        public AudioClip roarKarakter2, roarKarakter7;
        [Tooltip("Jarak (m) NPC mengaum saat pahlawan datang")] public float jarakRoar = 34f;
        float jedaRoar;
        int kagetLama = -1;

        /// Semua NPC di sekitar titik mengaum.
        public void RoarSemua(Vector3 pusat, float jari, float tunda)
        {
            if (semua == null) return;
            bool v = false; int n = 0;
            foreach (NPC x in semua)
            {
                if (!x.Berdiri || (x.transform.position - pusat).sqrMagnitude > jari * jari) continue;
                x.Tampilkan(true);
                if (x.pose != null) x.pose.Roar(tunda + Random.Range(0f, 0.45f));
                x.RoarLagi = Time.time + 14f; v = x.karakter7; n++;
            }
            if (n > 0) StartCoroutine(SuaraRoar(v ? roarKarakter7 : roarKarakter2, pusat, tunda + 0.3f));
        }

        System.Collections.IEnumerator SuaraRoar(AudioClip k, Vector3 p, float tunda)
        {
            yield return new WaitForSeconds(tunda);
            Bunyi(k, p + Vector3.up * 2f, 1.25f, Random.Range(0.95f, 1.03f));
            yield return new WaitForSeconds(0.16f);
            Bunyi(k, p + Vector3.up * 2f + Vector3.right * 3f, 0.8f, Random.Range(1.08f, 1.18f));
        }

        [Tooltip("Motor yang ngebut ikut menyapu NPC sejauh ini di kiri dan kanannya (m)")] public float sapuMotor = 2.1f;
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
            if (suara == null || suara.Length < 14 || suara[0] == null)
            {
                suara = new AudioSource[14];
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
            if (jedaTeriak <= 0f && kaget != null && kaget.Length > 0)
            {
                // panik beruntun, tidak pernah klip yang sama dua kali berturut-turut
                jedaTeriak = Random.Range(0.10f, 0.28f);
                int i = Random.Range(0, kaget.Length); if (i == kagetLama) i = (i + 1) % kaget.Length; kagetLama = i;
                Bunyi(kaget[i], p, 0.95f, Random.Range(0.74f, 0.96f));
                if (Random.value < 0.12f) Bunyi(teriak, p, 0.45f, Random.Range(0.85f, 1.1f));
            }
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
            jedaTabrak -= dt; jedaTeriak -= dt; jedaRoar -= dt;
            Camera cam = Camera.main;
            Vector3 mata = cam != null ? cam.transform.position : Vector3.zero;
            // bergiliran supaya tidak tersendat saat satu barisan masuk jarak dekat
            for (int i = 0; i < 6; i++)
            {
                giliran = (giliran + 1) % semua.Length;
                NPC x = semua[giliran];
                float d = (x.transform.position - mata).magnitude;
                x.Tampilkan(d < (x.TampilDekat ? jarakDekat * 1.12f : jarakDekat) * x.kaliDekat);
            }
            BikeRider p = ganti != null ? ganti.Pemain : null;
            bool kaki = p != null && p.isActiveAndEnabled && !p.OnBike && !p.Busy && !p.Jatuh;
            Vector3 pos = kaki ? p.transform.position : Vector3.zero;
            // pahlawan datang: barisan mengaum
            if (p != null && p.isActiveAndEnabled && p.playerControlled && jedaRoar <= 0f)
            {
                Vector3 h = p.OnBike ? p.bike.transform.position : p.transform.position;
                float jr = jarakRoar + (p.OnBike ? p.bike.Kecepatan.magnitude * 0.55f : 0f);
                foreach (NPC x in semua)
                    if (x.Sekarang == NPC.Keadaan.Baris && Time.time > x.RoarLagi && (x.transform.position - h).sqrMagnitude < jr * jr) { jedaRoar = 1.5f; RoarSemua(x.transform.position, 24f, 0f); break; }
            }
            // motor menerjang lurus: yang di kiri dan kanan jalur ikut terpental, tidak perlu ditabrak satu per satu
            if (p != null && p.isActiveAndEnabled && p.OnBike && p.bike != null && !p.bike.Rebahan)
            {
                Vector3 v = p.bike.Kecepatan, m = p.bike.transform.position, arah = v.normalized, kanan = Vector3.Cross(Vector3.up, arah); float laju = v.magnitude, lebar = sapuMotor * Mathf.InverseLerp(5f, 15f, laju) * Mathf.Lerp(0.9f, 1.15f, p.bike.size - 0.5f);
                if (lebar > 0.3f)
                    foreach (NPC x in semua)
                    {
                        if (!x.Berdiri) continue; Vector3 d = x.transform.position - m; if (Mathf.Abs(d.y) > 2.5f) continue;
                        float maju = Vector3.Dot(d, arah), sisi = Vector3.Dot(d, kanan); if (maju < -0.8f || maju > 1.5f || Mathf.Abs(sisi) > lebar) continue;
                        x.Jatuhkan(v * Random.Range(0.5f, 0.8f) + kanan * (Mathf.Sign(sisi) * laju * Random.Range(0.22f, 0.4f)) + Vector3.up * (1.2f + laju * Random.Range(0.10f, 0.22f)), x.transform.position + Vector3.up * 1.1f - kanan * Mathf.Sign(sisi) * 0.4f, true);
                    }
            }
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
