using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StuntArena;
using StuntCharacters;
using StuntSuara;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if UNITY_EDITOR
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
#endif

namespace StuntMain
{
    /// Dijalankan paling awal: selama sopir otomatis menyetir, tombol pemain diabaikan.
    [DefaultExecutionOrder(-1000)]
    public class SutradaraAwal : MonoBehaviour
    {
        public Sutradara s;
        void Update() { if (s != null) s.SebelumPemain(); }
    }

    /// Kamera film: sesudah KameraStunt, sebelum pantulan.
    [DefaultExecutionOrder(1150)]
    public class SutradaraKamera : MonoBehaviour
    {
        public Sutradara s;
        void LateUpdate() { if (s != null) s.AturKamera(); }
    }

    /// Memainkan semua karakter dari start sampai finish sendiri, lalu merekamnya. Hanya dipakai dari menu Stunt Main > Rekam.
    [DefaultExecutionOrder(900)]
    public class Sutradara : MonoBehaviour
    {
        // ------------------------------------------------------------ pengaturan (Rekaman/Gameplay/atur.txt)
        public int lebar = 640, tinggi = 360, fps = 30, bitrate = 40000000; public float skala;
        public bool video, foto = true;
        public string segmen = "0-11", folder;
        /// Untuk tes: simpan bingkai utuh di antara detik ini
        public float dekatDari, dekatSampai; public int dekatTiap = 3;
        public bool Selesai { get; private set; }

        class Titik { public Vector3 p; public float v; }
        class Lintasan
        {
            public readonly List<Titik> t = new List<Titik>();
            public readonly Dictionary<string, float> nama = new Dictionary<string, float>();
            public float[] s; public float prog;
            public float Panjang { get { return s[s.Length - 1]; } }
            public void Hitung() { s = new float[t.Count]; for (int i = 1; i < t.Count; i++) s[i] = s[i - 1] + Vector3.Distance(t[i - 1].p, t[i].p); }
            int Ke(float d) { int a = 0, b = s.Length - 1; while (b - a > 1) { int m = (a + b) / 2; if (s[m] <= d) a = m; else b = m; } return a; }
            public Vector3 Di(float d) { d = Mathf.Clamp(d, 0f, Panjang); int i = Ke(d); return Vector3.Lerp(t[i].p, t[i + 1].p, Mathf.InverseLerp(s[i], s[i + 1], d)); }
            public float Laju(float d) { return t[Ke(Mathf.Clamp(d, 0f, Panjang))].v; }
            public Vector3 Arah(float d) { Vector3 a = Di(d + 1.2f) - Di(d - 1.2f); return a.sqrMagnitude > 0.001f ? a.normalized : Vector3.forward; }
            public void Maju(Vector3 q, float laju, float dt, bool penuh)
            {
                float jauh = Mathf.Max(5f, laju * dt * 3f + 4f), min = float.MaxValue, hasil = prog;
                for (float d = prog; d <= Mathf.Min(prog + jauh, Panjang); d += 0.5f)
                {
                    Vector3 e = Di(d) - q; if (!penuh) e.y *= 0.15f;
                    float m = e.sqrMagnitude; if (m < min - 0.0001f) { min = m; hasil = d; }
                }
                prog = hasil;
            }
        }

        Camera cam; KameraStunt ks; GantiKarakter g; NyawaPemain ny; KameraBebas kb; FilmPembuka film; BarisanNPC bar; SuaraLatar latar;
        NPC[] npc;
        BikeRider P { get { return g.Pemain; } }
        StuntBike B { get { return g.Pemain.bike; } }
        Lintasan utama, kini;
        bool menyetir, hindari = true, rem;
        float gas, belok, gelap, gelapMau, cepatGelap = 4f, kaliLaju = 1f, lambat = 1f, sisaLambat, detikVideo;
        float jedaRoar;
        AudioSource suara;
        FieldInfo fGelap;
        string catatan;

        // ------------------------------------------------------------ mulai
        public void Mulai()
        {
            cam = Camera.main; ks = cam.GetComponent<KameraStunt>(); g = cam.GetComponent<GantiKarakter>(); ny = cam.GetComponent<NyawaPemain>(); kb = cam.GetComponent<KameraBebas>();
            film = cam.GetComponent<FilmPembuka>(); latar = cam.GetComponent<SuaraLatar>(); bar = FindAnyObjectByType<BarisanNPC>(); npc = bar.GetComponentsInChildren<NPC>(true);
            fGelap = typeof(FilmPembuka).GetField("gelap", BindingFlags.NonPublic | BindingFlags.Instance);
            Directory.CreateDirectory(folder); catatan = Path.Combine(folder, "log.txt"); if (!video) File.WriteAllText(catatan, "");
            gameObject.AddComponent<SutradaraAwal>().s = this; gameObject.AddComponent<SutradaraKamera>().s = this;
            suara = gameObject.AddComponent<AudioSource>(); suara.playOnAwake = false; suara.spatialBlend = 0f; suara.priority = 0;
            Volume v = gameObject.AddComponent<Volume>(); v.isGlobal = true; v.priority = 100f; v.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            saring = v.profile.Add<ColorAdjustments>(); saring.colorFilter.Override(Color.white);
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0;
            StartCoroutine(Semua());
        }
        ColorAdjustments saring;

        public void Tulis(string s) { File.AppendAllText(catatan, "[" + ke + " " + detikVideo.ToString("F1") + "] " + s + "\n"); }
        int ke = -1;

        IEnumerable<int> Daftar()
        {
            foreach (string s in segmen.Split(','))
            {
                string[] a = s.Trim().Split('-'); int x = int.Parse(a[0]), y = a.Length > 1 ? int.Parse(a[1]) : x;
                for (int i = x; i <= y; i++) yield return i;
            }
        }

        IEnumerator Semua()
        {
            for (int i = 0; i < 20; i++) yield return null;
            Time.captureFramerate = fps;
            BuatJalur(); CariRintangan(); SimpanBola(); Periksa();
            Pasang();
            StartCoroutine(Kamera4K());
            for (int i = 0; i < 5; i++) yield return null;
            foreach (int i in Daftar())
            {
                ke = i; detikVideo = 0f; double nyata = Time.realtimeSinceStartupAsDouble;
                gelap = gelapMau = 1f; Tulis("=== segmen " + i);
                yield return Bersih(i); yield return Resources.UnloadUnusedAssets(); GC.Collect();
                BukaFile(i);
                IEnumerator isi = i == 0 ? Pembuka() : i <= 10 ? Karakter(i - 1) : Penutup();
                yield return isi;
                gelapMau = 1f; cepatGelap = 3f; yield return Tunggu(0.5f);
                TutupFile(i); if (video) File.WriteAllText(Path.Combine(folder, "selesai_" + i.ToString("00") + ".txt"), detikVideo.ToString("F1"));
                Tulis("=== selesai, " + detikVideo.ToString("F1") + " detik video, " + (Time.realtimeSinceStartupAsDouble - nyata).ToString("F0") + " detik nyata");
                Time.timeScale = 1f; lambat = 1f; sisaLambat = 0f; kamera = Kam.Ikut;
            }
            Lepas(); Time.captureFramerate = 0; Tulis("SELESAI"); Selesai = true;
        }

        /// Tunggu dalam detik video (tidak terpengaruh gerak lambat)
        IEnumerator Tunggu(float d) { for (float t = 0f; t < d; t += 1f / fps) yield return null; }

        // ------------------------------------------------------------ keadaan awal tiap segmen
        readonly List<Rigidbody> bola = new List<Rigidbody>(); readonly List<Vector3> bolaP = new List<Vector3>(); readonly List<Quaternion> bolaR = new List<Quaternion>();
        void SimpanBola()
        {
            foreach (Rigidbody r in FindObjectsByType<Rigidbody>(FindObjectsInactive.Exclude))
                if (!r.isKinematic && r.GetComponent<StuntBike>() == null && r.gameObject.layer != Ragdoll.Lapisan) { bola.Add(r); bolaP.Add(r.position); bolaR.Add(r.rotation); }
        }
        IEnumerator Bersih(int i)
        {
            UnityEngine.Random.InitState(1000 + i * 77);
            menyetir = false; kini = null; kaliLaju = 1f; hindari = true; Time.timeScale = 1f;
            P.Lepas(); Berdiri(); g.KeStart(); if (ke == 11) g.enabled = true;
            for (int k = 0; k < bola.Count; k++) if (bola[k] != null) { bola[k].position = bolaP[k]; bola[k].rotation = bolaR[k]; bola[k].linearVelocity = bola[k].angularVelocity = Vector3.zero; }
            foreach (Rigidbody b in bola) if (b != null) b.gameObject.SetActive(true);
            foreach (NPC n in npc) { n.Siap(bar); n.RoarLagi = 0f; }
            foreach (Rintang r in rintang) r.waktu.SetValue(r.o, 0f);
            for (int k = 0; k < 12; k++) yield return null;
        }

        // ------------------------------------------------------------ lintasan
        void BuatJalur()
        {
            List<Vector4> a = new List<Vector4>(); // x, z, y kira-kira, laju
            List<KeyValuePair<string, int>> n = new List<KeyValuePair<string, int>>();
            Action<string> N = s => n.Add(new KeyValuePair<string, int>(s, a.Count));
            Action<float, float, float, float> T = (x, z, y, v) => a.Add(new Vector4(x, z, y, v));
            N("start"); T(0, -17, 150, 26); T(0, -4, 150, 22); T(3.2f, 8, 150, 19);
            N("penyapu"); T(4.3f, 15, 150, 19); T(4.3f, 24, 150, 19); T(-4.3f, 38, 150, 19); T(-4.3f, 46, 150, 19); T(4.3f, 60, 150, 19); T(4.3f, 69, 150, 21);
            N("duri"); T(3.2f, 84, 150, 21); T(3.4f, 97, 150, 19); T(-3.4f, 106, 150, 19); T(-1.8f, 112, 150, 21); T(0, 117, 150, 26);
            N("ramp"); T(0, 131, 150, 32); T(0, 160, 136, 32); T(0, 200, 108, 32); T(0, 250, 92, 32); T(0, 275, 92, 32);
            N("runway"); T(0, 292, 92, 32); N("barisan1"); T(0, 312, 92, 32); T(0, 345, 92, 32); T(0, 374, 92, 28);
            N("bandul"); T(0, 382, 92, 26); T(0, 405, 92, 28); T(0, 424, 92, 32); T(0, 432, 92, 32); T(0, 451, 92, 32);
            N("loop"); int l0 = a.Count;
            for (int d = 0; d <= 360; d += 5) { float r = d * Mathf.Deg2Rad; T(15f * d / 360f, 453f + 22f * Mathf.Sin(r), 114f - 22f * Mathf.Cos(r), 32); }
            int l1 = a.Count - 1;
            T(15, 470, 92, 26); T(15, 482, 92, 22);
            N("papan"); T(15, 490, 92, 20); T(16.6f, 503, 90.9f, 20); T(13.8f, 516, 89.8f, 20); T(10.8f, 529, 88.7f, 20); T(14.2f, 542, 87.6f, 20); T(17.6f, 555, 86.5f, 20); T(16f, 568, 85.4f, 20); T(13.4f, 581, 84.3f, 20); T(15, 594, 83.2f, 20);
            N("plaza"); T(15, 606, 82, 24); T(15, 650, 82, 27);
            N("tikungan"); for (int d = 6; d < 180; d += 6) T(-45f + 60f * Mathf.Cos(d * Mathf.Deg2Rad), 653f + 60f * Mathf.Sin(d * Mathf.Deg2Rad), 82, 29);
            N("tabung"); T(-105, 650, 82, 31); T(-105, 553, 82, 31);
            N("hiu"); T(-105, 540, 82, 30); T(-105, 505, 82, 26);
            N("penghancur"); T(-105, 496, 82, 24); T(-105, 440, 82, 24); T(-105, 426, 82, 22);
            // jumlah putaran spiral dihitung dari ketinggian di sisi seberang
            N("spiral"); float y1 = 0f; int putar = 2; RaycastHit h;
            if (Physics.Raycast(new Vector3(-45f, 81.5f, 423f), Vector3.down, out h, 40f, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore)) { y1 = h.point.y; putar = Mathf.Clamp(Mathf.RoundToInt(21f / Mathf.Max(1f, 82f - y1)), 1, 5); }
            Tulis("spiral: tinggi seberang " + y1.ToString("F1") + " -> " + putar + " putaran");
            for (int d = 8; d < 360 * putar; d += 8) T(-75f + 30f * Mathf.Cos((180f + d) * Mathf.Deg2Rad), 423f + 30f * Mathf.Sin((180f + d) * Mathf.Deg2Rad), 82f - 42f * d / (360f * putar), 23);
            N("seluncur"); T(-105, 421, 40, 28); T(-105, 233, 8, 32);
            N("dermaga"); T(-105, 228, 8, 32); N("barisan2"); T(-105, 212, 8, 32); T(-105, 165, 8, 32);
            N("cincin"); T(-105, 160, 8, 32); T(-105, 82, 8, 32); T(-105, 63, 15, 32); T(-105, 36, 12, 32); T(-105, 20, 4, 30);
            N("finish"); T(-105, 4, 4, 28); T(-105, -12, 4, 22); T(-105, -24, 4, 6); N("akhir"); T(-105, -27, 4, 2);

            // rapatkan tiap 1 m, haluskan belokan, lalu tempelkan ke lintasan
            utama = new Lintasan(); Dictionary<int, int> peta = new Dictionary<int, int>(); List<bool> tetap = new List<bool>();
            for (int i = 0; i < a.Count - 1; i++)
            {
                Vector3 p = new Vector3(a[i].x, a[i].z, a[i].y), q = new Vector3(a[i + 1].x, a[i + 1].z, a[i + 1].y);
                peta[i] = utama.t.Count; int m = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(p, q)));
                for (int k = 0; k < m; k++) { utama.t.Add(new Titik { p = Vector3.Lerp(p, q, (float)k / m), v = a[i].w }); tetap.Add(i >= l0 - 1 && i <= l1); }
            }
            peta[a.Count - 1] = utama.t.Count; utama.t.Add(new Titik { p = new Vector3(-105, 4, -27), v = 2f }); tetap.Add(false);
            Haluskan(utama, tetap, 4);
            for (int i = 0; i < utama.t.Count; i++)
            {
                if (tetap[i]) continue;
                float y = Tanah(utama.t[i].p); if (!float.IsNaN(y)) utama.t[i].p.y = y;
            }
            utama.Hitung();
            foreach (KeyValuePair<string, int> k in n) utama.nama[k.Key] = utama.s[peta[k.Value]];
            Tulis("jalur " + utama.Panjang.ToString("F0") + " m: " + string.Join(", ", utama.nama.Select(x => x.Key + "=" + x.Value.ToString("F0")).ToArray()));
            // letak jalur di dalam loop
            string lo = "";
            for (int d = 0; d <= 360; d += 30)
            {
                float mn = 99f, mx = -99f; Vector3 ar = new Vector3(0f, -Mathf.Cos(d * Mathf.Deg2Rad), Mathf.Sin(d * Mathf.Deg2Rad));
                for (float x = -10f; x < 27f; x += 0.5f) if (Physics.Raycast(new Vector3(x, 114f, 453f), ar, out h, 24f, Ragdoll.TanpaRagdoll, QueryTriggerInteraction.Ignore) && h.distance > 20.5f) { mn = Mathf.Min(mn, x); mx = Mathf.Max(mx, x); }
                lo += d + ":" + mn.ToString("F1") + ".." + mx.ToString("F1") + " ";
            }
            Tulis("loop " + lo);
        }

        static void Haluskan(Lintasan l, List<bool> tetap, int w)
        {
            Vector3[] asal = l.t.Select(x => x.p).ToArray();
            for (int i = 1; i < asal.Length - 1; i++)
            {
                if (tetap != null && tetap[i]) continue;
                int r = Mathf.Min(w, i, asal.Length - 1 - i); Vector3 j = Vector3.zero;
                for (int k = -r; k <= r; k++) j += asal[i + k];
                j /= 2 * r + 1; l.t[i].p = new Vector3(j.x, asal[i].y, j.z);
            }
        }

        static readonly RaycastHit[] kena = new RaycastHit[24];
        static float Tanah(Vector3 p)
        {
            int n = Physics.RaycastNonAlloc(p + Vector3.up * 3.5f, Vector3.down, kena, 9f, Ragdoll.TanpaRagdoll & ~(1 << Ragdoll.LapisanMotor), QueryTriggerInteraction.Ignore);
            float y = float.NaN;
            for (int i = 0; i < n; i++)
            {
                Collider c = kena[i].collider;
                if (kena[i].normal.y < 0.5f || (c.attachedRigidbody != null && !c.name.StartsWith("Plank") && (c.transform.parent == null || !c.transform.parent.name.StartsWith("Plank")))) continue;
                if (float.IsNaN(y) || kena[i].point.y > y) y = kena[i].point.y;
            }
            return y;
        }

        /// Catat benda yang menghalangi jalur
        void Periksa()
        {
            HashSet<string> sudah = new HashSet<string>(); Collider[] c = new Collider[16];
            for (float d = 0f; d < utama.Panjang; d += 1f)
            {
                if (d > utama.nama["loop"] - 2f && d < utama.nama["papan"]) continue;
                int n = Physics.OverlapSphereNonAlloc(utama.Di(d) + Vector3.up * 1.25f, 0.75f, c, Ragdoll.TanpaRagdoll & ~(1 << Ragdoll.LapisanMotor), QueryTriggerInteraction.Ignore);
                for (int i = 0; i < n; i++) if (sudah.Add(c[i].name + c[i].GetEntityId())) Tulis("halangan s=" + d.ToString("F0") + " " + utama.Di(d).ToString("F0") + ": " + c[i].name + " < " + (c[i].transform.parent != null ? c[i].transform.parent.name : "-") + (c[i].attachedRigidbody != null ? " rb" : ""));
            }
        }

        // ------------------------------------------------------------ rintangan bergerak: ditebak posisinya supaya bisa dihindari
        class Rintang { public ObstacleMotion o; public FieldInfo waktu; public Vector3 p0; public Quaternion r0; public Bounds b; }
        readonly List<Rintang> rintang = new List<Rintang>(); readonly Dictionary<ObstacleMotion, float> asalGerak = new Dictionary<ObstacleMotion, float>();
        void CariRintangan()
        {
            BindingFlags f = BindingFlags.NonPublic | BindingFlags.Instance; Type t = typeof(ObstacleMotion);
            foreach (ObstacleMotion o in FindObjectsByType<ObstacleMotion>(FindObjectsInactive.Exclude))
            {
                Rintang r = new Rintang { o = o, waktu = t.GetField("time", f), p0 = (Vector3)t.GetField("startPos", f).GetValue(o), r0 = (Quaternion)t.GetField("startRot", f).GetValue(o) };
                bool ada = false;
                foreach (MeshFilter m in o.GetComponentsInChildren<MeshFilter>())
                {
                    if (m.sharedMesh == null) continue;
                    Bounds b = m.sharedMesh.bounds; Matrix4x4 x = Matrix4x4.TRS(o.transform.position, o.transform.rotation, Vector3.one).inverse * m.transform.localToWorldMatrix;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 c = x.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1)));
                        if (!ada) { r.b = new Bounds(c, Vector3.zero); ada = true; } else r.b.Encapsulate(c);
                    }
                }
                if (o.name.StartsWith("Plank") && o.mode == ObstacleMotion.Mode.Move) { asalGerak[o] = o.amount; o.amount = Mathf.Min(o.amount, 0.5f); }
                rintang.Add(r);
            }
            Tulis("rintangan bergerak " + rintang.Count + ": " + string.Join(", ", rintang.Select(r => r.o.name).Distinct().ToArray()));
        }

        bool Bahaya(Rintang r, Vector3 q, float nanti, float jari)
        {
            ObstacleMotion o = r.o; float w = (float)r.waktu.GetValue(o) + nanti;
            float gel = Mathf.Sin((w / Mathf.Max(0.01f, o.period) + o.phase) * Mathf.PI * 2f);
            Vector3 p = r.p0; Quaternion k = r.r0;
            if (o.mode == ObstacleMotion.Mode.Spin) k = k * Quaternion.AngleAxis(Mathf.Repeat(o.speed * w + o.phase * 360f, 360f), o.axis);
            else if (o.mode == ObstacleMotion.Mode.Swing) k = k * Quaternion.AngleAxis(o.amount * gel, o.axis);
            else p += k * (o.axis * (o.amount * gel));
            Vector3 l = Quaternion.Inverse(k) * (q - p); Bounds b = r.b; b.Expand(jari * 2f);
            return b.Contains(l);
        }

        float PilihLaju(float mau)
        {
            float v0 = Mathf.Max(0f, B.Speed);
            List<Rintang> dekat = rintang.Where(r => r.o.name != "Balloon" && r.o.name != "Buoy" && !r.o.name.StartsWith("Plank") && !r.o.name.StartsWith("Windmill") && (r.p0 - B.transform.position).sqrMagnitude < 85f * 85f).ToList();
            if (dekat.Count == 0 && !(kini == utama && utama.prog > utama.nama["loop"] + 130f && utama.prog < utama.nama["plaza"])) return mau;
            float jari = 0.75f + 0.35f * B.size;
            bool papan = kini == utama && utama.prog > utama.nama["loop"] + 140f && utama.prog < utama.nama["plaza"];
            List<Rintang> naik = papan ? rintang.Where(r => r.o.name.StartsWith("Plank") && r.o.mode == ObstacleMotion.Mode.Move && Mathf.Abs((r.r0 * r.o.axis).y) > 0.5f).ToList() : null;
            foreach (float k in papan ? new[] { 1f, 1.2f, 0.88f, 0.76f, 1.4f, 0.66f, 0.56f } : new[] { 1f, 0.82f, 0.64f, 0.46f, 0.3f, 0.12f })
            {
                float s = kini.prog, v = v0; bool aman = true;
                for (float t = 0f; t < 2.4f && aman; t += 0.06f)
                {
                    v = Mathf.MoveTowards(v, mau * k, (v > mau * k ? 22f : 13f) * 0.06f); float sz = kini.Di(s).z; s += v * 0.06f;
                    if (s >= kini.Panjang) break;
                    if (naik != null)
                    {
                        float ez = kini.Di(s).z;
                        foreach (Rintang r in naik)
                        {
                            float w = (float)r.waktu.GetValue(r.o) + t, geser = (r.r0 * r.o.axis).y * r.o.amount * Mathf.Sin((w / Mathf.Max(0.01f, r.o.period) + r.o.phase) * Mathf.PI * 2f);
                            if (sz < r.p0.z - 4.5f && ez >= r.p0.z - 4.5f && geser > 0.45f) aman = false;
                            if (sz < r.p0.z + 4.5f && ez >= r.p0.z + 4.5f && geser < -0.45f) aman = false;
                        }
                        if (!aman) break;
                    }
                    Vector3 q = kini.Di(s) + Vector3.up * (1.1f * B.size);
                    foreach (Rintang r in dekat) if (Bahaya(r, q, t + 0.06f, jari)) { aman = false; break; }
                }
                if (aman) return mau * k;
            }
            return mau;
        }

        // ------------------------------------------------------------ sopir
        public void SebelumPemain()
        {
            if (ke < 1 || g == null || P == null) return;
            if (menyetir || jalanKaki) P.playerControlled = false;
        }

        void FixedUpdate()
        {
            if (ke < 1 || ke > 10 || !menyetir || !P.OnBike || kini == null) return;
            Rigidbody r = B.GetComponent<Rigidbody>(); Vector3 v = r.linearVelocity, pos = r.position;
            // ancang-ancang lompat cincin: laju harus penuh di bibir ramp, kalau tidak motor jatuh sebelum platform finish
            bool lompat = kini == utama && utama.prog > utama.nama["cincin"] + 40f && utama.prog < utama.nama["finish"] - 1f;
            if (lompat && B.DiTanah && pos.z > 60f) { float l = v.magnitude; if (l > 3f && l < 32f) { v *= Mathf.MoveTowards(l, 32f, 26f * Time.fixedDeltaTime) / l; r.linearVelocity = v; } }
            if (B.DiTanah) return;
            if (lompat && pos.z < 62f && pos.z > 17f && pos.y < 5.6f && pos.y > 1f) v.y = Mathf.Max(v.y, (5.6f - pos.y) * 7f);
            if (v.y < -21f && pos.y > kini.Di(kini.prog).y - 4f) v.y = -21f;
            if (kini == utama && utama.prog > utama.nama["loop"] + 145f && utama.prog < utama.nama["plaza"] + 4f)
            {
                // melompati celah papan: ban tidak turun di bawah papan berikutnya
                float d = float.NaN; for (float q = 1f; q < 5.5f && float.IsNaN(d); q += 1f) d = Tanah(utama.Di(utama.prog + q));
                if (!float.IsNaN(d) && pos.y < d + 0.45f && pos.y > d - 1.6f) v.y = Mathf.Max(v.y, (d + 0.5f - pos.y) * 9f);
            }
            if (kini == utama && !(utama.prog > utama.nama["loop"] - 4f && utama.prog < utama.nama["loop"] + 142f))
            {
                // di udara tetap di atas lintasan
                Vector3 a = utama.Arah(utama.prog + 3f); a.y = 0f; a.Normalize(); Vector3 k = Vector3.Cross(Vector3.up, a);
                float geser = Vector3.Dot(utama.Di(utama.prog) - pos, k), kini0 = Vector3.Dot(v, k), mau = Mathf.Clamp(geser * 1.4f, -5f, 5f);
                v += k * (Mathf.MoveTowards(kini0, mau, 30f * Time.fixedDeltaTime) - kini0);
            }
            r.linearVelocity = v;
        }

        /// Sesudah lepas dari motor, animator game masih di pose berkendara. Kembalikan ke berdiri.
        void Berdiri()
        {
            Animator a = P.GetComponent<Animator>(); if (a == null || !a.isActiveAndEnabled) return;
            a.SetBool("Riding", false); a.SetInteger("Dance", 0); a.Play("Locomotion", 0, 0f);
        }
        bool tadiBangkit;

        bool jalanKaki; Vector3 tujuanKaki; float lajuKaki;

        void Update()
        {
            if (cam == null) return;
            float dv = 1f / fps; detikVideo += dv;
            gelap = Mathf.MoveTowards(gelap, gelapMau, dv * cepatGelap);
            if (sisaLambat > 0f) sisaLambat -= dv;
            if (Time.captureFramerate > 0) Time.timeScale = Mathf.MoveTowards(Time.timeScale, sisaLambat > 0f ? lambat : 1f, dv * (sisaLambat > 0f ? 9f : 2.2f));
            jedaRoar -= Time.deltaTime;
            if (ke < 1 || ke > 10) return;
            bool bk = P.Jatuh && P.Tubuh.Bangkit; if (bk && !tadiBangkit) Berdiri(); tadiBangkit = bk;
            if (menyetir && P.OnBike && kini != null)
            {
                StuntBike b = B; Vector3 pos = b.transform.position; float v = Mathf.Max(0f, b.Speed), dt = Mathf.Max(Time.deltaTime, 0.001f);
                bool loop = kini == utama && utama.prog > utama.nama["loop"] - 6f && utama.prog < utama.nama["papan"] - 6f;
                kini.Maju(pos, v, dt, loop);
                float L = loop ? 7f : 4.5f + 0.30f * v;
                Vector3 l = b.transform.InverseTransformDirection(kini.Di(kini.prog + L) - pos); l.y = 0f;
                float sudut = Mathf.Atan2(l.x, Mathf.Max(0.05f, l.z));
                float putar = 2f * Mathf.Max(v, 3f) * Mathf.Sin(sudut) / Mathf.Max(3f, l.magnitude) * Mathf.Rad2Deg;
                belok = Mathf.Clamp(putar * 1.12f / b.turnRate, -1f, 1f);
                float mau = Mathf.Min(kini.Laju(kini.prog + v * 0.3f), kini == utama ? 99f : kini.Laju(kini.prog + v * 0.75f)) * (loop ? 1f : kaliLaju);
                if (hindari && !loop && !(kini == utama && utama.prog > utama.nama["cincin"] + 20f)) mau = PilihLaju(mau);
                gas = Mathf.Clamp01(mau / b.topSpeed); rem = v > mau + (kini == utama ? 4f : 2f) && b.DiTanah && !loop;
                b.Throttle = gas; b.Turn = belok; b.Braking = rem;
                RoarKalauDekat(pos, v);
            }
            if (jalanKaki && !P.Jatuh && !P.OnBike)
            {
                CharacterMotion m = P.GetComponent<CharacterMotion>(); Vector3 d = tujuanKaki - P.transform.position; d.y = 0f;
                if (d.magnitude > 0.4f)
                {
                    m.motion = MotionType.Run; P.transform.rotation = Quaternion.RotateTowards(P.transform.rotation, Quaternion.LookRotation(d), 400f * Time.deltaTime);
                    Vector3 p = P.transform.position + P.transform.forward * (lajuKaki * Time.deltaTime); float y = Tanah(p); if (!float.IsNaN(y)) p.y = y; P.transform.position = p;
                }
                else m.motion = MotionType.Idle;
                RoarKalauDekat(P.transform.position, 0f);
            }
            P.playerControlled = true;
        }

        void RoarKalauDekat(Vector3 h, float v)
        {
            if (jedaRoar > 0f) return;
            float jr = 34f + v * 0.55f;
            foreach (NPC x in npc) if (x.Sekarang == NPC.Keadaan.Baris && Time.time > x.RoarLagi && (x.transform.position - h).sqrMagnitude < jr * jr) { jedaRoar = 1.5f; bar.RoarSemua(x.transform.position, 24f, 0f); break; }
        }

        // ------------------------------------------------------------ perintah adegan
        readonly Dictionary<string, int> gagal = new Dictionary<string, int>();
        string Zona(float s) { string n = "start"; foreach (KeyValuePair<string, float> k in utama.nama) if (k.Value <= s + 0.1f) n = k.Key; return n; }

        void Taruh(Lintasan l, float s, float laju)
        {
            if (P.OnBike || P.Busy || P.Jatuh) P.Lepas(); P.Dikunci = false;
            Vector3 a = l.Arah(s); Vector3 p = l.Di(s); a.y = 0f;
            kini = l; l.prog = s;
            B.Pindah(p + Vector3.up * 0.12f, Quaternion.LookRotation(a), a.normalized * laju); P.NaikLangsung(); ks.Langsung();
        }

        IEnumerator Potong(Lintasan l, float s, float laju)
        {
            gelapMau = 1f; cepatGelap = 6f; yield return Tunggu(0.2f);
            Taruh(l, s, laju); yield return null; yield return null; yield return null;
            gelapMau = 0f; cepatGelap = 5f;
        }

        /// Titik aman terdekat sesudah terlempar di jarak s
        float Aman(float s, out float laju)
        {
            string z = Zona(s); float d = utama.nama[z]; laju = 13f;
            if (z == "ramp") { laju = 24f; return d + 18f; }
            if (z == "loop") { if (s - d < 100f) { laju = 30f; return d - 16f; } laju = 18f; return utama.nama["papan"] - 9f; }
            if (z == "papan") { laju = 18f; for (float q = d + 0.5f; q < utama.nama["plaza"] - 6f; q += 13.25f) if (q > s + 2f) return q; return utama.nama["plaza"] + 6f; }
            if (z == "cincin" && s - d > 70f) { laju = 26f; return s - d > 130f ? utama.nama["finish"] - 10f : d + 45f; }
            return s + 4f;
        }

        /// Menyetir di lintasan l sampai jarak s. Kalau jatuh: tunggu bangun atau mulai lagi dari titik aman.
        IEnumerator Ke(Lintasan l, float s)
        {
            kini = l; menyetir = true; float macet = 0f, mulai = detikVideo, terakhir = l.prog;
            while (l.prog < s && detikVideo - mulai < 70f)
            {
                if (ny.Mati || (B.transform.position.y < l.Di(l.prog).y - 14f && P.OnBike) || (P.Jatuh && P.transform.position.y < l.Di(l.prog).y - 14f))
                {
                    string z = Zona(utama.prog); int n; gagal.TryGetValue(z, out n); gagal[z] = n + 1;
                    Tulis("JATUH ke laut di " + z + " s=" + l.prog.ToString("F0") + " kali " + (n + 1) + " pos " + P.transform.position.ToString("F0"));
                    if (gagal.Values.Sum() <= 1) { float t0 = detikVideo; while (!ny.Mati && detikVideo - t0 < 2.8f) yield return null; yield return Tunggu(0.9f); }
                    else yield return Tunggu(0.45f);
                    gelapMau = 1f; cepatGelap = 6f; yield return Tunggu(0.25f);
                    if (ny.Mati) { float t0 = detikVideo; Rekam(false); while (ny.Mati && detikVideo - t0 < 6f) yield return null; Rekam(true); }
                    if (l == utama) { float s0 = utama.nama[z]; if (n >= 1) { s0 = utama.nama.Values.Where(x => x > l.prog + 1f).DefaultIfEmpty(utama.Panjang - 5f).Min(); Tulis("lewati ke " + s0); } kamera = Kam.Ikut; float lj = 18f; if (n < 1) { s0 = Aman(l.prog, out lj); if (z == "papan" || z == "bandul" || z == "tikungan" || z == "spiral") s0 = Mathf.Max(utama.nama[z] - 6f, Mathf.Min(s0, l.prog)); } Taruh(l, Mathf.Max(0f, s0), lj); }
                    else { Tulis("adegan samping dihentikan"); Taruh(utama, utama.prog, 16f); gelapMau = 0f; yield break; }
                    yield return null; yield return null; gelapMau = 0f; cepatGelap = 5f; macet = 0f; continue;
                }
                if (P.Jatuh)
                {
                    Tulis("TABRAK, terlempar di " + Zona(utama.prog) + " s=" + l.prog.ToString("F0") + " pos " + P.transform.position.ToString("F0"));
                    P.Tubuh.minimal = 1.6f; P.Tubuh.maksimal = 3.2f;
                    if (sisaLambat <= 0f) { lambat = 0.4f; sisaLambat = 0.9f; }
                    float t0 = detikVideo; while (P.Jatuh && !ny.Mati && detikVideo - t0 < 7f && P.transform.position.y > l.Di(l.prog).y - 14f) yield return null;
                    if (ny.Mati || P.Jatuh) continue;
                    yield return Tunggu(0.3f);
                    float lj2 = 10f, sa = l == utama ? Aman(l.prog, out lj2) : l.prog + 4f; kamera = Kam.Ikut; yield return Potong(l, Mathf.Min(sa, l.Panjang - 1f), lj2); macet = 0f; continue;
                }
                if (!P.OnBike) { Taruh(l, l.prog, 8f); }
                macet = l.prog - terakhir < 0.4f / fps * 4f && B.Speed < 1.5f ? macet + 1f / fps : 0f; terakhir = l.prog;
                if (macet > 2.2f) { Tulis("macet di " + Zona(utama.prog) + " s=" + l.prog.ToString("F0") + " pos " + B.transform.position.ToString("F1")); yield return Potong(l, Mathf.Min(l.prog + 9f, l.Panjang - 1f), 14f); macet = 0f; }
                yield return null;
            }
        }
        IEnumerator Sampai(string nama, float tambah = 0f) { yield return Ke(utama, utama.nama[nama] + tambah); }

        Lintasan Buat(params float[] xzv)
        {
            Lintasan l = new Lintasan(); float y = Mathf.Round(B.transform.position.y);
            for (int i = 0; i + 5 < xzv.Length; i += 3)
            {
                Vector3 p = new Vector3(xzv[i], y, xzv[i + 1]), q = new Vector3(xzv[i + 3], y, xzv[i + 4]); int m = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(p, q)));
                for (int k = 0; k < m; k++) l.t.Add(new Titik { p = Vector3.Lerp(p, q, (float)k / m), v = xzv[i + 2] });
            }
            int n = xzv.Length; l.t.Add(new Titik { p = new Vector3(xzv[n - 3], y, xzv[n - 2]), v = xzv[n - 1] });
            Haluskan(l, null, 3); l.Hitung(); return l;
        }

        /// Awasi tabrakan: begitu NPC pertama kena, gerak lambat sebentar.
        IEnumerator Serudug(float skala, float lama, int minimal)
        {
            int awal = bar.Jatuh; float t0 = detikVideo; while (bar.Jatuh < awal + minimal && detikVideo - t0 < 6f) yield return null;
            if (bar.Jatuh >= awal + minimal) { lambat = skala; sisaLambat = lama; }
        }

        // ------------------------------------------------------------ kamera
        enum Kam { Ikut, Orbit, Depan, Diam, Samping }
        Kam kamera = Kam.Ikut; Vector3 kP, kLihat; float kYaw, kYawLaju, kJari, kNaik, kFov, kTinggi; bool kBaru;
        void Orbit(float yaw, float laju, float jari, float naik, float tinggi, float fov) { kamera = Kam.Orbit; kYaw = yaw; kYawLaju = laju; kJari = jari; kNaik = naik; kTinggi = tinggi; kFov = fov; kBaru = true; }
        void Diam(float x, float y, float z, float fov, float tg = 3.4f) { kTinggiGambar = tg; kamera = Kam.Diam; kP = new Vector3(x, y, z); kFov = fov; kBaru = true; }
        void Depan() { kamera = Kam.Depan; kFov = 56f; kBaru = true; }
        void Samping(float sisi) { kamera = Kam.Samping; kJari = sisi; kFov = 52f; kBaru = true; }

        /// NPC dan bola yang tepat di depan lensa disembunyikan sesaat supaya karakternya tetap kelihatan.
        readonly List<Renderer> sembunyi = new List<Renderer>();
        void Lensa()
        {
            foreach (Renderer r in sembunyi) if (r != null) r.enabled = true; sembunyi.Clear();
            if (ke < 1 || ke > 10) return; Vector3 m = lensaLama;
            foreach (NPC n in npc)
            {
                if (!n.TampilDekat) continue; Vector3 q = n.Sekarang == NPC.Keadaan.Jatuh ? n.ragdoll.Pinggul.position : n.transform.position + Vector3.up * 1.4f;
                if ((q - m).sqrMagnitude < 3.1f * 3.1f) foreach (Renderer r in n.dekat.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; sembunyi.Add(r); }
            }
            foreach (Rigidbody b in bola) if (b != null && b.gameObject.activeSelf && (b.position - m).sqrMagnitude < 10f) foreach (Renderer r in b.GetComponentsInChildren<Renderer>()) if (r.enabled) { r.enabled = false; sembunyi.Add(r); }
        }
        Vector3 lensaLama;

        public void AturKamera()
        {
            Color c = Color.white * (1f - Mathf.Max(gelap, film != null && film.Aktif && fGelap != null ? (float)fGelap.GetValue(film) : 0f)); c.a = 1f; saring.colorFilter.value = c;
            Lensa();
            if (kamera == Kam.Ikut || (film != null && film.Aktif)) return;
            float dv = 1f / fps; Transform t = P.OnBike ? B.transform : P.transform;
            Vector3 f = t.forward; f.y = 0f; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 lihat = t.position + Vector3.up * (P.OnBike ? 1.2f : kamera == Kam.Orbit ? kTinggi : 1.2f), pos;
            if (kamera == Kam.Orbit) { kYaw += kYawLaju * dv; if (pusatOrbit != Vector3.zero) lihat = pusatOrbit; pos = lihat + Quaternion.Euler(0f, kYaw, 0f) * new Vector3(0f, kNaik, kJari); }
            else if (kamera == Kam.Diam) { pos = kP; kFovKini = Mathf.Clamp(2f * Mathf.Atan(kTinggiGambar / Mathf.Max(1f, Vector3.Distance(kP, lihat))) * Mathf.Rad2Deg, 13f, kFov); }
            else
            {
                if (kBaru) kLihat = f;
                kLihat = Vector3.Slerp(kLihat, f, 1f - Mathf.Exp(-3.5f * Time.deltaTime)).normalized;
                Vector3 k = Vector3.Cross(Vector3.up, kLihat);
                pos = kamera == Kam.Depan ? t.position + kLihat * 7.2f + k * 1.3f + Vector3.up * 1.9f : t.position + k * kJari + kLihat * 1.5f + Vector3.up * 1.6f;
                if (kamera == Kam.Depan) lihat += Vector3.up * 0.3f - kLihat * 2f;
            }
            Quaternion r = Quaternion.LookRotation(lihat - pos);
            if (kamera == Kam.Diam && !kBaru) r = Quaternion.Slerp(rLama, r, 1f - Mathf.Exp(-9f * dv));
            rLama = r; kBaru = false;
            cam.transform.SetPositionAndRotation(pos, r); cam.fieldOfView = kamera == Kam.Diam ? kFovKini : kFov;
        }
        float kFovKini, kTinggiGambar = 3.4f; Quaternion rLama = Quaternion.identity; Vector3 pusatOrbit;

        // ------------------------------------------------------------ segmen
        IEnumerator Pembuka()
        {
            film.Mulai(); gelap = gelapMau = 0f; int n = -1; float t0 = detikVideo;
            while (film.Aktif && detikVideo - t0 < 220f) { if (film.Ke != n) { n = film.Ke; Tulis("film " + film.Nama); } if (film.Ke == film.Jumlah - 1 && film.Maju > 0.965f) break; yield return null; }
            gelap = gelapMau = 1f; Rekam(false); if (film.Aktif) film.Selesai(); yield return null; yield return null; Rekam(true);
        }

        static readonly string[] Aum = { "", "H", "", "", "", "T", "V", "", "", "H" };
        static readonly int[] KamRunway = { 0, 1, 2, 3, 0, 1, 2, 3, 0, 2 }, KamDermaga = { 1, 0, 3, 0, 2, 3, 0, 1, 2, 0 };

        IEnumerator Karakter(int i)
        {
            gagal.Clear(); utama.prog = 0f; kini = utama; jalanKaki = false;
            if (i != g.aktif) g.Ganti(i); yield return null; g.KeStart(); yield return null;
            Tulis(P.name + " size motor " + B.size.ToString("F2"));
            // 1. perkenalan di start
            PoseKarakter pk = P.GetComponent<PoseKarakter>(); CharacterMotion mo = P.GetComponent<CharacterMotion>(); bool aum = Aum[i] != "";
            float th = P.Tubuh != null ? P.Tubuh.tinggi : 1.8f;
            B.transform.position += new Vector3(1.2f, 0f, 0f); P.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // menghadap matahari
            Orbit(i % 2 == 0 ? 208f : 150f, i % 2 == 0 ? -20f : 20f, th * 2.0f + 0.9f, th * 0.05f, th * 0.62f, 46f); gelapMau = 0f; cepatGelap = 3f;
            if (i == 0 && latar != null) latar.MulaiHitung();
            if (aum) { if (pk != null) pk.Roar(0.35f); yield return Tunggu(0.75f); suara.PlayOneShot(Aum[i] == "H" ? film.roarKarakter2 : Aum[i] == "T" ? film.roarKarakter6 : film.roarKarakter7, 0.85f); yield return Tunggu(2.3f); }
            else { mo.motion = i % 3 == 0 ? MotionType.Wave : i % 3 == 1 ? MotionType.DanceGroove : MotionType.DanceDisco; yield return Tunggu(3f); }
            mo.motion = MotionType.Idle;
            // bandul dan palu yang cuma menyerempet tidak mendorong motor mundur; karakter 5 dan 9 sengaja dibiarkan bisa terhantam
            bool tembus = i != 5 && i != 9; Collider[] km = B.GetComponentsInChildren<Collider>(true);
            foreach (Rintang rt in rintang) if (rt.o.name.StartsWith("Pendulum") || rt.o.name.StartsWith("Hammer")) foreach (Collider c in rt.o.GetComponentsInChildren<Collider>(true)) foreach (Collider m in km) if (!c.isTrigger && !m.isTrigger && m.enabled && m.gameObject.activeInHierarchy) Physics.IgnoreCollision(c, m, tembus);
            // 2. jalan
            P.Mount(); float tn = detikVideo; while ((P.Busy || !P.OnBike) && detikVideo - tn < 8f) yield return null;
            Tulis("naik motor " + (detikVideo - tn).ToString("F1") + " detik, berhasil=" + P.OnBike);
            if (!P.OnBike) Taruh(utama, 0f, 0f); kini = utama; utama.prog = 0f; menyetir = true; Depan(); yield return Tunggu(1.1f); kamera = Kam.Ikut;
            hindari = true;
            yield return Sampai("duri", 2f);
            if (i % 3 == 1) { Diam(-9.5f, 152.6f, 126f, 50f); yield return Sampai("ramp", -6f); kamera = Kam.Ikut; }
            yield return Sampai("ramp", 92f);
            if (i % 3 == 0) Diam(-14f, 101.5f, 264f, 60f, 4.5f); else Samping(i % 3 == 1 ? 6.5f : -6.5f);
            yield return Sampai("runway", -3f); kamera = Kam.Ikut;
            // 3. 27 Karakter2 di Runway
            yield return Barisan(KamRunway[i], true);
            yield return Sampai("bandul", -4f);
            // 4. bandul dan 9 Karakter7
            hindari = i != 5 && i != 9; StartCoroutine(Serudug(0.3f, 1.3f, 2));
            if (i % 3 == 2) Diam(-8.5f, 93.8f, 418f, 58f); else if (i % 3 == 1) Depan();
            yield return Sampai("bandul", 42f); kamera = Kam.Ikut; hindari = true;
            // 5. loop
            if (i % 3 == 0) { Diam(-16f, 100f, 428f, 62f, 6f); yield return Sampai("loop", 125f); kamera = Kam.Ikut; }
            else if (i % 3 == 2) { yield return Sampai("loop", 4f); Diam(44f, 104f, 470f, 56f, 6.5f); yield return Sampai("loop", 134f); kamera = Kam.Ikut; }
            yield return Sampai("papan", 6f);
            if (i % 2 == 1) { Diam(26f, 89.5f, 548f, 50f, 4f); yield return Sampai("papan", 66f); kamera = Kam.Ikut; }
            yield return Sampai("tikungan", 40f);
            if (i % 2 == 0) { Samping(-6.5f); yield return Sampai("tikungan", 120f); kamera = Kam.Ikut; } else { Depan(); yield return Sampai("tikungan", 105f); kamera = Kam.Ikut; }
            yield return Sampai("hiu", 20f);
            if (i % 4 == 1) { Depan(); yield return Sampai("penghancur", 4f); kamera = Kam.Ikut; }
            if (i == 6 || i == 3) hindari = false;
            yield return Sampai("spiral", 10f); hindari = true;
            if (i % 2 == 0) { Diam(-75f, 77f, 423f, 60f, 4.2f); yield return Sampai("spiral", 120f); kamera = Kam.Ikut; } else { Samping(6.5f); yield return Sampai("spiral", 110f); kamera = Kam.Ikut; }
            yield return Sampai("seluncur", 110f);
            // 6. 27 Karakter2 di Dermaga
            yield return Sampai("dermaga", -22f);
            yield return Barisan(KamDermaga[i], false);
            // 7. lompat cincin
            yield return Sampai("cincin", 62f);
            if (i % 3 == 0) { yield return Sampai("cincin", 92f); }
            if (i % 3 == 0) Diam(-92f, 11f, 38f, 60f, 4.5f); else if (i % 3 == 1) Samping(7f);
            yield return Sampai("finish", -8f); kamera = Kam.Ikut;
            // 8. 9 Karakter7 di Finish
            StartCoroutine(Serudug(0.3f, 1.4f, 1));
            if (i % 2 == 0) Diam(-97.5f, 6.0f, -17f, 60f, 4.2f);
            yield return Sampai("akhir", -4f); kamera = Kam.Ikut;
            // 9. rayakan
            yield return Tunggu(0.6f);
            gelapMau = 1f; cepatGelap = 6f; yield return Tunggu(0.2f);
            menyetir = false; P.Lepas(); B.Pindah(new Vector3(-102.4f, 4.05f, -20f), Quaternion.Euler(0f, 205f, 0f), Vector3.zero);
            P.transform.SetPositionAndRotation(new Vector3(-105f, 4f, -21f), Quaternion.Euler(0f, 180f, 0f)); P.Dikunci = false; Berdiri();
            Orbit(i % 2 == 0 ? 155f : 205f, i % 2 == 0 ? 16f : -16f, th * 2.0f + 1.4f, th * 0.12f, th * 0.6f, 48f); gelapMau = 0f; cepatGelap = 5f;
            mo.motion = i % 3 == 0 ? MotionType.DanceShuffle : i % 3 == 1 ? MotionType.DanceDisco : MotionType.DanceGroove;
            yield return Tunggu(3.6f); 
            Tulis(P.name + " finish");
        }

        /// Sengaja menabrak tembok warna di Plaza Duri: terlempar, bangun, naik lagi.
        IEnumerator Tembok()
        {
            Lintasan l = Buat(3, 84, 20, 3, 96, 17, 0, 101.5f, 16, -6, 103.5f, 22, -13, 104.4f, 30, -36, 104.6f, 32); hindari = false; Diam(-19f, 152.6f, 113f, 60f, 4.2f);
            l.prog = 0f; kini = l; menyetir = true; float t0 = detikVideo;
            while (!P.Jatuh && detikVideo - t0 < 6f)
            {
                if (P.OnBike && B.transform.position.x < -24.9f && !P.Jatuh) { Vector3 v = B.Kecepatan; P.Jatuhkan(new Vector3(-9f, 7.5f, 1f), P.transform.position, 2f); }
                yield return null;
            }
            Tulis("tembok: terlempar=" + P.Jatuh);
            if (P.Jatuh)
            {
                P.Tubuh.minimal = 1.6f; P.Tubuh.maksimal = 3f; lambat = 0.3f; sisaLambat = 1.5f; t0 = detikVideo;
                while (P.Jatuh && !ny.Mati && detikVideo - t0 < 6.5f && P.transform.position.y > 140f) yield return null;
                yield return Tunggu(0.4f);
            }
            kamera = Kam.Ikut; hindari = true;
            yield return Potong(utama, utama.nama["ramp"] - 14f, 14f);
        }

        /// Asyik joget di jembatan, lalu dihantam palang penyapu.
        IEnumerator Penyapu(int i)
        {
            gelapMau = 1f; cepatGelap = 6f; yield return Tunggu(0.2f);
            menyetir = false; P.Lepas(); P.Dikunci = false; Berdiri(); B.Pindah(new Vector3(-3.5f, 150.05f, 8f), Quaternion.Euler(0f, 160f, 0f), Vector3.zero);
            P.transform.SetPositionAndRotation(new Vector3(0.5f, 150f, 13.2f), Quaternion.Euler(0f, 180f, 0f)); ks.Langsung();
            P.GetComponent<CharacterMotion>().motion = i % 2 == 0 ? MotionType.DanceGroove : MotionType.DanceDisco;
            // tunggu sampai palang baru saja lewat, supaya sempat joget
            Rintang r = rintang.Where(x => x.o.name.StartsWith("Sweeper")).OrderBy(x => x.p0.z).First(); Vector3 q = P.transform.position + Vector3.up;
            for (int k = 0; k < 120 && !(Bahaya(r, q, -0.15f, 0.3f) && !Bahaya(r, q, 0f, 0.3f)); k++) r.waktu.SetValue(r.o, (float)r.waktu.GetValue(r.o) + 0.03f);
            Orbit(200f, -8f, 6.6f, 0.9f, 1.1f, 52f); gelapMau = 0f; cepatGelap = 5f; float t0 = detikVideo;
            while (!P.Jatuh && detikVideo - t0 < 6f) yield return null;
            Tulis("penyapu: kena=" + P.Jatuh + " setelah " + (detikVideo - t0).ToString("F1"));
            if (P.Jatuh) { P.Tubuh.minimal = 2f; P.Tubuh.maksimal = 3f; lambat = 0.3f; sisaLambat = 1.3f; t0 = detikVideo; while (P.Jatuh && !ny.Mati && detikVideo - t0 < 4.2f) yield return null; }
            kamera = Kam.Ikut; yield return Potong(utama, 2f, 12f); menyetir = true;
        }

        /// Lintasan zigzag menembus barisan: tetap di motor, tidak putar balik. panjang = panjang barisan, lebar = simpangan kiri-kanan.
        Lintasan Zigzag(float x0, float z0, float arah, float panjang, float lebar, float gelombang, float geser, float laju, float ekor)
        {
            List<float> a = new List<float>(); float masuk = 13f;
            for (float d = -masuk; d <= panjang + ekor; d += 1.5f)
            {
                float w = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-masuk, 2f, d)) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(panjang - 2f, panjang + ekor - 3f, d)));
                a.Add(x0 + lebar * w * Mathf.Sin(d / gelombang * Mathf.PI * 2f + geser)); a.Add(z0 + arah * d); a.Add(d > panjang ? 30f : laju);
            }
            return Buat(a.ToArray());
        }

        IEnumerator Barisan(int kam, bool runway)
        {
            int maks = 0; float x0 = runway ? 0f : -105f, arah = runway ? 1f : -1f, y = runway ? 92f : 8f;
            NPC[] b = npc.Where(n => !n.karakter7 && (n.transform.position.z > 260f) == runway).ToArray(); if (b.Length == 0) yield break;
            float z0 = runway ? b.Min(n => n.transform.position.z) : b.Max(n => n.transform.position.z), z1 = runway ? b.Max(n => n.transform.position.z) : b.Min(n => n.transform.position.z), panjang = Mathf.Abs(z1 - z0);
            Func<float, float> Z = d => z0 + arah * d; Func<float, float> X = d => x0 + arah * d;
            string nama = runway ? "barisan1" : "barisan2"; int sisi = (ke + (runway ? 0 : 1)) % 2 == 0 ? 1 : -1;
            float mulai = utama.nama[runway ? "runway" : "dermaga"] + (runway ? 1f : -7f); yield return Ke(utama, mulai);
            // pilih zigzag yang paling banyak menyapu barisan ini
            Lintasan l = null; int kenaMaks = -1;
            foreach (float gl in new[] { 24f, 27f, 31f, 35f }) foreach (float lb in new[] { 2.4f, 3f, 3.6f }) for (int q = 0; q < 8; q++)
            {
                Lintasan c = Zigzag(x0, z0, arah, panjang, lb, gl, q * Mathf.PI / 4f, 21f, runway ? 14f : 9f); int k = 0;
                foreach (NPC n in b) { float m = 99f; foreach (Titik t in c.t) { Vector3 e = t.p - n.transform.position; e.y = 0f; m = Mathf.Min(m, e.sqrMagnitude); } if (m < 1.75f * 1.75f) k++; }
                if (k > kenaMaks || (k == kenaMaks && (q + ke) % 3 == 0)) { kenaMaks = k; l = c; }
            }
 l.prog = 0f; while (l.prog < l.Panjang - 20f && (l.Di(l.prog).z - B.transform.position.z) * arah < 0f) l.prog += 0.5f;
            StartCoroutine(Serudug(0.3f, 1.7f, 1)); Coroutine h = StartCoroutine(Hitung(v => maks = Mathf.Max(maks, v))); float putar0 = B.turnRate; B.turnRate = 125f; bool hl = hindari; hindari = false;
            float masuk = l.prog, isi = panjang + 13f;
            if (kam == 1) Diam(X(8.8f), y + 2.6f, Z(9f), 60f); else if (kam == 2) Depan(); else if (kam == 3) Samping(-6.5f * sisi); else kamera = Kam.Ikut;
            yield return Ke(l, Mathf.Max(masuk, 13f + panjang * 0.42f));
            StartCoroutine(Serudug(0.38f, 1.1f, 2)); if (kam == 1) Depan(); else if (kam == 2) kamera = Kam.Ikut; else if (kam == 3) Diam(X(-8.8f), y + 2.2f, Z(panjang + 3f), 58f); else if (ke % 2 == 0) Samping(7f);
            yield return Ke(l, 13f + panjang * 0.86f); kamera = Kam.Ikut;
            yield return Ke(l, l.Panjang - 3f); B.turnRate = putar0; hindari = hl; kamera = Kam.Ikut;
            // kembali ke lintasan utama di titik terdekat
            float pos = B.transform.position.z; float s0 = utama.nama[nama]; while (s0 < utama.Panjang - 5f && (utama.Di(s0).z - pos) * arah < 0f) s0 += 0.5f; utama.prog = s0; kini = utama;
            StopCoroutine(h); Tulis((runway ? "runway" : "dermaga") + ": zigzag, NPC jatuh maks " + maks + " dari " + b.Length + ", panjang barisan " + panjang.ToString("F0") + " m");
        }
        IEnumerator Hitung(Action<int> a) { while (true) { a(bar.Jatuh); yield return null; } }

        /// Semua pahlawan joget bersama di Finish.
        IEnumerator Penutup()
        {
            BikeRider[] s = g.karakter; ks.enabled = false; ganti0(false); int[] urut = { 4, 2, 7, 1, 9, 6, 5, 0, 3, 8 };
            for (int u = 0; u < 10; u++)
            {
                BikeRider b = s[urut[u]]; b.playerControlled = false; b.bike.gameObject.SetActive(false); b.transform.SetParent(null, true);
                float x = (u - 4.5f) * 2.15f; b.transform.SetPositionAndRotation(new Vector3(-105f + x, 4f, 13f - Mathf.Abs(x) * 0.15f), Quaternion.Euler(0f, 180f, 0f)); b.gameObject.SetActive(true);
                b.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }
            yield return null; yield return null;
            foreach (int u in urut) s[u].GetComponent<CharacterMotion>().motion = MotionType.DanceGroove;
            pusatOrbit = new Vector3(-105f, 5.5f, 13f); Orbit(195f, -3.2f, 9.8f, 0.1f, 1.3f, 60f); gelapMau = 0f; cepatGelap = 2f;
            yield return Tunggu(4.5f); foreach (int u in urut) s[u].GetComponent<CharacterMotion>().motion = MotionType.DanceDisco;
            yield return Tunggu(4.5f); foreach (int u in urut) s[u].GetComponent<CharacterMotion>().motion = MotionType.Idle;
            yield return Tunggu(0.5f); foreach (int u in urut) { PoseKarakter p = s[u].GetComponent<PoseKarakter>(); if (p != null) p.Roar(0f); }
            yield return Tunggu(0.4f); suara.PlayOneShot(film.roarKarakter2, 0.7f); suara.PlayOneShot(film.roarKarakter7, 0.6f); suara.PlayOneShot(film.roarKarakter6, 0.6f);
            yield return Tunggu(2.6f); gelapMau = 1f; cepatGelap = 1f; yield return Tunggu(1.1f); pusatOrbit = Vector3.zero;
        }
        void ganti0(bool a) { g.enabled = a; ny.enabled = a; }

        // ------------------------------------------------------------ perekam
        RenderTexture rt; bool aktifRekam = true; int bingkai;
        void Rekam(bool a) { aktifRekam = a; }
        void Pasang() { rt = new RenderTexture(lebar, tinggi, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; }
        void Lepas() { if (cam != null) cam.targetTexture = null; }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || rt == null) return;
            GUI.depth = -50; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), rt, ScaleMode.ScaleToFit, false);
            GUI.Label(new Rect(16, 12, 900, 30), (video ? "MEREKAM " : "LATIHAN ") + lebar + "x" + tinggi + "  segmen " + ke + "  " + detikVideo.ToString("F1") + " detik");
        }

#if UNITY_EDITOR
        MediaEncoder enc; bool audioNyala; Texture2D gb;
        void BukaFile(int i)
        {
            bingkai = 0; lembarN = 0; aktifRekam = true; detikVideo = 0f;
            if (!video) return;
            string f = Path.Combine(folder, "bagian_" + i.ToString("00") + ".mp4"); if (File.Exists(f)) File.Move(f, Path.Combine(folder, "lama_" + i.ToString("00") + "_" + DateTime.Now.ToString("HHmmss") + ".mp4"));
            H264EncoderAttributes h = new H264EncoderAttributes { gopSize = (uint)fps, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High };
            VideoTrackEncoderAttributes v = new VideoTrackEncoderAttributes(h) { frameRate = new MediaRational(fps), width = (uint)lebar, height = (uint)tinggi, targetBitRate = (uint)bitrate };
            AudioTrackAttributes a = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "" };
            enc = new MediaEncoder(f, v, a);
        }
        void TutupFile(int i) { if (enc != null) { enc.Dispose(); enc = null; } SimpanLembar(i); }

        Texture2D lembar; RenderTexture kecil; int lembarN, lembarKe;
        const int LW = 384, LH = 216, LK = 6, LB = 6;
        void Potret()
        {
            if (lembar == null) { lembar = new Texture2D(LW * LK, LH * LB, TextureFormat.RGB24, false); kecil = new RenderTexture(LW, LH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); }
            int n = lembarN % (LK * LB); Graphics.Blit(rt, kecil); RenderTexture.active = kecil;
            lembar.ReadPixels(new Rect(0, 0, LW, LH), (n % LK) * LW, (LB - 1 - n / LK) * LH, false); RenderTexture.active = null; lembarN++;
            if (lembarN % (LK * LB) == 0) SimpanLembar(ke);
        }
        void SimpanLembar(int i)
        {
            if (!foto || lembar == null || lembarN == 0) return;
            File.WriteAllBytes(Path.Combine(folder, "lembar_" + i.ToString("00") + "_" + ((lembarN - 1) / (LK * LB)) + ".jpg"), lembar.EncodeToJPG(80));
        }

        IEnumerator Kamera4K()
        {
            UniversalRenderPipelineAsset urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (skala > 0f && urp != null) urp.renderScale = skala;
            gb = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);
            if (video) audioNyala = AudioSettings.speakerMode == AudioSpeakerMode.Stereo && AudioRenderer.Start();
            double t0 = Time.realtimeSinceStartupAsDouble; int total = 0;
            WaitForEndOfFrame akhir = new WaitForEndOfFrame();
            while (!Selesai)
            {
                yield return akhir;
                lensaLama = cam.transform.position;
                bool pakai = enc != null && aktifRekam;
                if (pakai) { RenderTexture l = RenderTexture.active; RenderTexture.active = rt; gb.ReadPixels(new Rect(0, 0, lebar, tinggi), 0, 0, false); RenderTexture.active = l; enc.AddFrame(gb); }
                if (audioNyala)
                {
                    int n = AudioRenderer.GetSampleCountForCaptureFrame();
                    using (NativeArray<float> s = new NativeArray<float>(n * 2, Allocator.Temp)) { AudioRenderer.Render(s); if (n > 0 && pakai) enc.AddSamples(s); }
                }
                if (dekatSampai > dekatDari && aktifRekam && ke >= 1 && detikVideo >= dekatDari && detikVideo <= dekatSampai && bingkai % dekatTiap == 0) { RenderTexture l = RenderTexture.active; RenderTexture.active = rt; gb.ReadPixels(new Rect(0, 0, lebar, tinggi), 0, 0, false); RenderTexture.active = l; File.WriteAllBytes(Path.Combine(folder, "dekat_" + ke + "_" + bingkai.ToString("0000") + ".jpg"), gb.EncodeToJPG(80)); }
                if (foto && aktifRekam && ke >= 0 && bingkai % (fps * (video ? 3 : 1)) == fps / 2) Potret();
                if (aktifRekam) bingkai++; total++;
                if (total % 90 == 0) { double d = Time.realtimeSinceStartupAsDouble - t0; t0 = Time.realtimeSinceStartupAsDouble; File.WriteAllText(Path.Combine(folder, "status.txt"), DateTime.Now.ToString("HH:mm:ss") + " segmen " + ke + " detik " + detikVideo.ToString("F1") + " | " + (90.0 / d).ToString("F2") + " frame/detik nyata | total frame " + total + " | memori MB " + (System.Diagnostics.Process.GetCurrentProcess().PrivateMemorySize64 >> 20)); }
            }
        }
        void OnDisable() { foreach (KeyValuePair<ObstacleMotion, float> k in asalGerak) if (k.Key != null) k.Key.amount = k.Value; if (enc != null) { enc.Dispose(); enc = null; } if (audioNyala) { AudioRenderer.Stop(); audioNyala = false; } Lepas(); Time.captureFramerate = 0; Time.timeScale = 1f; if (rt != null) { rt.Release(); rt = null; } }
#else
        void BukaFile(int i) { } void TutupFile(int i) { } IEnumerator Kamera4K() { yield break; }
#endif
    }
}
