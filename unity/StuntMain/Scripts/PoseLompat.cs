using StuntCharacters;
using UnityEngine;

namespace StuntMain
{
    /// Animasi lompat, jatuh, dan mendarat langsung pada tulang, jadi berlaku untuk semua karakter dengan nama tulang yang sama.
    [DefaultExecutionOrder(500)]
    public class PoseLompat : MonoBehaviour
    {
        BikeRider r;
        Transform pinggul, dada, kepala;
        readonly Transform[] paha = new Transform[2], betis = new Transform[2], kaki = new Transform[2], lengan = new Transform[2], siku = new Transform[2];
        float naik, jatuh, darat, tenggelam, panjang;

        void Awake()
        {
            r = GetComponent<BikeRider>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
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
                }
            }
            if (paha[0] != null && betis[0] != null && kaki[0] != null)
                panjang = Vector3.Distance(paha[0].position, betis[0].position) + Vector3.Distance(betis[0].position, kaki[0].position);
        }

        void OnEnable() { naik = jatuh = darat = tenggelam = 0f; }

        void LateUpdate()
        {
            if (r == null || pinggul == null || paha[0] == null || r.Jatuh) return;
            float dt = Time.deltaTime;
            bool udara = r.DiUdara && !r.OnBike && !r.Busy;
            float tm = Time.time - r.SaatMendarat;
            // jongkok singkat saat mendarat, makin tinggi jatuhnya makin dalam
            float sasaranDarat = !udara && !r.OnBike && tm < 0.42f ? Mathf.Sin(Mathf.Clamp01(tm / 0.42f) * Mathf.PI) * Mathf.Clamp01(r.KerasMendarat / 11f) : 0f;
            naik = Mathf.MoveTowards(naik, udara && r.LajuTegak > -1.5f && !r.Tenggelam ? 1f : 0f, dt * 7f);
            jatuh = Mathf.MoveTowards(jatuh, udara && r.LajuTegak <= -1.5f && !r.Tenggelam ? 1f : 0f, dt * 4.5f);
            tenggelam = Mathf.MoveTowards(tenggelam, r.Tenggelam ? 1f : 0f, dt * 3f);
            darat = Mathf.Lerp(darat, sasaranDarat, 1f - Mathf.Exp(-30f * dt));
            if (naik + jatuh + darat + tenggelam < 0.002f) return;

            Vector3 kanan = transform.right, depan = transform.forward;
            float a = Halus(naik), b = Halus(jatuh), c = darat, d = Halus(tenggelam);
            float kejar = Mathf.Sin(Time.time * 11f), pelan = Mathf.Sin(Time.time * 3.2f);
            float jongkok = 46f * c;
            pinggul.position -= transform.up * (panjang * (1f - Mathf.Cos(jongkok * Mathf.Deg2Rad)));
            Putar(pinggul, kanan, 6f * a + 10f * c - 8f * d);
            if (dada != null) Putar(dada, kanan, -8f * a + 10f * b + 20f * c);
            if (kepala != null) Putar(kepala, kanan, -6f * a + 12f * b - 14f * c - 18f * d);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, ayun = i == 0 ? kejar : -kejar, ayunP = i == 0 ? pelan : -pelan;
                // naik: satu lutut terangkat lebih tinggi; jatuh: kaki mengayuh; mendarat: jongkok
                Putar(paha[i], kanan, -(i == 0 ? 62f : 24f) * a - (22f + 22f * ayun) * b - jongkok - 10f * c - (14f + 16f * ayunP) * d);
                Putar(betis[i], kanan, (i == 0 ? 82f : 46f) * a + (46f - 18f * ayun) * b + 2f * jongkok + (30f - 14f * ayunP) * d);
                if (kaki[i] != null) Putar(kaki[i], kanan, 26f * a + 18f * b - jongkok + 24f * d);
                // tangan: diayun ke atas saat naik, terbuka dan melambai saat jatuh
                Putar(lengan[i], kanan, -(i == 0 ? 96f : 118f) * a - (30f + 34f * ayun) * b + 34f * c - 60f * d);
                Putar(lengan[i], depan, s * (18f * a + (72f + 14f * ayun) * b + 14f * c + (66f + 12f * ayunP) * d));
                if (siku[i] != null) Putar(siku[i], kanan, -34f * a - 38f * b - 30f * c - 24f * d);
            }
        }

        static float Halus(float x) { return x * x * (3f - 2f * x); }
        static void Putar(Transform t, Vector3 sumbu, float derajat) { t.rotation = Quaternion.AngleAxis(derajat, sumbu) * t.rotation; }
    }
}
