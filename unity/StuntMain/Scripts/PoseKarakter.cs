using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Roar (membusung lalu mengaum) untuk semua karakter dan NPC, dan idle Karakter7 dengan kedua tangan terjulur ke depan.
    /// Ditulis langsung ke tulang sesudah animasi, jadi cocok untuk semua karakter.
    [DefaultExecutionOrder(450)]
    public class PoseKarakter : MonoBehaviour
    {
        [Tooltip("Idle menyeramkan: tangan terjulur ke depan")] public bool tanganDepan;
        public const float LamaRoar = 2.9f;

        BikeRider r;
        Ragdoll tubuh;
        CharacterMotion gerak;
        Transform pinggul, dada, kepala;
        readonly Transform[] paha = new Transform[2], betis = new Transform[2], kaki = new Transform[2], lengan = new Transform[2], siku = new Transform[2], tangan = new Transform[2];
        float seram, waktu = 99f, panjang, fase;
        bool siap, ditulis;
        Vector3 hasil;

        /// Dipakai NPC: sedang berjalan kembali ke barisan
        public bool Berjalan { get; set; }
        public bool SedangRoar { get { return waktu < LamaRoar; } }

        public void Roar(float tunda) { if (waktu > LamaRoar) waktu = -tunda; }

        void Awake() { Cari(); }
        void OnEnable() { waktu = 99f; seram = 0f; ditulis = false; }

        void Cari()
        {
            if (siap && pinggul != null) return;
            siap = true;
            r = GetComponent<BikeRider>(); tubuh = GetComponent<Ragdoll>(); gerak = GetComponent<CharacterMotion>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "Hips": pinggul = t; break;
                    case "Spine1": case "Spine": if (dada == null || t.name == "Spine1") dada = t; break;
                    case "Head": kepala = t; break;
                    case "LeftUpLeg": paha[0] = t; break; case "RightUpLeg": paha[1] = t; break;
                    case "LeftLeg": betis[0] = t; break; case "RightLeg": betis[1] = t; break;
                    case "LeftFoot": kaki[0] = t; break; case "RightFoot": kaki[1] = t; break;
                    case "LeftArm": lengan[0] = t; break; case "RightArm": lengan[1] = t; break;
                    case "LeftForeArm": siku[0] = t; break; case "RightForeArm": siku[1] = t; break;
                    case "LeftHand": tangan[0] = t; break; case "RightHand": tangan[1] = t; break;
                }
            if (paha[0] != null) panjang = Vector3.Distance(paha[0].position, betis[0].position) + Vector3.Distance(betis[0].position, kaki[0].position);
            fase = Mathf.Repeat(transform.position.x * 1.3f + transform.position.z * 0.7f, 6.28f);
        }

        void LateUpdate()
        {
            Cari();
            float dt = Time.deltaTime;
            waktu += dt;
            if (pinggul == null || dada == null || (tubuh != null && (tubuh.Aktif || tubuh.Bangkit))) { seram = 0f; if (waktu >= 0f) waktu = 99f; return; }
            bool berdiri = r == null || (!r.OnBike && !r.Busy && !r.Jatuh && !r.DiUdara);
            bool diam = berdiri && !Berjalan && (gerak == null || gerak.motion == MotionType.Idle);
            seram = Mathf.MoveTowards(seram, tanganDepan && diam ? 1f : 0f, dt * 2.2f);
            float tarik = 0f, aum = 0f;
            if (berdiri && waktu > 0f && waktu < LamaRoar)
            {
                tarik = Lengkung(waktu / 0.42f) * (1f - Lengkung((waktu - 0.42f) / 0.22f));
                aum = Lengkung((waktu - 0.38f) / 0.24f) * (1f - Lengkung((waktu - 2.1f) / 0.8f));
            }
            // di luar layar Animator berhenti menulis tulang: jangan menumpuk pose di atas pose sebelumnya
            if (ditulis && (pinggul.localPosition - hasil).sqrMagnitude < 1e-12f) return;
            ditulis = false;
            if (seram + tarik + aum < 0.002f) return;

            Vector3 kanan = transform.right, depan = transform.forward, atas = transform.up;
            float tm = Time.time, g1 = Mathf.Sin(tm * 1.9f + fase), g2 = Mathf.Sin(tm * 1.3f + fase * 2f), sv = Lengkung(seram) * (1f - aum) * (1f - tarik * 0.6f);
            float getar = aum * (Mathf.Sin(tm * 71f + fase) * 0.6f + Mathf.Sin(tm * 47f) * 0.4f);

            float q = 15f * sv + 9f * tarik + 21f * aum;
            pinggul.position -= atas * (panjang * (1f - Mathf.Cos(q * Mathf.Deg2Rad)));
            for (int i = 0; i < 2; i++)
            {
                float m = i == 0 ? -1f : 1f;
                Putar(paha[i], kanan, -q); Putar(paha[i], depan, m * 9f * aum); Putar(betis[i], kanan, 2f * q); Putar(kaki[i], kanan, -q);
            }
            Putar(dada, kanan, (15f + 2.5f * g1) * sv - 16f * tarik + 13f * aum + getar * 1.4f);
            Putar(dada, atas, 5f * g2 * sv + getar * 1.2f);
            if (kepala != null)
            {
                Putar(kepala, kanan, -13f * sv + 12f * tarik - 30f * aum + getar * 2.6f);
                Putar(kepala, depan, 11f * g2 * sv); Putar(kepala, atas, getar * 2.4f);
            }
            for (int i = 0; i < 2; i++)
            {
                float m = i == 0 ? -1f : 1f, w = i == 0 ? g1 : g2;
                Vector3 luar = kanan * m;
                if (sv > 0f)
                {
                    // lengan lurus ke depan setinggi dada, siku menekuk, jari menggantung seperti cakar
                    Arah(lengan[i], siku[i], depan * 0.88f + luar * 0.30f - atas * (0.16f - 0.10f * w), sv);
                    Arah(siku[i], tangan[i], depan * 0.90f - luar * 0.10f + atas * (0.34f + 0.12f * w), sv);
                    Condong(tangan[i], kanan, (34f + 10f * w) * sv);
                }
                if (tarik > 0f)
                {
                    Arah(lengan[i], siku[i], luar * 0.55f - atas * 0.75f - depan * 0.35f, tarik * 0.8f);
                    Arah(siku[i], tangan[i], depan * 0.8f - luar * 0.35f + atas * 0.45f, tarik * 0.8f);
                }
                if (aum > 0f)
                {
                    Arah(lengan[i], siku[i], luar * 0.80f - atas * 0.52f + depan * 0.18f, aum);
                    Arah(siku[i], tangan[i], luar * 0.42f + depan * 0.62f + atas * 0.30f, aum);
                    Putar(lengan[i], depan, getar * 2.2f);
                }
            }
            hasil = pinggul.localPosition; ditulis = true;
        }

        static float Lengkung(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static void Putar(Transform t, Vector3 sumbu, float derajat) { if (t != null) t.rotation = Quaternion.AngleAxis(derajat, sumbu) * t.rotation; }
        static void Condong(Transform t, Vector3 sumbu, float derajat) { Putar(t, sumbu, derajat); }
        static void Arah(Transform t, Transform anak, Vector3 ke, float w)
        {
            if (t == null || anak == null) return;
            t.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(anak.position - t.position, ke), w) * t.rotation;
        }
    }
}
