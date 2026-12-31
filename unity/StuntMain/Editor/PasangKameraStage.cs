using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace StuntMain.EditorTools
{
    /// Satu kamera statis untuk tiap stage arena, dengan angle yang tidak terhalang.
    public static class PasangKameraStage
    {
        // nama grup di StuntArena, nama kamera, arah kamera dari stage (derajat, NaN = cari sendiri)
        static readonly string[][] Stage =
        {
            new[] { "01_Start", "01 Start" }, new[] { "02_Beam", "02 Jembatan Penyapu" }, new[] { "03_LogPlaza", "03 Gelondong Duri" },
            new[] { "04_MegaRamp", "04 Mega Ramp" }, new[] { "05_Runway", "05 Runway" }, new[] { "06_Pendulum", "06 Bandul dan Palu" },
            new[] { "07_Loop", "07 Loop" }, new[] { "08_Planks", "08 Papan Lompat" }, new[] { "09_HeliPlaza", "09 Heli Plaza" },
            new[] { "10_Curve", "10 Tikungan" }, new[] { "11_Tube", "11 Tabung" }, new[] { "12_SharkGate", "12 Gerbang Hiu" },
            new[] { "13_Beam2", "13 Mesin Penghancur" }, new[] { "14_Spiral", "14 Spiral" }, new[] { "15_Slide", "15 Seluncuran Air" },
            new[] { "16_Dock", "16 Dermaga" }, new[] { "17_RingRun", "17 Lompat Cincin" }, new[] { "18_Finish", "18 Finish" },
        };
        const float Fov = 45f;
        // angle pilihan sendiri: posisi kamera, titik yang dilihat
        static readonly Dictionary<string, Vector3[]> Pilihan = new Dictionary<string, Vector3[]>
        {
            { "01_Start", new[] { new Vector3(-70f, 178f, -58f), new Vector3(6f, 148f, -16f) } },
            { "04_MegaRamp", new[] { new Vector3(-38f, 108f, 288f), new Vector3(2f, 121f, 195f) } },
            { "08_Planks", new[] { new Vector3(-16f, 106f, 474f), new Vector3(16f, 84f, 552f) } },
            { "03_LogPlaza", new[] { new Vector3(-60f, 184f, 80f), new Vector3(0f, 151f, 106f) } },
            { "15_Slide", new[] { new Vector3(-178f, 62f, 424f), new Vector3(-108f, 20f, 300f) } },
            { "16_Dock", new[] { new Vector3(-192f, 46f, 208f), new Vector3(-104f, 4f, 194f) } },
            { "17_RingRun", new[] { new Vector3(-62f, 46f, 207f), new Vector3(-106f, 17f, 104f) } },
            { "18_Finish", new[] { new Vector3(-156f, 42f, 92f), new Vector3(-104f, 27f, -40f) } },
            { "10_Curve", new[] { new Vector3(44f, 124f, 604f), new Vector3(-48f, 80f, 692f) } },
        };

        [MenuItem("Stunt Main/3. Pasang Kamera Bebas dan Kamera Tiap Stage", false, 3)]
        public static void Pasang()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Camera cam = Camera.main;
            string loncat = Loncatan(scene);
            GameObject lama = GameObject.Find("KameraStage");
            if (lama != null) Object.DestroyImmediate(lama);
            Transform induk = new GameObject("KameraStage").transform;
            Physics.SyncTransforms();
            Dictionary<string, Transform> grup = new Dictionary<string, Transform>();
            foreach (GameObject g in scene.GetRootGameObjects())
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true)) if (!grup.ContainsKey(t.name)) grup[t.name] = t;
            Light surya = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Light>()).FirstOrDefault(l => l.type == LightType.Directional);
            Vector3 sinar = surya != null ? surya.transform.forward : new Vector3(0.4f, -0.7f, 0.4f);
            string laporan = "";
            foreach (string[] s in Stage)
            {
                Transform g;
                if (!grup.TryGetValue(s[0], out g)) { laporan += "TIDAK ADA " + s[0] + "\n"; continue; }
                Vector3[] pil;
                if (Pilihan.TryGetValue(s[0], out pil)) { Kamera(induk, s[1], pil[0], Quaternion.LookRotation(pil[1] - pil[0])); laporan += s[1] + " | pilihan\n"; continue; }
                laporan += Buat(induk, s[1], g, sinar) + "\n";
            }
            // kamera ke-19: seluruh arena
            Kamera(induk, "19 Seluruh Arena", new Vector3(-420f, 300f, -190f), Quaternion.LookRotation(new Vector3(10f, 60f, 360f) - new Vector3(-420f, 300f, -190f)));

            KameraBebas b = cam.GetComponent<KameraBebas>();
            if (b == null) b = cam.gameObject.AddComponent<KameraBebas>();
            b.kameraStage = induk;
            Penjaga60 pj = cam.GetComponent<Penjaga60>();
            if (pj != null) { pj.skalaMaks = 1f; EditorUtility.SetDirty(pj); }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            FotoSemua(cam, induk);
            string d = Dir(); File.WriteAllText(Path.Combine(d, "stage.txt"), loncat + "\n" + laporan + "SELESAI " + induk.childCount);
            Debug.Log("[Stunt Main] Kamera stage terpasang: " + induk.childCount);
        }

        /// Papan loncat di ujung Mega Ramp. Celah ke Runway 25 m tidak terlewati tanpa ini.
        static string Loncatan(UnityEngine.SceneManagement.Scene scene)
        {
            GameObject lama = GameObject.Find("Loncatan_MegaRamp");
            if (lama != null) Object.DestroyImmediate(lama);
            Transform ramp = null, contoh = null, kicker = null;
            foreach (GameObject g in scene.GetRootGameObjects()) foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("MegaRamp_Perf") && ramp == null) ramp = t;
                if (t.name.StartsWith("Track_Runway_100") && t.position.z > 200f && t.position.x > -50f) contoh = t;
                if (t.name.StartsWith("Kicker") && kicker == null) kicker = t;
            }
            if (ramp == null || contoh == null || kicker == null) return "loncatan: objek tidak ditemukan";
            Physics.SyncTransforms();
            float y1 = Atas(233f), y2 = Atas(247f);
            GameObject k = Object.Instantiate(kicker.gameObject, ramp.parent);
            k.name = "Loncatan_MegaRamp";
            k.transform.rotation = contoh.rotation * Quaternion.Inverse(Quaternion.identity);
            k.transform.position = Vector3.zero;
            Bounds b = k.GetComponentInChildren<Renderer>().bounds;
            // ujung belakang papan di z=232, dimiringkan mengikuti ramp
            float miring = Mathf.Atan2(y1 - y2, 14f) * Mathf.Rad2Deg;
            Vector3 dasar = new Vector3(0f, y1 - 0.12f, 232f);
            k.transform.position = dasar + new Vector3(-b.center.x, 0f, -b.min.z);
            k.transform.RotateAround(dasar, Vector3.right, miring);
            Physics.SyncTransforms();
            return "loncatan: ramp y " + y1.ToString("F1") + " -> " + y2.ToString("F1") + ", miring " + miring.ToString("F1") + ", papan awal " + b.ToString("F1") + " | akhir " + k.GetComponentInChildren<Renderer>().bounds.ToString("F1") + " collider " + k.GetComponentsInChildren<Collider>().Length + " permukaan 235=" + Atas(235f).ToString("F1") + " 241=" + Atas(241f).ToString("F1") + " 248=" + Atas(248f).ToString("F1");
        }

        static float Atas(float z)
        {
            RaycastHit h;
            return Physics.Raycast(new Vector3(0f, 128f, z), Vector3.down, out h, 60f, ~0, QueryTriggerInteraction.Ignore) ? h.point.y : -1f;
        }

        static string Dir() { string d = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman", "Tes"); Directory.CreateDirectory(d); return d; }

        static Camera Kamera(Transform induk, string nama, Vector3 p, Quaternion r)
        {
            GameObject o = new GameObject(nama);
            o.transform.SetParent(induk, false);
            o.transform.SetPositionAndRotation(p, r);
            Camera c = o.AddComponent<Camera>();
            c.fieldOfView = Fov; c.nearClipPlane = 0.3f; c.farClipPlane = 6500f; c.enabled = false;
            return c;
        }

        static string Buat(Transform induk, string nama, Transform g, Vector3 sinar)
        {
            Renderer[] rs = g.GetComponentsInChildren<Renderer>().Where(r => !(r is ParticleSystemRenderer) && !r.name.StartsWith("Windmill") && (r.transform.parent == null || !r.transform.parent.name.StartsWith("Windmill"))).ToArray();
            Bounds b = rs[0].bounds;
            foreach (Renderer r in rs) b.Encapsulate(r.bounds);
            // titik contoh di permukaan stage
            List<Vector3> titik = new List<Vector3>();
            for (int x = -2; x <= 2; x++) for (int z = -2; z <= 2; z++)
            {
                RaycastHit[] hs = Physics.RaycastAll(new Vector3(b.center.x + x * b.extents.x * 0.45f, b.max.y + 2f, b.center.z + z * b.extents.z * 0.45f), Vector3.down, b.size.y + 4f);
                foreach (RaycastHit h in hs.OrderBy(h => h.distance)) if (h.transform.IsChildOf(g)) { titik.Add(h.point + Vector3.up * 0.5f); break; }
            }
            titik.Add(b.center);
            float terbaik = float.MinValue, jBaik = 0f; Vector3 pBaik = b.center + new Vector3(-60f, 40f, -60f); int lihatBaik = 0;
            Vector3 panjang = b.size.z > b.size.x ? Vector3.forward : Vector3.right;
            float tanV = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad), tanH = tanV * 16f / 9f;
            for (int az = 0; az < 360; az += 15)
            foreach (float el in new[] { 9f, 15f, 22f, 30f })
            foreach (float kali in new[] { 0.72f, 0.88f, 1.02f })
            {
                Quaternion q = Quaternion.Euler(el, az, 0f);
                // jarak supaya seluruh stage masuk gambar
                float butuh = 0f;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 v = Quaternion.Inverse(q) * Vector3.Scale(b.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    butuh = Mathf.Max(butuh, Mathf.Max(Mathf.Abs(v.x) / tanH, Mathf.Abs(v.y) / tanV) - v.z);
                }
                float jarak = Mathf.Clamp(butuh * kali, 14f, 240f);
                Vector3 p = b.center - q * Vector3.forward * jarak;
                if (p.y < 4f || Physics.CheckSphere(p, 3f)) continue;
                if (Physics.Raycast(p + Vector3.up * 400f, Vector3.down, out RaycastHit atas, 397f) && atas.point.y > p.y && atas.collider.name.StartsWith("Terrain")) continue;
                int lihat = 0;
                foreach (Vector3 t in titik)
                {
                    Vector3 a = t - p; RaycastHit h;
                    if (!Physics.Raycast(p, a.normalized, out h, a.magnitude - 1.2f, ~0, QueryTriggerInteraction.Ignore) || h.transform.IsChildOf(g)) lihat++;
                }
                Vector3 maju = q * Vector3.forward; Vector3 datar = new Vector3(maju.x, 0f, maju.z).normalized;
                float serong = Mathf.Abs(Vector3.Dot(datar, panjang)); // 1 = searah lintasan, 0 = dari samping
                float nilai = 3.2f * lihat / titik.Count
                    + 0.9f * Vector3.Dot(datar, new Vector3(sinar.x, 0f, sinar.z).normalized) // matahari dari belakang kamera
                    - 1.1f * Mathf.Abs(serong - 0.72f)
                    - 0.02f * Mathf.Abs(el - 17f) - 0.6f * Mathf.Abs(kali - 0.85f);
                if (nilai > terbaik) { terbaik = nilai; pBaik = p; jBaik = jarak; lihatBaik = lihat; }
            }
            Kamera(induk, nama, pBaik, Quaternion.LookRotation(b.center - pBaik));
            return nama + " | ukuran " + b.size.ToString("F0") + " | kamera " + pBaik.ToString("F0") + " jarak " + jBaik.ToString("F0") + " | terlihat " + lihatBaik + "/" + titik.Count + " nilai " + terbaik.ToString("F2");
        }

        static void FotoSemua(Camera utama, Transform induk)
        {
            const int w = 480, h = 270, kolom = 5;
            int n = induk.childCount, baris = (n + kolom - 1) / kolom;
            Texture2D lembar = new Texture2D(w * kolom, h * baris, TextureFormat.RGB24, false);
            RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Vector3 p0 = utama.transform.position; Quaternion r0 = utama.transform.rotation; float f0 = utama.fieldOfView;
            for (int i = 0; i < n; i++)
            {
                Transform t = induk.GetChild(i);
                utama.transform.SetPositionAndRotation(t.position, t.rotation); utama.fieldOfView = t.GetComponent<Camera>().fieldOfView;
                utama.targetTexture = rt; utama.Render(); utama.targetTexture = null;
                RenderTexture.active = rt;
                lembar.ReadPixels(new Rect(0, 0, w, h), (i % kolom) * w, (baris - 1 - i / kolom) * h);
                RenderTexture.active = null;
            }
            utama.transform.SetPositionAndRotation(p0, r0); utama.fieldOfView = f0;
            File.WriteAllBytes(Path.Combine(Dir(), "stage.jpg"), lembar.EncodeToJPG(88));
            rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(lembar);
        }
    }
}
