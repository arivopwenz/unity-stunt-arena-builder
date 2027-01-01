using System;
using System.Collections.Generic;
using StuntCharacters;
using StuntSuara;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StuntMain
{
    /// Film pembukaan: drone semua rintangan, roar, stage pelan-pelan, rintangan kecepatan normal, lalu para pahlawan di start pelan-pelan.
    /// O = putar (ulang) film. Spasi / Enter / Esc = lewati. Di .exe diputar otomatis sekali di awal.
    [DefaultExecutionOrder(1200)]
    public class FilmPembuka : MonoBehaviour
    {
        [Tooltip("Putar otomatis saat .exe dibuka")] public bool otomatis = true;
        public AudioClip roarKarakter2, roarKarakter7, roarKarakter6;
        [HideInInspector] public Vector3[] jalur, lihat;
        public float detikDrone = 34f;
        [Range(0f, 1f)] public float volumeRoar = 0.9f;
        /// Hanya untuk tes
        [NonSerialized] public float percepat = 1f;

        class Shot { public string nama; public float lama; public Action mulai; public Action<float, float> gerak; }
        readonly List<Shot> shot = new List<Shot>();

        public bool Aktif { get; private set; }
        public int Ke { get; private set; }
        public int Jumlah { get { return shot.Count; } }
        public string Nama { get { return Aktif && Ke < shot.Count ? shot[Ke].nama : ""; } }
        public float Maju { get; private set; }

        Camera cam;
        KameraStunt ikut; KameraBebas bebas; GantiKarakter ganti; NyawaPemain nyawa; BarisanNPC npc;
        AudioSource suara;
        float t, gelap;
        bool sudahOtomatis, roarSudah;
        Texture2D putih;
        GUIStyle gaya;
        float[] panjang;

        void OnEnable()
        {
            cam = GetComponent<Camera>(); ikut = GetComponent<KameraStunt>(); bebas = GetComponent<KameraBebas>();
            ganti = GetComponent<GantiKarakter>(); nyawa = GetComponent<NyawaPemain>();
            Aktif = false; sudahOtomatis = false; percepat = 1f; gelap = 0f; Ke = 0;
        }

        void Update()
        {
            Keyboard k = Keyboard.current;
            if (!Aktif)
            {
                if (!Application.isEditor && otomatis && !sudahOtomatis && Pemanasan.Selesai)
                {
                    sudahOtomatis = true;
                    string[] arg = Environment.GetCommandLineArgs();
                    if (Array.IndexOf(arg, "-tesfps") < 0 && Array.IndexOf(arg, "-tanpafilm") < 0) Mulai();
                }
                else if (k != null && k.oKey.wasPressedThisFrame) Mulai();
                return;
            }
            if (k != null && (k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame)) Selesai();
        }

        // ------------------------------------------------------------ mulai dan selesai
        public void Mulai()
        {
            if (Aktif || ganti == null || (nyawa != null && nyawa.Mati)) return;
            if (bebas != null && bebas.Aktif) bebas.Keluar();
            npc = FindAnyObjectByType<BarisanNPC>();
            if (suara == null) { suara = gameObject.AddComponent<AudioSource>(); suara.playOnAwake = false; suara.spatialBlend = 0f; suara.priority = 0; }
            ganti.KeStart();
            ganti.Pemain.Lepas();
            ikut.enabled = false; ganti.enabled = false; if (nyawa != null) nyawa.enabled = false; if (bebas != null) bebas.enabled = false;
            BikeRider.ArahJalan = float.NaN;
            Jajar(true);
            Susun();
            Aktif = true; Ke = -1; Berikut();
        }

        public void Selesai()
        {
            if (!Aktif) return;
            Aktif = false;
            Jajar(false);
            ikut.enabled = true; ganti.enabled = true; if (nyawa != null) nyawa.enabled = true; if (bebas != null) bebas.enabled = true;
            ganti.KeStart();
            gelap = 1f;
            SuaraLatar l = GetComponent<SuaraLatar>();
            if (l != null) l.MulaiHitung(); // 3-2-1-GO
        }

        /// Kesepuluh pahlawan berjajar di platform start, menghadap kamera.
        void Jajar(bool ya)
        {
            BikeRider[] s = ganti.karakter;
            for (int i = 0; i < s.Length; i++)
            {
                BikeRider b = s[i];
                if (ya)
                {
                    b.playerControlled = false;
                    b.bike.gameObject.SetActive(false);
                    b.transform.SetParent(null, true);
                    b.transform.SetPositionAndRotation(Tempat(i), Quaternion.Euler(0f, 180f, 0f)); // menghadap matahari
                    b.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    b.gameObject.SetActive(true);
                    b.GetComponent<CharacterMotion>().motion = MotionType.Idle;
                }
                else
                {
                    b.playerControlled = true;
                    b.gameObject.SetActive(i == ganti.aktif);
                    b.bike.gameObject.SetActive(i == ganti.aktif);
                }
            }
        }

        [Tooltip("Urutan pahlawan dari kiri ke kanan, beda tiap map")] public int[] urut = { 4, 2, 7, 1, 9, 6, 5, 0, 3, 8 };
        [Tooltip("0 = sebaris, 1 = anak panah, 2 = setengah lingkaran, 3 = dua baris")] public int formasi;
        Vector3 Tempat(int karakter)
        {
            int u = Mathf.Max(0, Array.IndexOf(urut, karakter));
            float x = (u - 4.5f) * 2.7f;
            return new Vector3(x, 150f, Garis(x) - (formasi == 3 && u % 2 == 1 ? 1.7f : 0f));
        }
        float Garis(float x) { float a = Mathf.Abs(x); return formasi == 1 ? -33f + a * 0.34f : formasi == 2 ? -30f - x * x * 0.022f : -30f - a * 0.12f; }

        // ------------------------------------------------------------ daftar shot
        void Susun()
        {
            shot.Clear();
            HitungJalur();
            // 1. drone view seluruh rintangan
            Tambah("Drone seluruh rintangan", detikDrone, null, (u, w) => { Vector3 p, l; Jalur(Mulus(u, 0.06f), out p, out l); Kamera(p, l, 52f); });
            // 2. roar
            RoarShot("Karakter2", 1, roarKarakter2, 2.45f); RoarShot("Karakter7", 6, roarKarakter7, 2.4f); RoarShot("Karakter6", 5, roarKarakter6, 2.35f);
            Tambah("Barisan Karakter2 roar", 5.2f, () => { if (npc != null) npc.RoarSemua(new Vector3(0f, 92f, 325f), 30f, 0.9f); }, (u, w) => Geser(new Vector3(-6.5f, 94.6f, 303f), new Vector3(3.5f, 94.0f, 305f), new Vector3(0f, 93.6f, 320f), u, 46f));
            Tambah("Barisan Karakter7 roar", 5.2f, () => { if (npc != null) npc.RoarSemua(new Vector3(0f, 92f, 413f), 20f, 0.9f); }, (u, w) => Geser(new Vector3(5f, 93.4f, 402f), new Vector3(-3f, 93.1f, 403.5f), new Vector3(0f, 93.6f, 413f), u, 48f));
            // 3. view stage pelan-pelan
            foreach (int i in new[] { 0, 3, 6, 8, 13, 16, 17 }) StagePelan(i);
            // 4. rintangan, kecepatan normal
            Putar("Penyapu", new Vector3(0f, 151.5f, 42f), 24f, 8f, 210f, 62f, 3.4f, 46f);
            Putar("Gelondong duri", new Vector3(0f, 152f, 101f), 30f, 10f, 200f, -58f, 3.4f, 48f);
            Putar("Bandul dan palu", new Vector3(0f, 100f, 394f), 33f, 5f, 262f, 34f, 3.4f, 52f);
            Putar("Loop", new Vector3(6f, 112f, 456f), 52f, 0f, 150f, 55f, 3.4f, 52f);
            Putar("Gerbang hiu", new Vector3(-105f, 94f, 530f), 48f, 14f, 195f, 26f, 3.4f, 52f);
            Putar("Mesin penghancur", new Vector3(-105f, 86f, 474f), 26f, 7f, 40f, -60f, 3.4f, 48f);
            Putar("Cincin", new Vector3(-105f, 12f, 105f), 74f, 24f, 44f, 26f, 3.4f, 52f);
            // 5. para pahlawan di map awal, pelan-pelan
            Tambah("Pahlawan: menyusuri barisan", 13f, null, (u, w) => { float x = Mathf.Lerp(12.3f, -12.3f, Mulus(u, 0.12f)); float z = Garis(x) - (formasi == 3 ? 1f : 0f); Kamera(new Vector3(x + 0.9f, 151.7f, z - 4.7f), new Vector3(x - 0.4f, 151.45f, z), 50f); });
            Tambah("Pahlawan: semua", 8f, () => { Roar(1, 2.6f); Roar(6, 2.8f); Roar(5, 2.7f); roarSudah = false; }, (u, w) =>
            {
                Geser(new Vector3(-2.5f, 151.2f, -49f), new Vector3(1.2f, 152.0f, -45.2f), new Vector3(0f, 151.7f, -30f), u, 52f);
                if (w > 2.9f && !roarSudah) { roarSudah = true; suara.PlayOneShot(roarKarakter2, volumeRoar * 0.7f); suara.PlayOneShot(roarKarakter7, volumeRoar * 0.6f); suara.PlayOneShot(roarKarakter6, volumeRoar * 0.6f); }
            });
        }

        void Tambah(string n, float lama, Action a, Action<float, float> g) { shot.Add(new Shot { nama = n, lama = lama, mulai = a, gerak = g }); }

        void Roar(int k, float tunda) { PoseKarakter p = ganti.karakter[k].GetComponent<PoseKarakter>(); if (p != null) p.Roar(tunda); }

        void RoarShot(string n, int k, AudioClip klip, float tinggi)
        {
            Tambah("Roar " + n, 5.4f, () => { Roar(k, 1.2f); roarSudah = false; }, (u, w) =>
            {
                Vector3 b = Tempat(k);
                float guncang = w > 1.6f && w < 3.4f ? 0.035f : 0f;
                Vector3 g = new Vector3(Mathf.Sin(w * 61f), Mathf.Sin(w * 53f), 0f) * guncang;
                Geser(b + new Vector3(1.8f, tinggi * 0.50f, -5.0f), b + new Vector3(-0.4f, tinggi * 0.60f, -3.3f), b + new Vector3(0f, tinggi * 0.76f, 0f), u, 43f);
                cam.transform.position += g;
                if (w > 1.55f && !roarSudah) { roarSudah = true; if (klip != null) suara.PlayOneShot(klip, volumeRoar); }
            });
        }

        void StagePelan(int i)
        {
            if (bebas == null || i >= bebas.JumlahStage) return;
            Transform s = bebas.kameraStage.GetChild(i);
            float f = s.GetComponent<Camera>().fieldOfView;
            Tambah("Stage " + s.name, 5.5f, null, (u, w) =>
            {
                // hanyut sangat pelan ke samping sambil sedikit mendekat
                Vector3 p = s.position + s.right * Mathf.Lerp(-4.5f, 4.5f, u) + s.forward * Mathf.Lerp(0f, 5f, u);
                cam.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, Mathf.Lerp(2f, -2f, u), 0f) * s.rotation);
                cam.fieldOfView = f;
            });
        }

        void Putar(string n, Vector3 pusat, float jari, float naik, float yaw, float sapu, float lama, float fov)
        {
            Tambah("Rintangan: " + n, lama, null, (u, w) =>
            {
                Vector3 p = pusat + Quaternion.Euler(0f, yaw + sapu * (u - 0.5f), 0f) * new Vector3(0f, naik, jari * Mathf.Lerp(1.08f, 0.94f, u));
                Kamera(p, pusat, fov);
            });
        }

        void Geser(Vector3 a, Vector3 b, Vector3 ke, float u, float fov) { Kamera(Vector3.Lerp(a, b, u), ke, fov); }
        void Kamera(Vector3 p, Vector3 l, float fov) { cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p)); cam.fieldOfView = fov; }

        /// naik-turun kecepatan di awal dan akhir
        static float Mulus(float u, float e) { float v = 1f / (1f - e); return u < e ? v * u * u / (2f * e) : u > 1f - e ? 1f - v * (1f - u) * (1f - u) / (2f * e) : v * (u - e * 0.5f); }

        // ------------------------------------------------------------ jalur drone dengan kecepatan tetap
        void HitungJalur()
        {
            int n = 400; panjang = new float[n + 1];
            for (int i = 1; i <= n; i++) panjang[i] = panjang[i - 1] + Vector3.Distance(Lengkung(jalur, (i - 1f) / n), Lengkung(jalur, (float)i / n));
        }
        public void Jalur(float u, out Vector3 p, out Vector3 l)
        {
            if (panjang == null || panjang.Length < 2) HitungJalur();
            int n = panjang.Length - 1; float d = Mathf.Clamp01(u) * panjang[n]; int a = 0, b = n;
            while (b - a > 1) { int m = (a + b) / 2; if (panjang[m] < d) a = m; else b = m; }
            float f = (a + Mathf.InverseLerp(panjang[a], panjang[b], d)) / n;
            p = Lengkung(jalur, f); l = Lengkung(lihat, f);
        }
        static Vector3 Lengkung(Vector3[] v, float u)
        {
            float f = Mathf.Clamp01(u) * (v.Length - 1); int i = Mathf.Min((int)f, v.Length - 2); float t = f - i;
            Vector3 a = v[Mathf.Max(0, i - 1)], b = v[i], c = v[i + 1], d = v[Mathf.Min(v.Length - 1, i + 2)];
            return 0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);
        }

        // ------------------------------------------------------------ jalannya film
        void Berikut()
        {
            Ke++; t = 0f; Maju = 0f; gelap = 1f;
            if (Ke >= shot.Count) { Selesai(); return; }
            if (shot[Ke].mulai != null) shot[Ke].mulai();
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            gelap = Mathf.MoveTowards(gelap, 0f, dt / 0.45f);
            if (!Aktif) return;
            Shot s = shot[Ke];
            t += dt * percepat;
            Maju = Mathf.Clamp01(t / s.lama);
            s.gerak(Maju, t);
            if (t > s.lama - 0.3f && Ke < shot.Count) gelap = Mathf.Max(gelap, 1f - (s.lama - t) / 0.3f);
            if (t >= s.lama) Berikut();
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            Color c = GUI.color;
            if (gelap > 0.001f) { GUI.color = new Color(0f, 0f, 0f, gelap); GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); }
            if (Aktif && Ke == 0 && t < 5f)
            {
                if (gaya == null) gaya = new GUIStyle(GUI.skin.label);
                gaya.alignment = TextAnchor.LowerRight; gaya.normal.textColor = Color.white; gaya.fontSize = Mathf.RoundToInt(Screen.height * 0.02f);
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(5f - t) * 0.8f);
                GUI.Label(new Rect(0, 0, Screen.width - 24, Screen.height - 18), "Spasi = lewati", gaya);
            }
            GUI.color = c;
        }
    }
}
