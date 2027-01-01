using UnityEngine;

namespace StuntCharacters
{
    /// Badan pengendara ikut hidup: pinggul bergeser ke arah belokan, badan merunduk saat ngebut, berdiri di pijakan saat terbang,
    /// meredam saat mendarat, dan kepala melihat ke arah belokan. Tangan tetap di setang dan kaki tetap di pijakan (IK).
    /// Dipasang otomatis oleh BikeRider. Ditulis sesudah animasi, jadi berlaku untuk semua karakter.
    [DefaultExecutionOrder(550)]
    public class GayaPengendara : MonoBehaviour
    {
        [Range(0f, 1.5f)] public float kuat = 1f;

        BikeRider r;
        Transform pinggul, leher, kepala;
        readonly Transform[] punggung = new Transform[3];
        readonly Transform[] paha = new Transform[2], betis = new Transform[2], kaki = new Transform[2], lengan = new Transform[2], siku = new Transform[2], tangan = new Transform[2];
        float bobot, miring, runduk, dorong, toleh, angkat, lajuAngkat, udara;
        bool ditulis, siap;
        Vector3 hasil;

        void Awake() { Cari(); }
        void OnEnable() { bobot = miring = runduk = dorong = toleh = angkat = lajuAngkat = udara = 0f; ditulis = false; }

        void Cari()
        {
            siap = true; r = GetComponent<BikeRider>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
                switch (t.name)
                {
                    case "Hips": pinggul = t; break; case "Spine": punggung[0] = t; break; case "Spine1": punggung[1] = t; break; case "Spine2": punggung[2] = t; break;
                    case "Neck": leher = t; break; case "Head": kepala = t; break;
                    case "LeftUpLeg": paha[0] = t; break; case "RightUpLeg": paha[1] = t; break; case "LeftLeg": betis[0] = t; break; case "RightLeg": betis[1] = t; break; case "LeftFoot": kaki[0] = t; break; case "RightFoot": kaki[1] = t; break;
                    case "LeftArm": lengan[0] = t; break; case "RightArm": lengan[1] = t; break; case "LeftForeArm": siku[0] = t; break; case "RightForeArm": siku[1] = t; break; case "LeftHand": tangan[0] = t; break; case "RightHand": tangan[1] = t; break;
                }
        }

        void LateUpdate()
        {
            if (!siap) Cari();
            StuntBike b = r != null ? r.bike : null; float dt = Time.deltaTime;
            bobot = b != null && r.OnBike && !r.Jatuh ? Mathf.MoveTowards(bobot, 1f, dt * 2.2f) : 0f;
            if (bobot <= 0f || pinggul == null || paha[0] == null || tangan[0] == null || siku[0] == null) { ditulis = false; return; }

            // ---------- gaya yang dirasakan badan, semuanya dihaluskan
            float s = b.size, laju = Mathf.Abs(b.Speed);
            miring = Mathf.Lerp(miring, Mathf.Clamp(b.Kemiringan / 30f, -1.4f, 1.4f), Halus(6.5f, dt));
            runduk = Mathf.Lerp(runduk, Mathf.InverseLerp(13f, 30f, laju), Halus(2.6f, dt));
            dorong = Mathf.Lerp(dorong, Mathf.Clamp(b.Percepatan / 14f, -1.6f, 1f), Halus(5f, dt));
            toleh = Mathf.Lerp(toleh, b.SmoothTurn, Halus(5f, dt));
            udara = Mathf.Lerp(udara, b.DiTanah ? 0f : 1f, Halus(b.DiTanah ? 9f : 4.5f, dt));
            lajuAngkat -= b.AmbilBenturan() * 0.05f;
            for (float sisa = Mathf.Min(dt, 0.1f); sisa > 0f; sisa -= 0.01f) { float h = Mathf.Min(sisa, 0.01f); lajuAngkat += (-angkat * 170f - lajuAngkat * 17f) * h; angkat += lajuAngkat * h; }
            angkat = Mathf.Clamp(angkat, -0.17f, 0.08f);

            // di luar layar Animator berhenti menulis tulang: jangan menumpuk pose di atas pose sebelumnya
            if (ditulis && (pinggul.localPosition - hasil).sqrMagnitude < 1e-12f) return;
            float w = Mathf.SmoothStep(0f, 1f, bobot) * kuat;
            Vector3 kanan = transform.right, depan = transform.forward, atas = transform.up;
            Vector3 t0 = tangan[0].position, t1 = tangan[1].position, k0 = kaki[0].position, k1 = kaki[1].position;
            Quaternion rt0 = tangan[0].rotation, rt1 = tangan[1].rotation, rk0 = kaki[0].rotation, rk1 = kaki[1].rotation;

            // ---------- pinggul
            float getar = Mathf.Sin(Time.time * 31f) * 0.003f * Mathf.InverseLerp(6f, 28f, laju) * (1f - udara);
            pinggul.position += w * s * (kanan * (0.10f * miring) + atas * (0.001f + getar + angkat + 0.10f * udara - 0.012f * Mathf.Abs(miring)) + depan * (-0.035f * runduk + 0.03f * dorong * -1f - 0.05f * udara));
            Putar(pinggul, depan, -5f * miring * w); Putar(pinggul, atas, 5f * toleh * w);

            // ---------- punggung: merunduk saat ngebut, tegak saat mengerem, condong ke dalam belokan
            float bungkuk = (11f * runduk + 5f * Mathf.Max(0f, dorong) + 9f * Mathf.Min(0f, dorong) + 9f * udara - 85f * angkat) * w;
            for (int i = 0; i < 3; i++) if (punggung[i] != null) { Putar(punggung[i], kanan, bungkuk / 3f); Putar(punggung[i], depan, -2.6f * miring * w); Putar(punggung[i], atas, 2.2f * toleh * w); }

            // ---------- kepala: mata tetap mendatar dan melihat ke arah belokan
            float tegak = Mathf.Clamp(b.Kemiringan + 13f * miring, -42f, 42f) * 0.62f * w, pandang = 19f * toleh * w;
            if (leher != null) { Putar(leher, depan, tegak * 0.4f); Putar(leher, atas, pandang * 0.4f); Putar(leher, kanan, -bungkuk * 0.45f); }
            if (kepala != null) { Putar(kepala, depan, tegak * 0.6f); Putar(kepala, atas, pandang * 0.6f); Putar(kepala, kanan, -bungkuk * 0.45f); }

            // ---------- tangan kembali ke setang, kaki kembali ke pijakan
            IK(lengan[0], siku[0], tangan[0], t0, rt0); IK(lengan[1], siku[1], tangan[1], t1, rt1);
            IK(paha[0], betis[0], kaki[0], k0, rk0); IK(paha[1], betis[1], kaki[1], k1, rk1);
            hasil = pinggul.localPosition; ditulis = true;
        }

        static float Halus(float k, float dt) { return 1f - Mathf.Exp(-k * dt); }
        static void Putar(Transform t, Vector3 sumbu, float derajat) { t.rotation = Quaternion.AngleAxis(derajat, sumbu) * t.rotation; }

        /// IK dua tulang, arah tekukan lutut atau siku mengikuti pose animasinya
        static void IK(Transform a, Transform b, Transform c, Vector3 ke, Quaternion putaran)
        {
            Vector3 ab = b.position - a.position, bc = c.position - b.position, ac = c.position - a.position; float la = ab.magnitude, lb = bc.magnitude;
            Vector3 sumbu = Vector3.Cross(ac, ab);
            if (sumbu.sqrMagnitude > 1e-10f && la > 1e-4f && lb > 1e-4f)
            {
                sumbu.Normalize(); float d = Mathf.Clamp((ke - a.position).magnitude, Mathf.Abs(la - lb) + 0.001f, (la + lb) * 0.999f);
                float sudutA0 = Vector3.Angle(ac, ab), sudutB0 = Vector3.Angle(-ab, bc);
                float sudutA1 = Mathf.Acos(Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f)) * Mathf.Rad2Deg, sudutB1 = Mathf.Acos(Mathf.Clamp((la * la + lb * lb - d * d) / (2f * la * lb), -1f, 1f)) * Mathf.Rad2Deg;
                b.rotation = Quaternion.AngleAxis(sudutB1 - sudutB0, sumbu) * b.rotation; a.rotation = Quaternion.AngleAxis(sudutA1 - sudutA0, sumbu) * a.rotation;
            }
            a.rotation = Quaternion.FromToRotation(c.position - a.position, ke - a.position) * a.rotation; c.rotation = putaran;
        }
    }
}
