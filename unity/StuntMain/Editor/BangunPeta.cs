using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using StuntCharacters;
using StuntSuara;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace StuntMain.EditorTools
{
    /// Lima peta dengan lintasan yang sama tetapi dunia yang berbeda. Selalu dibangun dari SuperheroStunt_4K, scene aslinya tidak diubah.
    public static class BangunPeta
    {
        const string Asal = "Assets/Scenes/SuperheroStunt_4K.unity", P = "Assets/StuntPeta/";
        static readonly string[] Warna = { "Orange", "White", "Pink", "Blue", "Cyan", "Green", "Yellow", "Red", "Purple", "Teal", "Black", "Lime" };

        class Tema
        {
            public string kode, scene, judul, tanda; public int no;
            public string[] vivid; public string dasar; public float campur, deckMet, deckSm, deckEm, plMet, plSm, plEm, glow; public string garis;
            public string matahari, ambA, ambB, ambC, kabut; public float mKuat, mTinggi, mPutar, kabutTebal, langitTerang, eksposur, saturasi, kontras, bloom, suhu;
            public Action<Material> laut; public string[] landmark; public int nLandmark; public float skalaMin, skalaMaks;
            public int aktif, formasiFilm; public int[] urutFilm;
        }
        static Tema T; static string log; static System.Random acak;

        static readonly Tema[] Semua =
        {
            new Tema { no = 1, kode = "Neon", scene = "Map1_KotaNeon", judul = "KOTA NEON", tanda = "19e3ff", vivid = new[] { "ff5a1a", "9fd8ff", "ff1f9a", "1f5aff", "00eaff", "1aff8a", "ffd21a", "ff1f45", "9a2bff", "00e6c0", "0a0a18", "b4ff1a" },
                dasar = "0d0d1f", campur = 0.16f, deckMet = 0.35f, deckSm = 0.78f, deckEm = 2.1f, plMet = 0.5f, plSm = 0.85f, plEm = 0.34f, glow = 3.4f, garis = "",
                matahari = "c4ccff", mKuat = 2.7f, mTinggi = 44f, mPutar = 46f, ambA = "7a6ad8", ambB = "9a74d8", ambC = "4a5aa8", kabut = "2a1152", kabutTebal = 0.00042f, langitTerang = 1.15f, eksposur = 0.42f, saturasi = 16f, kontras = 10f, bloom = 0.9f, suhu = -6f,
                landmark = new[] { "Gedung_A", "Gedung_B", "Gedung_C", "Gedung_A", "Menara", "Gedung_C" }, nLandmark = 46, skalaMin = 0.8f, skalaMaks = 1.5f, aktif = 2, formasiFilm = 1, urutFilm = new[] { 7, 4, 3, 6, 2, 9, 1, 8, 5, 0 },
                laut = m => { Set(m, "07061a", "150f3a", new Color(0.05f, 0.25f, 0.9f), 0.35f, 190f, 0f, 9f, 0.75f, 0.9f); m.SetColor("_Garis", new Color(0.0f, 1.1f, 1.6f)); m.SetFloat("_Petak", 30f); } },
            new Tema { no = 2, kode = "Lava", scene = "Map2_GunungLava", judul = "GUNUNG LAVA", tanda = "ff8a2a", vivid = new[] { "e0561a", "b9a99a", "d2453f", "6a5b66", "a86a3c", "8a8a3a", "f0a62a", "d81f12", "7a2f4a", "9a6f3f", "1c1614", "c9a93a" },
                dasar = "a59a92", campur = 0.45f, deckMet = 0.05f, deckSm = 0.34f, deckEm = 1.25f, plMet = 0.35f, plSm = 0.5f, plEm = 0f, glow = 3.0f, garis = "ff6a12",
                matahari = "ffd2a8", mKuat = 2.0f, mTinggi = 34f, mPutar = 46f, ambA = "b8a0ac", ambB = "c89478", ambC = "b05a30", kabut = "5a2a1c", kabutTebal = 0.00065f, langitTerang = 1.1f, eksposur = 0.45f, saturasi = 12f, kontras = 12f, bloom = 0.6f, suhu = 2f,
                landmark = new[] { "Runcing_A", "Runcing_B", "Gunung", "Runcing_A", "Runcing_B", "Tengkorak" }, nLandmark = 34, skalaMin = 0.9f, skalaMaks = 2.0f, aktif = 1, formasiFilm = 2, urutFilm = new[] { 1, 6, 5, 9, 0, 2, 3, 4, 7, 8 },
                laut = m => { Set(m, "1c0c0a", "4a1408", new Color(4.6f, 1.15f, 0.1f), 1f, 210f, 1f, 3.6f, 0.06f, 0.1f); m.SetFloat("_Laju", 1.6f); } },
            new Tema { no = 3, kode = "Es", scene = "Map3_KerajaanEs", judul = "KERAJAAN ES", tanda = "aef2ff", vivid = new[] { "7fb8ff", "f6fbff", "c79bff", "3f7dff", "5fe6ff", "63e0c8", "bfe8ff", "6f6bff", "9a6bff", "4fd3e0", "2a3a66", "a9f5e0" },
                dasar = "d8ecff", campur = 0.55f, deckMet = 0f, deckSm = 0.86f, deckEm = 0f, plMet = 0f, plSm = 0.92f, plEm = 0.05f, glow = 2.0f, garis = "",
                matahari = "fff0df", mKuat = 1.45f, mTinggi = 36f, mPutar = 46f, ambA = "9cb8ee", ambB = "b4c8ec", ambC = "98aed8", kabut = "a9c6ee", kabutTebal = 0.00032f, langitTerang = 0.95f, eksposur = -0.12f, saturasi = 20f, kontras = 16f, bloom = 0.3f, suhu = -8f,
                landmark = new[] { "Gunung_A", "Gunung_B", "Kristal", "Gunung_A", "Istana", "Kristal" }, nLandmark = 32, skalaMin = 0.8f, skalaMaks = 1.9f, aktif = 4, formasiFilm = 0, urutFilm = new[] { 0, 8, 2, 5, 4, 1, 9, 3, 6, 7 },
                laut = m => { Set(m, "5fa6d8", "d9f1ff", new Color(0.42f, 0.52f, 0.6f), 0.6f, 75f, 1f, 3.2f, 0.45f, 0.9f); m.SetFloat("_Laju", 0.12f); m.SetFloat("_Gelombang", 0.04f); } },
            new Tema { no = 4, kode = "Permen", scene = "Map4_NegeriPermen", judul = "NEGERI PERMEN", tanda = "ff6fb0", vivid = new[] { "ffb066", "fff6fb", "ff8cc8", "7fc4ff", "8feaff", "9cf0ae", "ffe680", "ff7088", "c79bff", "86ead0", "6b3a22", "d6f58a" },
                dasar = "ffffff", campur = 0.86f, deckMet = 0f, deckSm = 0.55f, deckEm = 0f, plMet = 0f, plSm = 0.93f, plEm = 0.04f, glow = 1.5f, garis = "",
                matahari = "fff3e0", mKuat = 1.35f, mTinggi = 48f, mPutar = 46f, ambA = "9fb4d8", ambB = "c4a0b4", ambC = "b8889c", kabut = "ffc8e0", kabutTebal = 0.00028f, langitTerang = 0.95f, eksposur = -0.15f, saturasi = 30f, kontras = 14f, bloom = 0.22f, suhu = 4f,
                landmark = new[] { "Lolipop_A", "EsKrim", "Tongkat", "Lolipop_B", "Kue", "Lolipop_C", "Tongkat", "Donat" }, nLandmark = 42, skalaMin = 0.9f, skalaMaks = 1.8f, aktif = 7, formasiFilm = 3, urutFilm = new[] { 9, 1, 7, 6, 2, 5, 8, 4, 0, 3 },
                laut = m => { Set(m, "ff8fc0", "ffd2e6", new Color(0.5f, 0.42f, 0.46f), 0.7f, 140f, 0f, 2.6f, 0.22f, 0.8f); m.SetFloat("_Laju", 0.7f); m.SetFloat("_Gelombang", 0.5f); } },
            new Tema { no = 5, kode = "Galaksi", scene = "Map5_StasiunGalaksi", judul = "STASIUN GALAKSI", tanda = "b78bff", vivid = new[] { "ff8a2a", "eef2fa", "ff5fb8", "3a6bff", "35e0ff", "3fe0a0", "ffcf4a", "f0384f", "8a4bff", "1fd0c0", "15172a", "b8f05a" },
                dasar = "b9c2d6", campur = 0.42f, deckMet = 0.45f, deckSm = 0.66f, deckEm = 2.4f, plMet = 0.55f, plSm = 0.8f, plEm = 0.06f, glow = 3.2f, garis = "35e0ff",
                matahari = "fff4e4", mKuat = 2.3f, mTinggi = 42f, mPutar = 46f, ambA = "8080d0", ambB = "7f70c0", ambC = "6a50a8", kabut = "1c0f3e", kabutTebal = 0.00045f, langitTerang = 1.45f, eksposur = 0.22f, saturasi = 14f, kontras = 12f, bloom = 0.7f, suhu = -3f,
                landmark = new[] { "Asteroid", "Planet_A", "Asteroid", "Roket", "Stasiun", "Asteroid", "Planet_B", "Asteroid", "Planet_C", "Roket" }, nLandmark = 38, skalaMin = 0.7f, skalaMaks = 1.9f, aktif = 5, formasiFilm = 1, urutFilm = new[] { 3, 5, 0, 8, 1, 4, 7, 9, 2, 6 },
                laut = m => { Set(m, "0a0524", "3a1470", new Color(0.55f, 0.16f, 1.25f), 0.8f, 420f, 0f, 3.2f, 0.25f, 0.15f); m.SetFloat("_Laju", 1.2f); } },
        };

        // tempat patung raksasa: posisi, titik yang dihadapi, tinggi
        static readonly float[][] Tempat =
        {
            new float[] { -46, 138, 70, 0, 151, -15, 25 }, new float[] { 47, 138, 74, 0, 151, -15, 25 }, new float[] { -60, 92, 222, 0, 130, 140, 29 }, new float[] { 60, 92, 228, 0, 130, 140, 27 }, new float[] { -46, 79, 352, 0, 92, 290, 25 }, new float[] { 46, 79, 360, 0, 92, 290, 25 },
            new float[] { -48, 80, 450, 0, 94, 390, 25 }, new float[] { 52, 78, 520, 10, 90, 470, 26 }, new float[] { 60, 68, 578, 15, 88, 520, 26 }, new float[] { 15, 62, 768, 15, 84, 650, 44 }, new float[] { -155, 66, 500, -105, 84, 565, 27 }, new float[] { -52, 64, 505, -105, 84, 570, 27 },
            new float[] { -152, 18, 330, -105, 30, 410, 29 }, new float[] { -62, 14, 300, -105, 25, 380, 25 }, new float[] { -172, 5, 162, -105, 10, 228, 27 }, new float[] { -48, 9, 162, -105, 10, 228, 27 }, new float[] { -158, 5, 92, -105, 12, 162, 26 }, new float[] { -62, 8, 88, -105, 12, 162, 26 },
            new float[] { -160, 3, -100, -105, 8, 25, 40 }, new float[] { -105, 3, -122, -105, 8, 25, 42 }, new float[] { -50, 3, -100, -105, 8, 25, 40 },
            new float[] { 165, 72, 150, 0, 150, -10, 100 }, new float[] { 172, 52, 325, 0, 100, 210, 98 }, new float[] { 190, 34, 620, 0, 90, 500, 88 }, new float[] { 118, 42, 870, 10, 90, 640, 118 }, new float[] { -130, 42, 880, -50, 84, 690, 118 }, new float[] { -292, 26, 585, -105, 84, 640, 95 }, new float[] { -272, 22, 400, -105, 60, 480, 80 },
            new float[] { -275, 14, 110, -105, 10, 215, 98 }, new float[] { -270, 30, -50, -80, 60, 60, 88 }, new float[] { -105, 32, -370, -105, 8, 25, 135 }, new float[] { 48, 8, -290, -90, 8, 25, 112 }, new float[] { -262, 8, -300, -115, 8, 25, 115 },
        };
        static readonly string[] Nama = { "Karakter1", "Karakter2", "Karakter3", "Karakter4", "Karakter5", "Karakter6", "Karakter7", "Karakter8", "Karakter9", "Karakter10" };
        static readonly Dictionary<string, float> KaliKepala = new Dictionary<string, float> { { "Karakter4", 1.45f }, { "Karakter10", 1.3f }, { "Karakter8", 1.35f }, { "Karakter7", 1.2f }, { "Karakter9", 1.15f } };
        // titik kepala di patung: x, y, z, tinggi seluruhnya
        static readonly Dictionary<string, float[]> TitikKepala = new Dictionary<string, float[]> {
            { "Karakter2", new[] { 0f, 2.305f, -0.095f, 2.688f } }, { "Karakter8", new[] { 0f, 1.681f, -0.031f, 2.092f } }, { "Karakter1", new[] { -0.181f, 1.349f, -0.087f, 1.535f } }, { "Karakter6", new[] { -0.009f, 2.251f, -0.216f, 2.625f } }, { "Karakter5", new[] { 0f, 1.589f, -0.074f, 1.868f } },
            { "Karakter4", new[] { 0.007f, 1.839f, 0.038f, 2.151f } }, { "Karakter9", new[] { 0.003f, 2.021f, 0.094f, 2.403f } }, { "Karakter10", new[] { 0f, 2.567f, -0.12f, 3.471f } }, { "Karakter3", new[] { 0f, 1.805f, -0.032f, 2.383f } }, { "Karakter7", new[] { -0.035f, 2.3f, -0.189f, 2.37f } } };

        [MenuItem("Stunt Main/10. Bangun 5 Map", false, 10)] static void SemuaPeta() { Bangun(Semua); }
        [MenuItem("Stunt Main/Map/1 Kota Neon", false, 11)] static void M1() { Bangun(Semua[0]); }
        [MenuItem("Stunt Main/Map/2 Gunung Lava", false, 12)] static void M2() { Bangun(Semua[1]); }
        [MenuItem("Stunt Main/Map/3 Kerajaan Es", false, 13)] static void M3() { Bangun(Semua[2]); }
        [MenuItem("Stunt Main/Map/4 Negeri Permen", false, 14)] static void M4() { Bangun(Semua[3]); }
        [MenuItem("Stunt Main/Map/5 Stasiun Galaksi", false, 15)] static void M5() { Bangun(Semua[4]); }

        [MenuItem("Stunt Main/Buka Map/1 Kota Neon", false, 21)] static void B1() { Buka(0); }
        [MenuItem("Stunt Main/Buka Map/2 Gunung Lava", false, 22)] static void B2() { Buka(1); }
        [MenuItem("Stunt Main/Buka Map/3 Kerajaan Es", false, 23)] static void B3() { Buka(2); }
        [MenuItem("Stunt Main/Buka Map/4 Negeri Permen", false, 24)] static void B4() { Buka(3); }
        [MenuItem("Stunt Main/Buka Map/5 Stasiun Galaksi", false, 25)] static void B5() { Buka(4); }
        static void Buka(int i) { if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene("Assets/Scenes/" + Semua[i].scene + ".unity", OpenSceneMode.Single); }

        static void Bangun(params Tema[] daftar)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            log = "";
            try
            {
                Impor();
                foreach (Tema t in daftar) { T = t; acak = new System.Random(100 + t.no); log += "===== " + t.judul + "\n"; EditorUtility.DisplayProgressBar("Bangun Map", t.judul, (t.no - 0.5f) / 5f); Satu(); }
                List<EditorBuildSettingsScene> s = Semua.Select(t => "Assets/Scenes/" + t.scene + ".unity").Where(File.Exists).Select(x => new EditorBuildSettingsScene(x, true)).ToList();
                s.Add(new EditorBuildSettingsScene(Asal, true)); EditorBuildSettings.scenes = s.ToArray(); AssetDatabase.SaveAssets(); log += "SELESAI";
            }
            catch (Exception e) { log += "GAGAL " + e; Debug.LogException(e); }
            finally { EditorUtility.ClearProgressBar(); Directory.CreateDirectory("Rekaman/Tes"); File.WriteAllText("Rekaman/Tes/peta.txt", log); }
        }

        // ------------------------------------------------------------ impor
        static void Impor()
        {
            foreach (string g in AssetDatabase.FindAssets("t:Texture", new[] { "Assets/StuntPeta" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); TextureImporter ti = AssetImporter.GetAtPath(p) as TextureImporter; if (ti == null || ti.userData == "peta2") continue;
                string n = Path.GetFileNameWithoutExtension(p); bool langit = n == "Langit";
                ti.textureType = n.EndsWith("_N") ? TextureImporterType.NormalMap : TextureImporterType.Default; ti.textureShape = TextureImporterShape.Texture2D; ti.sRGBTexture = !(n.EndsWith("_N") || n == "Derau");
                ti.wrapMode = TextureWrapMode.Repeat; if (langit) ti.wrapModeV = TextureWrapMode.Clamp; if (n == "Medan") ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = langit ? 4096 : n == "Medan" ? 2048 : 1024; ti.anisoLevel = langit ? 1 : 8; ti.mipmapEnabled = true; ti.npotScale = TextureImporterNPOTScale.ToNearest; ti.userData = "peta2"; ti.SaveAndReimport();
            }
            foreach (string g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/StuntPeta" }))
            {
                ModelImporter mi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) as ModelImporter; if (mi == null || mi.userData == "peta2") continue;
                mi.globalScale = 1f; mi.useFileScale = true; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = mi.importLights = false; mi.isReadable = false; mi.userData = "peta2"; mi.SaveAndReimport();
            }
        }

        static Texture2D Tex(string n) { Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(P + n + ".jpg"); return t != null ? t : AssetDatabase.LoadAssetAtPath<Texture2D>(P + n + ".png"); }
        static Texture2D TexT(string n) { return Tex(T.kode + "/Tekstur/" + n); }
        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }
        static Color W(string w) { int i = Array.IndexOf(Warna, w); return Hex(T.vivid[i < 0 ? 1 : i]); }
        static void Set(Material m, string a, string b, Color nyala, float kilau, float skala, float retak, float tajam, float pantul, float gel)
        {
            m.SetColor("_WarnaA", Hex(a)); m.SetColor("_WarnaB", Hex(b)); m.SetColor("_Nyala", nyala); m.SetFloat("_Kilau", kilau); m.SetFloat("_Skala", skala); m.SetFloat("_Retak", retak); m.SetFloat("_Tajam", tajam); m.SetFloat("_Pantul", pantul); m.SetFloat("_Gelombang", gel * 0.4f); m.SetFloat("_Laju", 1f); m.SetColor("_Garis", Color.black);
        }

        // ------------------------------------------------------------ material
        static Dictionary<string, Material> sudah;
        static Material Simpan(Material m, string n)
        {
            string p = P + T.kode + "/Mat/" + n.Replace(' ', '_') + ".mat"; Material a = AssetDatabase.LoadAssetAtPath<Material>(p);
            m.name = n; m.enableInstancing = true;
            if (a == null) { AssetDatabase.CreateAsset(m, p); return m; }
            a.shader = m.shader; a.CopyPropertiesFromMaterial(m); a.name = n; EditorUtility.SetDirty(a); Object.DestroyImmediate(m); return a;
        }
        static Shader LitS { get { return Shader.Find("Universal Render Pipeline/Lit"); } }
        static Material Lit(Color c, float met, float sm, Color em, Texture tex = null, Texture emTex = null, Texture nrm = null, Vector2? ubin = null)
        {
            Material m = new Material(LitS); m.SetColor("_BaseColor", c); m.SetFloat("_Metallic", met); m.SetFloat("_Smoothness", sm);
            if (tex != null) m.SetTexture("_BaseMap", tex); if (ubin.HasValue) m.SetTextureScale("_BaseMap", ubin.Value);
            if (nrm != null) { m.SetTexture("_BumpMap", nrm); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 1f); }
            if (em.maxColorComponent > 0.001f) Nyala(m, em, emTex);
            return m;
        }
        static void Nyala(Material m, Color em, Texture t) { m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; m.SetColor("_EmissionColor", em); if (t != null) m.SetTexture("_EmissionMap", t); }
        static Color Cam(Color a, Color b, float t) { Color c = Color.Lerp(a, b, t); c.a = 1f; return c; }

        /// Padanan material arena untuk tema sekarang
        static Material Arena(Material asli)
        {
            string n = asli.name; if (n.StartsWith("SSS_")) { n = n.Substring(4); int k = n.LastIndexOf('_'); if (k > 0) n = n.Substring(0, k); }
            Material h; if (sudah.TryGetValue(n, out h)) return h;
            string[] s = n.Split('_'); string j = s[0], w = s.Length > 1 ? s[1] : ""; Material m = null; Color v = Array.IndexOf(Warna, w) >= 0 ? W(w) : Color.white, d = Hex(T.dasar); bool neon = T.kode == "Neon", lava = T.kode == "Lava", es = T.kode == "Es", permen = T.kode == "Permen", gal = T.kode == "Galaksi"; Color hitam = Color.black;
            switch (j)
            {
                case "Deck": m = Lit(Cam(d, v, T.campur), T.deckMet, T.deckSm, T.deckEm > 0f ? (neon ? v * T.deckEm : lava ? Color.white * T.deckEm : Cam(Hex(T.garis), v, 0.35f) * T.deckEm) : hitam, TexT("Lantai_A"), TexT("Lantai_E"), TexT("Lantai_N")); break;
                case "Plastic": m = Lit(Cam(d, v, neon ? 0.45f : Mathf.Min(1f, T.campur + 0.28f)), T.plMet, T.plSm, v * T.plEm, permen || es ? null : asli.GetTexture("_BaseMap")); break;
                case "Glow": m = Lit(neon ? v * 0.2f : v, 0f, 0.6f, v.linear * T.glow); break;
                case "Perf": m = new Material(LitS); m.CopyPropertiesFromMaterial(asli); m.shader = LitS; m.SetColor("_BaseColor", Cam(d, v, neon ? 0.5f : 0.75f)); m.SetFloat("_Metallic", T.plMet); if (neon || gal) Nyala(m, v * (neon ? 0.9f : 0.25f), asli.GetTexture("_BaseMap")); if (lava) { m.SetColor("_BaseColor", Hex("5a4a44")); Nyala(m, Hex("ff5a12") * 0.22f, null); } break;
                case "Corr": m = Lit(Cam(d, v, 0.7f), T.plMet, 0.5f, v * (neon ? 0.3f : 0f), asli.GetTexture("_BaseMap"), null, asli.GetTexture("_BumpMap")); break;
                case "Glass": m = new Material(LitS); m.CopyPropertiesFromMaterial(asli); m.SetColor("_BaseColor", v); if (neon || gal) Nyala(m, v * 0.7f, null); break;
                case "Steel": m = Lit(neon ? Hex("2a2a44") : lava ? Hex("3a302c") : es ? Hex("bcd6f5") : permen ? Hex("ffffff") : Hex("aeb8cc"), permen || es ? 0.05f : 0.8f, es || permen ? 0.9f : 0.6f, hitam); break;
                case "Rainbow": m = Lit(Color.white, 0f, es || permen ? 0.85f : 0.55f, neon ? Color.white * 1.7f : gal ? Color.white * 0.55f : lava ? Color.white * 0.35f : hitam, TexT("Pelangi_A"), TexT("Pelangi_A")); break;
                case "CurbRed": case "CurbBlue": Texture2D tp = TexT(j == "CurbRed" ? "Tepi1_A" : "Tepi2_A"); m = Lit(Color.white, 0f, es || permen ? 0.85f : 0.5f, neon ? Color.white * 1.5f : lava ? Hex("ff8040") * 0.5f : gal ? Color.white * 0.15f : hitam, tp, neon || lava || gal ? tp : null, null, new Vector2(1f, 0.25f)); break;
                case "Asphalt": m = Lit(Color.white, neon || gal ? 0.3f : 0f, neon ? 0.8f : es ? 0.75f : permen ? 0.55f : 0.35f, neon ? Hex("19e3ff") * 1.8f : lava ? Color.white * 2.4f : gal ? Hex("35e0ff") * 1.5f : hitam, TexT("Aspal_A"), TexT("Aspal_E"), null); break;
                case "Hazard": m = new Material(asli); if (neon) Nyala(m, Color.white * 0.5f, asli.GetTexture("_BaseMap")); if (permen) m.SetColor("_BaseColor", Hex("ffd0e6")); if (es) m.SetColor("_BaseColor", Hex("bfe4ff")); break;
                case "Checker": m = new Material(asli); if (neon) { m.SetColor("_BaseColor", Hex("8a6bff")); Nyala(m, Hex("5a2bff") * 0.7f, asli.GetTexture("_BaseMap")); } if (permen) m.SetColor("_BaseColor", Hex("ffc4de")); if (lava) m.SetColor("_BaseColor", Hex("d8a080")); break;
                case "BannerStart": case "BannerFinish": m = new Material(asli); if (neon || gal || lava) Nyala(m, Color.white * 0.7f, asli.GetTexture("_BaseMap")); break;
                case "Soccer": m = new Material(asli); m.SetColor("_BaseColor", neon ? Hex("30f0ff") : lava ? Hex("ff8a4a") : es ? Hex("cfeaff") : permen ? Hex("ff9fcf") : Hex("c9b0ff")); if (neon) Nyala(m, Hex("10a0c0") * 0.7f, asli.GetTexture("_BaseMap")); break;
                case "Leaf": case "Tree": case "Pine": m = Lit(neon ? Hex("152a4a") : lava ? Hex("241b18") : es ? Hex(j == "Pine" ? "dfeefb" : "c6def5") : permen ? Hex(j == "Pine" ? "8fe3c0" : "ffb2d6") : Hex("5a3f8a"), 0f, 0.3f, neon ? Hex(j == "Pine" ? "0a7a8a" : "7a1a8a") * 0.35f : hitam); break;
                case "Roof": m = Lit(neon ? Hex("17142e") : lava ? Hex("2a1a16") : es ? Hex("f4f9ff") : permen ? Hex("ff8fb8") : Hex("8890a8"), 0f, 0.4f, hitam, asli.GetTexture("_BaseMap")); break;
                case "Facade0": case "Facade1": case "Facade2": case "Facade3": m = neon ? Lit(Hex("1a1838"), 0.3f, 0.7f, Color.white * 1.5f, null, TexT("Jendela")) : new Material(asli); if (lava) m.SetColor("_BaseColor", Hex("6a4a40")); if (es) { m.SetColor("_BaseColor", Hex("cfe2ff")); Nyala(m, Hex("5f8fd8") * 0.45f, null); } if (permen) { Color pc = Hex(new[] { "ff8fc4", "7fd0ff", "ffd966", "b394ff" }[n[6] - '0']); m.SetColor("_BaseColor", pc); Nyala(m, pc * 0.42f, null); } break;
                case "Terrain": m = Lit(es ? Hex("a8c4ea") : permen ? Hex("f2c4da") : Color.white, 0f, es ? 0.35f : 0.05f, neon ? Color.white * 0.55f : lava ? Color.white * 0.15f : hitam, TexT("Medan"), TexT("Medan")); break;
                case "Concrete": m = new Material(asli); m.SetColor("_BaseColor", neon ? Hex("3a3560") : lava ? Hex("5a4a44") : es ? Hex("d6e8fb") : permen ? Hex("ffe0ec") : Hex("b0b8cc")); break;
                case "Wood": m = new Material(asli); m.SetColor("_BaseColor", neon ? Hex("40307a") : lava ? Hex("3a2a24") : es ? Hex("b8c8e0") : permen ? Hex("ffffff") : Hex("8a90b0")); break;
                case "Mouth": m = Lit(neon ? Hex("ff1f6a") : lava ? Hex("ff5a10") : es ? Hex("6f6bff") : permen ? Hex("ff5f9a") : Hex("8a3bff"), 0f, 0.6f, (neon ? Hex("ff1f6a") : lava ? Hex("ff4a08") : Color.black) * 1.1f); break;
                case "Decal": m = new Material(asli); if (neon || gal || lava) Nyala(m, Color.white * (neon ? 1.2f : 0.4f), asli.GetTexture("_BaseMap")); break;
                case "Rubber": m = new Material(asli); m.SetColor("_BaseColor", permen ? Hex("7a4630") * 2f : asli.GetColor("_BaseColor")); break;
            }
            m = m == null ? asli : Simpan(m, n); sudah[n] = m; return m;
        }

        /// Material hiasan model tema (nama slot dari model)
        static Material Hias(string n)
        {
            string k = "H_" + n; Material m; if (sudah.TryGetValue(k, out m)) return m; Color o = Color.black;
            switch (n)
            {
                case "NeonA": m = Lit(Hex("19e3ff") * 0.3f, 0, 0.6f, Hex("19e3ff").linear * 4.2f); break; case "NeonB": m = Lit(Hex("ff2fa0") * 0.3f, 0, 0.6f, Hex("ff2fa0").linear * 4.2f); break;
                case "NeonC": m = Lit(Hex("8a3bff") * 0.3f, 0, 0.6f, Hex("8a3bff").linear * 4.8f); break; case "NeonD": m = Lit(Hex("2bff9a") * 0.3f, 0, 0.6f, Hex("2bff9a").linear * 3.2f); break;
                case "Jendela": m = Lit(Hex("15142e"), 0.4f, 0.8f, Color.white * 1.9f, null, Tex("Neon/Tekstur/Jendela")); m.SetTextureScale("_BaseMap", Vector2.one); break;
                case "Layar": case "Layar2": m = Lit(o, 0, 0.5f, Color.white * 1.7f, null, Tex("Neon/Tekstur/" + n)); m.SetTextureScale("_BaseMap", new Vector2(0.06f, 0.06f)); break;
                case "LogamGelap": m = Lit(Hex("23233a"), 0.7f, 0.62f, o); break; case "Logam": m = Lit(Hex("8a90a8"), 0.8f, 0.7f, o); break;
                case "Batu": m = T.kode == "Galaksi" ? Batu(Hex("6a5f78"), new Color(0.1f, 0.08f, 0.2f)) : Batu(Hex("6a5a54"), new Color(0.45f, 0.12f, 0.03f)); break;
                case "Lava": m = Lit(Hex("ff5a10"), 0, 0.3f, Hex("ff5008").linear * 7f); break; case "Api": m = Lit(Hex("ffa028"), 0, 0.3f, Hex("ff8a18").linear * 5f); break;
                case "Asap": m = Lit(Hex("3a2c2a"), 0, 0.05f, Hex("401408") * 0.25f); break; case "Tulang": m = Lit(Hex("d9c8a0"), 0, 0.35f, o); break; case "Tanduk": m = Lit(Hex("3a2a22"), 0, 0.5f, o); break; case "Arang": m = Lit(Hex("1c1614"), 0, 0.3f, o); break;
                case "Es": m = Lit(Hex("8fc8f2"), 0, 0.9f, Hex("2f7fc8") * 0.12f, TexT("Lantai_A")); m.SetTextureScale("_BaseMap", new Vector2(0.05f, 0.05f)); break; case "Salju": m = Lit(Hex("f6faff"), 0, 0.3f, o); break;
                case "Kristal": m = Lit(Hex("4fb8ff"), 0.1f, 0.95f, Hex("1f8fff") * 0.55f); break; case "KristalB": m = Lit(Hex("9a86ff"), 0.1f, 0.95f, Hex("6a4bff") * 0.5f); break; case "CahayaEs": m = Lit(Hex("bff6ff"), 0, 0.6f, Hex("6fe8ff").linear * 2.6f); break;
                case "Kayu": m = Lit(Hex("5a4030"), 0, 0.2f, o); break; case "Cemara": m = Lit(Hex("2a7a78"), 0, 0.3f, o); break;
                case "Putih": m = Lit(Hex("ffffff"), 0, 0.9f, o); break; case "PermenA": m = Lit(Hex("ff2f55"), 0, 0.93f, o); break; case "PermenB": m = Lit(Hex("35c3ff"), 0, 0.93f, o); break; case "PermenC": m = Lit(Hex("ff7ac8"), 0, 0.93f, o); break; case "PermenD": m = Lit(Hex("ffd02a"), 0, 0.93f, o); break; case "PermenR": m = Lit(Hex("e8303f"), 0.3f, 0.85f, o); break;
                case "Kue": m = Lit(Hex("d08a45"), 0, 0.35f, o); break; case "Krim": m = Lit(Hex("ff9ccc"), 0, 0.75f, o); break; case "KrimB": m = Lit(Hex("a5f0d0"), 0, 0.7f, o); break; case "KueA": m = Lit(Hex("ffdca0"), 0, 0.3f, o); break; case "KueB": m = Lit(Hex("6b3a20"), 0, 0.45f, o); break; case "Kapas": m = Lit(Hex("ffc0e2"), 0, 0.15f, Hex("ff8ac0") * 0.1f); break;
                case "Wafel": m = Lit(Color.white, 0, 0.3f, o, TexT("Wafel")); m.SetTextureScale("_BaseMap", new Vector2(0.06f, 0.06f)); break;
                case "Lambung": m = Lit(Hex("d5dbe8"), 0.5f, 0.68f, Hex("35e0ff") * 1.1f, Tex("Galaksi/Tekstur/Lantai_A"), Tex("Galaksi/Tekstur/Lantai_E"), Tex("Galaksi/Tekstur/Lantai_N")); m.SetTextureScale("_BaseMap", new Vector2(0.07f, 0.07f)); break;
                case "PanelSurya": m = Lit(Color.white, 0.4f, 0.85f, o, TexT("PanelSurya")); m.SetTextureScale("_BaseMap", new Vector2(0.15f, 0.15f)); break;
                case "PlanetA": case "PlanetB": case "PlanetC": m = Lit(Color.white, 0, 0.25f, o, TexT(n)); m.SetTextureScale("_BaseMap", new Vector2(0.0125f, 0.0125f)); break;
                case "CincinA": m = Lit(Hex("f0d8b0"), 0.1f, 0.4f, Hex("f0c890") * 0.35f); break; case "CincinB": m = Lit(Hex("a890c8"), 0.1f, 0.4f, Hex("8a60c8") * 0.35f); break;
                case "KristalG": m = Lit(Hex("3fffb0"), 0.1f, 0.95f, Hex("20d890").linear * 1.6f); break; case "Alien": m = Lit(Hex("6a2f8a"), 0, 0.5f, Hex("3a0f5a") * 0.5f); break; case "KacaUfo": m = Lit(Hex("6fe8ff"), 0.2f, 0.95f, Hex("20a0c0") * 0.5f); break; case "Semburan": m = Lit(Hex("3fa8ff"), 0, 0.3f, Hex("2f8fff").linear * 5f); break;
                case "Sinar": m = Lit(new Color(0.5f, 1f, 0.75f, 0.28f), 0, 0.2f, Hex("3fff9a") * 0.5f); m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0f); m.SetFloat("_Cull", 0f); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; break;
                default: log += "slot tak dikenal " + n + "\n"; m = Lit(Color.gray, 0, 0.5f, o); break;
            }
            m = Simpan(m, k); sudah[k] = m; return m;
        }
        static Material Batu(Color c, Color em)
        {
            Material m = new Material(Shader.Find("StuntPeta/Patung")); m.SetColor("_BaseColor", c); m.SetFloat("_Campur", 0f); m.SetTexture("_Detail", Tex("Lava/Tekstur/Patung_A")); m.SetFloat("_DetailKuat", 0.85f); m.SetFloat("_DetailSkala", 34f);
            m.SetTexture("_Emisi", Tex("Lava/Tekstur/Patung_E")); m.SetColor("_EmisiWarna", T.kode == "Lava" ? Color.white * 0.3f : Color.black); m.SetColor("_Tepi", em); m.SetFloat("_Smoothness", 0.15f); return m;
        }

        /// Material patung dari material asli karakter
        static Material Patung(Material asli, int ragam)
        {
            string k = "P" + ragam + "_" + asli.name; Material m; if (sudah.TryGetValue(k, out m)) return m;
            Texture t = asli.HasProperty("_BaseMap") ? asli.GetTexture("_BaseMap") : null; Color c = asli.HasProperty("_BaseColor") ? asli.GetColor("_BaseColor") : Color.white;
            if (T.kode == "Neon")
            {
                m = new Material(Shader.Find("StuntPeta/Hologram")); m.SetColor("_Warna", new[] { Hex("19c8ff"), Hex("ff3fb0"), Hex("9a5bff") }[ragam % 3].linear * 1.9f); m.SetFloat("_Asli", 0.5f); m.SetFloat("_Isi", 0.85f);
            }
            else
            {
                m = new Material(Shader.Find("StuntPeta/Patung"));
                switch (T.kode)
                {
                    case "Lava": m.SetColor("_Bahan", Hex("8a7468")); m.SetFloat("_Cerah", 0.8f); m.SetFloat("_Campur", 0.30f); m.SetTexture("_Detail", TexT("Patung_A")); m.SetFloat("_DetailKuat", 0.55f); m.SetFloat("_DetailSkala", 34f); m.SetTexture("_Emisi", TexT("Patung_E")); m.SetColor("_EmisiWarna", Color.white * 0.75f); m.SetColor("_Tepi", new Color(1.1f, 0.32f, 0.05f)); m.SetFloat("_Smoothness", 0.22f); break;
                    case "Es": m.SetColor("_Bahan", ragam % 2 == 0 ? Hex("8fd0ff") : Hex("b0a4ff")); m.SetFloat("_Cerah", 0.62f); m.SetFloat("_Campur", 0.50f); m.SetTexture("_Detail", TexT("Patung_A")); m.SetFloat("_DetailKuat", 0.5f); m.SetFloat("_DetailSkala", 18f); m.SetFloat("_Atas", 1f); m.SetColor("_AtasWarna", Hex("fafdff")); m.SetColor("_Tepi", new Color(0.35f, 0.65f, 1f)); m.SetFloat("_Smoothness", 0.85f); break;
                    case "Permen": m.SetColor("_Bahan", new[] { Hex("ff9fce"), Hex("9fdcff"), Hex("ffe28a") }[ragam % 3]); m.SetFloat("_Cerah", 0.45f); m.SetFloat("_Campur", 0.28f); m.SetFloat("_DetailKuat", 0f); m.SetFloat("_Atas", 0.95f); m.SetColor("_AtasWarna", new[] { Hex("fff4fa"), Hex("ffb4da"), Hex("c8f5e4") }[ragam % 3]); m.SetColor("_Tepi", new Color(0.55f, 0.3f, 0.45f)); m.SetFloat("_Smoothness", 0.9f); break;
                    default: m.SetColor("_Bahan", new[] { Hex("ffc24a"), Hex("d8e0f0"), Hex("ff9a6a") }[ragam % 3]); m.SetFloat("_Campur", 0.62f); m.SetTexture("_Detail", TexT("Lantai_A")); m.SetFloat("_DetailKuat", 0.35f); m.SetFloat("_DetailSkala", 20f); m.SetTexture("_Emisi", TexT("Lantai_E")); m.SetColor("_EmisiWarna", Hex("35e0ff") * 2.2f); m.SetColor("_Tepi", new Color(0.35f, 0.25f, 0.9f)); m.SetFloat("_Metallic", 0.75f); m.SetFloat("_Smoothness", 0.72f); break;
                }
            }
            if (t != null) m.SetTexture("_BaseMap", t); m.SetColor("_BaseColor", c); m = Simpan(m, k); sudah[k] = m; return m;
        }

        // ------------------------------------------------------------ satu peta
        static Transform hias; static List<Bounds> kotak; static List<Vector3> jalur, drone; static List<Vector3> mata;
        static void Satu()
        {
            foreach (string f in new[] { "Mat" }) if (!AssetDatabase.IsValidFolder(P + T.kode + "/" + f)) AssetDatabase.CreateFolder(P + T.kode, f);
            sudah = new Dictionary<string, Material>(); kotak = new List<Bounds>();
            var scene = EditorSceneManager.OpenScene(Asal, OpenSceneMode.Single); string hasil = "Assets/Scenes/" + T.scene + ".unity"; EditorSceneManager.SaveScene(scene, hasil, false);
            Dictionary<string, GameObject> akar = scene.GetRootGameObjects().GroupBy(g => g.name).ToDictionary(g => g.Key, g => g.First());
            hias = new GameObject("Hiasan " + T.judul).transform; Camera cam = Camera.main; FilmPembuka film = cam.GetComponent<FilmPembuka>();
            drone = new List<Vector3>(); for (int i = 0; i <= 120; i++) { Vector3 p, l; film.Jalur(i / 120f, out p, out l); drone.Add(p); }
            mata = new List<Vector3>(); foreach (Transform t in akar["KameraStage"].transform) mata.Add(t.position);
            BuatJalur(); int ganti = 0;
            foreach (Renderer r in akar["StuntArena"].GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer) continue; Material[] m = r.sharedMaterials; for (int i = 0; i < m.Length; i++) if (m[i] != null) { m[i] = Arena(m[i]); ganti++; } r.sharedMaterials = m;
            }
            log += "material arena " + ganti + " slot, " + sudah.Count + " jenis\n";
            Suasana(akar, cam); Ganti(akar["StuntArena"].transform); Physics.SyncTransforms();
            Patung(akar["Kepala Raksasa"], film); Panggung(akar["StuntArena"].transform); Landmark(); Cuaca(); Npc(akar["NPC"]); Pahlawan(cam, film, akar);
            PetaInfo info = new GameObject("Info Map").AddComponent<PetaInfo>(); info.nomor = T.no; info.jumlah = Semua.Length; info.judul = T.judul; info.adegan = Semua.Select(x => x.scene).ToArray(); info.warna = Hex(T.tanda);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Foto(cam, akar["KameraStage"].transform);
        }

        static void BuatJalur()
        {
            jalur = new List<Vector3>(); Action<float, float, float> t = (x, y, z) => { Vector3 b = new Vector3(x, y, z); if (jalur.Count > 0) { Vector3 a = jalur[jalur.Count - 1]; int n = Mathf.Max(1, Mathf.RoundToInt(Vector3.Distance(a, b) / 6f)); for (int i = 1; i < n; i++) jalur.Add(Vector3.Lerp(a, b, (float)i / n)); } jalur.Add(b); };
            t(0, 150, -60); t(0, 150, 130); t(0, 136, 165); t(0, 92, 250); t(0, 92, 425); for (int d = 0; d <= 360; d += 20) t(15f * d / 360f, 114f - 22f * Mathf.Cos(d * Mathf.Deg2Rad), 453f + 22f * Mathf.Sin(d * Mathf.Deg2Rad)); t(15, 92, 490); t(15, 82, 655);
            for (int d = 10; d <= 180; d += 10) t(-45f + 60f * Mathf.Cos(d * Mathf.Deg2Rad), 82, 653f + 60f * Mathf.Sin(d * Mathf.Deg2Rad)); t(-105, 82, 423); for (int d = 15; d <= 720; d += 15) t(-75f + 30f * Mathf.Cos((180f + d) * Mathf.Deg2Rad), 82f - 42f * d / 720f, 423f + 30f * Mathf.Sin((180f + d) * Mathf.Deg2Rad)); t(-105, 8, 233); t(-105, 8, 60); t(-105, 4, -45);
        }
        static float KeJalur(Vector3 p, bool datar) { float m = 1e9f; foreach (Vector3 q in jalur) { Vector3 d = p - q; if (datar) d.y = 0f; m = Mathf.Min(m, d.sqrMagnitude); } return Mathf.Sqrt(m); }

        static void Suasana(Dictionary<string, GameObject> akar, Camera cam)
        {
            Material sky = new Material(Shader.Find("Skybox/Panoramic")); sky.SetTexture("_MainTex", TexT("Langit")); sky.SetFloat("_Mapping", 1f); sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT"); sky.SetFloat("_Exposure", T.langitTerang); sky.SetFloat("_Rotation", 0f); sky = Simpan(sky, "Langit");
            RenderSettings.skybox = sky; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = Hex(T.ambA); RenderSettings.ambientEquatorColor = Hex(T.ambB); RenderSettings.ambientGroundColor = Hex(T.ambC);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Exponential; RenderSettings.fogColor = Hex(T.kabut); RenderSettings.fogDensity = T.kabutTebal;
            Light s = akar["Sun"].GetComponent<Light>(); s.color = Hex(T.matahari); s.intensity = T.mKuat; s.transform.rotation = Quaternion.Euler(T.mTinggi, T.mPutar, 0f); RenderSettings.sun = s;
            Material laut = new Material(Shader.Find("StuntPeta/Lautan")); laut.SetTexture("_Derau", Tex("Umum/Tekstur/Derau")); laut.SetTexture("_Sky", TexT("Langit")); laut.SetVector("_SunDir", -s.transform.forward); laut.SetColor("_SunColor", Hex(T.matahari)); T.laut(laut); akar["Water"].GetComponent<MeshRenderer>().sharedMaterial = Simpan(laut, "Laut");
            Volume v = akar["Grafik Ultra"].GetComponent<Volume>(); string pp = P + T.kode + "/Mat/Warna.asset"; AssetDatabase.DeleteAsset(pp); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(v.sharedProfile), pp); VolumeProfile pr = AssetDatabase.LoadAssetAtPath<VolumeProfile>(pp); v.sharedProfile = pr;
            ColorAdjustments ca; if (pr.TryGet(out ca)) { ca.postExposure.Override(T.eksposur); ca.saturation.Override(T.saturasi); ca.contrast.Override(T.kontras); EditorUtility.SetDirty(ca); } Bloom bl; if (pr.TryGet(out bl)) { bl.intensity.Override(T.bloom); bl.threshold.Override(1.05f); EditorUtility.SetDirty(bl); } WhiteBalance wb; if (pr.TryGet(out wb)) { wb.temperature.Override(T.suhu); EditorUtility.SetDirty(wb); } EditorUtility.SetDirty(pr);
        }

        static GameObject Model(string n, Transform induk, Vector3 pos, Quaternion rot, Vector3 skala, bool bayang = false, int lapis = 0, bool diam = true)
        {
            string p = P + T.kode + "/Model/" + n + ".fbx"; GameObject a = AssetDatabase.LoadAssetAtPath<GameObject>(p); if (a == null) { log += "model hilang " + p + "\n"; return new GameObject(n); }
            GameObject g = (GameObject)PrefabUtility.InstantiatePrefab(a); g.name = n; g.transform.SetParent(induk, false); g.transform.SetPositionAndRotation(pos, rot); g.transform.localScale = skala;
            foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterials = r.sharedMaterials.Select(m => Hias(m.name.Replace(" (Instance)", ""))).ToArray(); r.shadowCastingMode = bayang ? ShadowCastingMode.On : ShadowCastingMode.Off; r.gameObject.layer = lapis; r.gameObject.isStatic = diam; }
            g.layer = lapis; g.isStatic = diam; return g;
        }
        static Bounds Kotak(GameObject g) { Renderer[] r = g.GetComponentsInChildren<Renderer>(); Bounds b = r[0].bounds; foreach (Renderer x in r) b.Encapsulate(x.bounds); return b; }

        /// Ganti balon, pelampung, palem, bebek dengan benda khas tema
        static void Ganti(Transform arena)
        {
            int n = 0, ke = 0; string[] khas = { "Terbang" };
            foreach (Transform t in arena.GetComponentsInChildren<Transform>(true).ToArray())
            {
                if (t == null || t.parent == null || t.name.EndsWith("(Clone)")) continue; string k = t.name.Split(' ', '(')[0]; if (k != "Palm" && k != "Balloon" && k != "Buoy" && k != "GiantDuck") continue;
                if (t.parent.name == k || t.GetComponentInChildren<MeshRenderer>() == null) continue; Bounds b = Kotak(t.gameObject); foreach (MeshRenderer r in t.GetComponentsInChildren<MeshRenderer>()) r.enabled = false; ke++;
                if (T.kode == "Galaksi" && k == "Palm") continue;
                if (k == "Palm") { float s = b.size.y / 8.5f * (0.85f + 0.4f * (float)acak.NextDouble()); Model("Pohon", t, t.position, Quaternion.Euler(0f, ke * 77f, 0f), Vector3.one * s / t.lossyScale.x, false, 9); }
                else if (k == "Balloon") Model("Terbang", t, b.center, Quaternion.Euler(0f, ke * 61f, 0f), Vector3.one * (b.size.y / 20f) / t.lossyScale.x, false, 0, false);
                else if (k == "Buoy") Model("Apung", t, new Vector3(b.center.x, b.min.y + b.size.y * 0.55f, b.center.z), Quaternion.Euler(0f, ke * 40f, 0f), Vector3.one * (b.size.y / 3.4f) / t.lossyScale.x, false, 0, false);
                else { string m = T.kode == "Neon" ? "Menara" : T.kode == "Lava" ? "Tengkorak" : T.kode == "Es" ? "Istana" : T.kode == "Permen" ? "Kue" : "Stasiun"; Model(m, hias, new Vector3(b.center.x, T.kode == "Galaksi" ? 30f : -1f, b.center.z), Quaternion.Euler(0f, ke * 50f, 0f), Vector3.one * 1.2f); }
                n++;
            }
            if (T.kode == "Galaksi") foreach (string g in new[] { "World", "World_Palms" }) { Transform w = arena.Find(g); if (w != null) w.gameObject.SetActive(false); }
            log += "benda diganti " + n + "\n";
        }

        static void Panggung(Transform arena)
        {
            Transform g = new GameObject("Panggung").transform; g.SetParent(hias, false); int nt = 0, np = 0;
            foreach (Transform t in arena.GetComponentsInChildren<Transform>())
            {
                if (!t.name.StartsWith("Platform_") || t.parent.name.StartsWith("Platform_")) continue; string[] u = t.name.Substring(9).Split(' ', '(')[0].Split('x'); float w, d; if (u.Length != 2 || !float.TryParse(u[0], out w) || !float.TryParse(u[1], out d)) continue;
                Vector3 p = t.position; float ting = p.y > 60f ? Mathf.Clamp(Mathf.Max(w, d) * 0.72f, 24f, 52f) : p.y + 4f; Model("Bawah", g, p + Vector3.down * 3.7f, Quaternion.identity, new Vector3(w * 0.97f, ting, d * 0.97f)); np++;
                // tiang di sisi panjang
                for (float z = -d * 0.5f + 7f; z <= d * 0.5f - 6f; z += 11f) foreach (float s in new[] { -1f, 1f }) { Vector3 q = p + new Vector3(s * (w * 0.5f - 1.1f), 0f, z); if (Tancap(q, g)) nt++; }
            }
            Model("Bawah", g, new Vector3(0f, 88.6f, 325f), Quaternion.identity, new Vector3(25f, 26f, 97f)); Model("Bawah", g, new Vector3(-105f, 4.6f, 113f), Quaternion.identity, new Vector3(25f, 9f, 97f));
            for (float z = 281f; z <= 371f; z += 10f) foreach (float s in new[] { -1f, 1f }) if (Tancap(new Vector3(s * 13.4f, 91.2f, z), g, false)) nt++;
            for (float z = 69f; z <= 160f; z += 13f) foreach (float s in new[] { -1f, 1f }) if (Tancap(new Vector3(-105f + s * 13.4f, 7.2f, z), g, false)) nt++;
            float yg = T.kode == "Galaksi" ? 0f : -0.2f;
            foreach (Vector4 v in new[] { new Vector4(0, 150, 83, 0), new Vector4(0, 92, 290, 0), new Vector4(0, 92, 377, 0), new Vector4(15, 82, 607, 0), new Vector4(-105, 82, 549, 0), new Vector4(-105, 8, 229, 0), new Vector4(-105, 8, 167, 0), new Vector4(-105, 4, 19, 0) })
                Model("Gapura", g, new Vector3(v.x, v.y + yg, v.z), Quaternion.Euler(0f, v.w, 0f), Vector3.one, true);
            log += "panggung " + np + ", tiang " + nt + ", gapura 8\n";
        }
        static bool Tancap(Vector3 p, Transform g, bool cek = true)
        {
            if (cek) { RaycastHit h; if (!Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out h, 3f, ~0, QueryTriggerInteraction.Ignore)) return false; p.y = h.point.y; if (Physics.CheckCapsule(p + Vector3.up * 1.2f, p + Vector3.up * 4f, 0.7f, ~0, QueryTriggerInteraction.Ignore) || KeJalur(p, false) < 9f) return false; }
            Vector3 dekat = jalur.OrderBy(q => (q - p).sqrMagnitude).First(); Vector3 a = dekat - p; a.y = 0f; Model("Tiang", g, p, a.sqrMagnitude > 1f ? Quaternion.LookRotation(a) * Quaternion.Euler(0f, T.kode == "Permen" ? -90f : 0f, 0f) : Quaternion.identity, Vector3.one * 1.15f, false, 8); return true;
        }

        static bool Bebas(Bounds b, float jarakJalur, bool fisik = true)
        {
            Bounds c = b; c.Expand(4f); foreach (Bounds k in kotak) if (k.Intersects(c)) return false;
            foreach (Vector3 p in drone) if (Mathf.Sqrt(b.SqrDistance(p)) < 7f) return false; foreach (Vector3 p in mata) if (Mathf.Sqrt(b.SqrDistance(p)) < 9f) return false;
            foreach (Vector3 p in jalur) if (Mathf.Sqrt(b.SqrDistance(p + Vector3.up * 3f)) < jarakJalur) return false;
            return !fisik || !Physics.OverlapBox(b.center, b.extents * 0.9f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore).Any(k => !k.name.StartsWith("Terrain") && !k.transform.parent.name.StartsWith("Terrain") && !k.name.StartsWith("Forest") && !k.name.StartsWith("Town"));
        }

        static void Patung(GameObject lama, FilmPembuka film)
        {
            Object.DestroyImmediate(lama); Transform akar = new GameObject("Kepala Raksasa").transform; int n = Tempat.Length, geser = 0, gagal = 0; List<int> urut = new List<int>(); while (urut.Count < n) urut.AddRange(Enumerable.Range(0, 10).OrderBy(x => acak.Next()));
            for (int i = 1; i < n; i++) if (urut[i] == urut[i - 1]) { int a = (i + 4) % n; int x = urut[i]; urut[i] = urut[a]; urut[a] = x; }
            for (int i = 0; i < n; i++)
            {
                float[] q = Tempat[i]; string nm = Nama[urut[i]]; bool jumbo = q[6] > 70f; Vector3 pos = new Vector3(q[0], q[1], q[2]), lihat = new Vector3(q[3], q[4], q[5]); float h = q[6] * (0.9f + 0.25f * (float)acak.NextDouble());
                // 0 = kepala saja, 1 = seluruh badan, 2 = boneka kepala besar / kepala bercincin
                int bentuk = T.kode == "Permen" ? (i % 3 == 0 ? 0 : 2) : T.kode == "Galaksi" ? (i % 3 == 0 ? 2 : i % 3 == 1 ? 1 : 0) : (i + T.no) % 3 == 0 ? 0 : 1;
                Vector3 arah = lihat - pos; arah.y = 0f; Quaternion rot = Quaternion.LookRotation(arah); Vector3 luar = -arah.normalized; Vector3 samping = Vector3.Cross(Vector3.up, luar) * ((float)acak.NextDouble() - 0.5f) * (jumbo ? 50f : 12f);
                GameObject g = new GameObject((i + 1).ToString("00") + (jumbo ? " JUMBO " : " ") + nm); g.transform.SetParent(akar, false); g.transform.SetPositionAndRotation(pos, rot); GameObject m = new GameObject("Model"); m.transform.SetParent(g.transform, false);
                float tinggi = h; int ragam = (urut[i] + T.no) % 3;
                if (bentuk == 0 || (bentuk == 2 && T.kode == "Galaksi")) { float s = Kepala(nm, m.transform, h, ragam); if (bentuk == 2) { GameObject c = Model("Gapura", m.transform, Vector3.zero, Quaternion.identity, Vector3.one, false, 0, false); c.transform.localRotation = Quaternion.Euler(78f, 12f, 0f); c.transform.localScale = Vector3.one * h / 25f; c.transform.localPosition = Quaternion.Euler(78f, 12f, 0f) * new Vector3(0f, -7f, 0f) * (h / 25f) + Vector3.up * h * 0.45f; } }
                else
                {
                    tinggi = h * (jumbo ? 1.45f : 1.7f); float[] tk = TitikKepala[nm]; float s = tinggi / tk[3];
                    GameObject b = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(P + "Patung/Model/Patung_" + nm + ".fbx")); b.transform.SetParent(m.transform, false); b.transform.localScale = Vector3.one * s; Baju(b, ragam);
                    if (bentuk == 2) { GameObject k = new GameObject("KepalaBesar"); k.transform.SetParent(m.transform, false); float hk = tinggi * 0.50f; Kepala(nm, k.transform, hk, ragam); k.transform.localPosition = new Vector3(tk[0], tk[1], tk[2]) * s + Vector3.down * hk * 0.34f + Vector3.forward * hk * 0.02f; }
                    bool tenggelam = T.kode == "Lava" && pos.y < 60f; pos.y = tenggelam ? -tinggi * 0.14f : Mathf.Max(pos.y + h * 0.5f - tinggi * 0.86f, -1f);
                    if (!tenggelam && pos.y > 6f) { float a = tinggi * 0.62f; Model("Bawah", m.transform, Vector3.zero, Quaternion.identity, Vector3.one, false, 0, false).transform.localScale = new Vector3(a, a * 0.8f, a); foreach (Transform t in m.transform) if (t.name == "Bawah") { t.localPosition = Vector3.up * 0.02f * tinggi; t.localRotation = Quaternion.identity; } }
                }
                g.transform.position = pos + samping; Bounds kb = Kotak(g); int coba = 0;
                while (!Bebas(kb, 11f) && coba < 60) { g.transform.position += luar * 7f; if (coba % 15 == 14) { g.transform.position = pos; g.transform.localScale *= 0.78f; } kb = Kotak(g); coba++; } if (coba > 0) geser++; if (coba >= 60) { gagal++; log += "TIDAK MUAT " + g.name + "\n"; Object.DestroyImmediate(g); continue; }
                kotak.Add(kb); arah = lihat - g.transform.position; arah.y = 0f; g.transform.rotation = Quaternion.LookRotation(arah); foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
                KepalaRaksasa kr = g.AddComponent<KepalaRaksasa>(); kr.model = m.transform; kr.mengaum = nm == "Karakter2" || nm == "Karakter7" || nm == "Karakter6"; kr.roar = nm == "Karakter2" ? film.roarKarakter2 : nm == "Karakter7" ? film.roarKarakter7 : nm == "Karakter6" ? film.roarKarakter6 : null;
                kr.jarakRoar = jumbo ? q[6] * 2.4f : q[6] * 3.6f; kr.apung = Mathf.Clamp(h * 0.03f, 0.6f, 3f) * (T.kode == "Lava" && pos.y < 0f ? 0.3f : 1f); kr.kaliSuara = jumbo ? 2f : 1f;
            }
            log += "patung " + kotak.Count + ", digeser " + geser + ", gagal " + gagal + "\n";
        }
        static float Kepala(string nm, Transform induk, float h, int ragam)
        {
            GameObject k = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/StuntMain/Kepala/Kepala_" + nm + ".fbx")); k.transform.SetParent(induk, false); k.transform.localPosition = Vector3.zero; k.transform.localRotation = Quaternion.identity;
            float s = h * (KaliKepala.ContainsKey(nm) ? KaliKepala[nm] : 1f) / k.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size.y; k.transform.localScale = Vector3.one * s; Baju(k, ragam); return s;
        }
        static readonly Dictionary<string, Material> asliMat = new Dictionary<string, Material>();
        static void Baju(GameObject g, int ragam)
        {
            foreach (MeshRenderer r in g.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterials = r.sharedMaterials.Select(m =>
            {
                string n = m.name; Material a; if (!asliMat.TryGetValue(n, out a) || a == null) { string[] c = AssetDatabase.FindAssets(n + " t:Material", new[] { "Assets/StuntCharacters" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => Path.GetFileNameWithoutExtension(x) == n).ToArray(); a = c.Length > 0 ? AssetDatabase.LoadAssetAtPath<Material>(c[0]) : m; if (c.Length == 0) log += "material karakter hilang " + n + "\n"; asliMat[n] = a; }
                return Patung(a, ragam);
            }).ToArray();
        }

        static void Landmark()
        {
            Transform g = new GameObject("Landmark").transform; g.SetParent(hias, false); int jadi = 0, coba = 0;
            while (jadi < T.nLandmark && coba < 2600)
            {
                coba++; string n = T.landmark[(jadi + coba / 60) % T.landmark.Length]; float jauh = (float)acak.NextDouble(), a = (float)acak.NextDouble() * 6.2832f, rr = 120f + 520f * Mathf.Pow(jauh, 0.8f); Vector3 p = new Vector3(-40f + Mathf.Cos(a) * rr, 0f, 290f + Mathf.Sin(a) * rr * 1.15f); float s = Mathf.Lerp(T.skalaMin, T.skalaMaks, (float)acak.NextDouble()) * Mathf.Lerp(0.85f, 1.25f, jauh); float y = -2f;
                RaycastHit h; if (T.kode != "Galaksi" && Physics.Raycast(new Vector3(p.x, 900f, p.z), Vector3.down, out h, 1000f, ~0, QueryTriggerInteraction.Ignore)) { if (h.point.y > 3f) { if (!h.collider.name.StartsWith("Terrain") && !(h.collider.transform.parent != null && h.collider.transform.parent.name.StartsWith("Terrain"))) continue; y = h.point.y - 6f; if (y > 60f) continue; } }
                if (T.kode == "Galaksi") y = Mathf.Lerp(-10f, 230f, (float)acak.NextDouble()) + (n.StartsWith("Planet") ? 30f : 0f);
                if (T.kode == "Permen" && n == "Donat") y = Mathf.Lerp(40f, 190f, (float)acak.NextDouble()); if (n == "EsKrim") y += 38f * s;
                Quaternion q = Quaternion.Euler(0f, (float)acak.NextDouble() * 360f, 0f); if (n.StartsWith("Lolipop") || n == "Tengkorak" || n.StartsWith("Gedung")) { Vector3 d = new Vector3(-40f, 0f, 290f) - p; d.y = 0f; q = Quaternion.LookRotation(d) * Quaternion.Euler(0f, ((float)acak.NextDouble() - 0.5f) * 50f, 0f); } if (n == "Donat") q = Quaternion.Euler(60f, q.eulerAngles.y, 0f); if (n == "Asteroid") q = Random(); if (n == "Roket") q = Quaternion.Euler((float)acak.NextDouble() * 40f - 20f, q.eulerAngles.y, (float)acak.NextDouble() * 50f - 25f);
                GameObject o = Model(n, g, new Vector3(p.x, y, p.z), q, Vector3.one * s, false, 0, false); Bounds b = Kotak(o); if (!Bebas(b, 26f, false)) { Object.DestroyImmediate(o); continue; }
                kotak.Add(b); jadi++;
                if (T.kode == "Galaksi" || n == "Donat") { HiasGerak k = o.AddComponent<HiasGerak>(); k.putar = n == "Stasiun" ? 5f : n.StartsWith("Planet") ? 1.5f : n == "Roket" ? 0f : 4f; k.apung = n == "Roket" ? 6f : 2.5f; k.detik = 9f + jadi % 5; } else foreach (Transform t in o.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            }
            for (int i = 0; i < 12; i++) // benda terbang yang mengitari arena
            {
                float a = i * 0.5236f + 0.2f; Vector3 p = new Vector3(-40f + Mathf.Cos(a) * (150f + i % 3 * 60f), 120f + (i * 37) % 90, 290f + Mathf.Sin(a) * (300f + i % 4 * 30f)); GameObject o = Model("Terbang", g, p, Quaternion.identity, Vector3.one * (T.kode == "Neon" || T.kode == "Galaksi" ? 0.9f : 1.1f), false, 0, false); Bounds b = Kotak(o); b.Expand(20f); if (!Bebas(b, 14f, false)) { Object.DestroyImmediate(o); continue; }
                HiasGerak k = o.AddComponent<HiasGerak>(); if (T.kode == "Neon" || T.kode == "Galaksi") { k.edar = 10f; k.detik = 6f; } else { k.putar = 9f; k.apung = 5f; k.detik = 8f; }
            }
            log += "landmark " + jadi + " dari " + coba + " percobaan\n";
        }
        static Quaternion Random() { return Quaternion.Euler((float)acak.NextDouble() * 360f, (float)acak.NextDouble() * 360f, (float)acak.NextDouble() * 360f); }

        // ------------------------------------------------------------ cuaca
        static void Cuaca()
        {
            GameObject g = new GameObject("Cuaca"); CuacaPeta c = g.AddComponent<CuacaPeta>(); ParticleSystem p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); bool kotakan = T.kode == "Permen";
            Material dasar = AssetDatabase.LoadAssetAtPath<Material>("Assets/StuntGrafik/Generated/" + (kotakan ? "Partikel_Konfeti" : "Partikel_Lembut") + ".mat"); Material mt = new Material(dasar); mt.SetFloat("_Terang", T.kode == "Lava" ? 5f : T.kode == "Neon" ? 3.5f : T.kode == "Galaksi" ? 2.5f : 1.1f); mt = Simpan(mt, "Cuaca");
            ParticleSystem.MainModule m = p.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 420; m.prewarm = true; m.loop = true; m.duration = 6f; m.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f); m.startSpeed = 0f;
            ParticleSystem.ShapeModule s = p.shape; s.shapeType = ParticleSystemShapeType.Box; s.scale = new Vector3(44f, 22f, 44f); ParticleSystem.EmissionModule e = p.emission; e.rateOverTime = 65f;
            ParticleSystem.VelocityOverLifetimeModule v = p.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mt; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
            Func<float, float, ParticleSystem.MinMaxCurve> K = (a, b) => new ParticleSystem.MinMaxCurve(a, b); ParticleSystem.NoiseModule nz = p.noise; nz.enabled = true; nz.frequency = 0.25f; nz.quality = ParticleSystemNoiseQuality.Low;
            switch (T.kode)
            {
                case "Es": m.startSize = K(0.05f, 0.16f); m.startColor = new Color(1f, 1f, 1f, 0.95f); v.x = K(-1.5f, -0.3f); v.y = K(-3.2f, -1.6f); v.z = K(-0.8f, 0.8f); nz.strength = 0.7f; break;
                case "Lava": m.startSize = K(0.035f, 0.11f); m.startColor = new ParticleSystem.MinMaxGradient(Hex("ff7a1a"), Hex("ffd060")); v.x = K(-0.8f, 0.8f); v.y = K(0.8f, 2.6f); v.z = K(-0.8f, 0.8f); nz.strength = 1.2f; c.atas = -1f; break;
                case "Neon": m.startSize = K(0.018f, 0.03f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.4f, 0.9f, 1f, 0.55f), new Color(1f, 0.45f, 0.9f, 0.55f)); v.x = K(-1.5f, -1.4f); v.y = K(-24f, -19f); v.z = K(0f, 0f); nz.enabled = false; r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = 1f; r.velocityScale = 0.045f; m.startLifetime = K(0.9f, 1.3f); e.rateOverTime = 300f; c.atas = 9f; break;
                case "Permen": m.startSize = K(0.06f, 0.13f); Gradient gr = new Gradient { mode = GradientMode.Fixed }; gr.SetKeys(new[] { new GradientColorKey(Hex("ff5f8a"), 0.2f), new GradientColorKey(Hex("5fcaff"), 0.4f), new GradientColorKey(Hex("ffe06a"), 0.6f), new GradientColorKey(Hex("9cf0ae"), 0.8f), new GradientColorKey(Hex("c79bff"), 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }); m.startColor = new ParticleSystem.MinMaxGradient(gr) { mode = ParticleSystemGradientMode.RandomColor }; v.x = K(-0.6f, 0.6f); v.y = K(-1.6f, -0.8f); v.z = K(-0.6f, 0.6f); nz.strength = 0.5f; m.startRotation = K(0f, 6.28f); e.rateOverTime = 34f; break;
                default: m.startSize = K(0.02f, 0.07f); m.startColor = new ParticleSystem.MinMaxGradient(new Color(0.7f, 0.85f, 1f, 0.9f), new Color(0.95f, 0.7f, 1f, 0.9f)); v.x = K(-0.3f, 0.3f); v.y = K(-0.2f, 0.3f); v.z = K(-0.3f, 0.3f); nz.strength = 0.25f; break;
            }
            ParticleSystem.ColorOverLifetimeModule cl = p.colorOverLifetime; cl.enabled = true; Gradient pd = new Gradient(); pd.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(1f, 0.8f), new GradientAlphaKey(0f, 1f) }); cl.color = pd;
        }

        // ------------------------------------------------------------ NPC: barisan lebih panjang dan bentuknya beda tiap peta
        static Vector2 Formasi(int i)
        {
            int r = i / 3, c = i % 3;
            switch (T.kode)
            {
                case "Neon": return new Vector2((c - 1) * 2.9f + (r % 2 == 0 ? -0.8f : 0.8f), r * 5.2f);                                  // selang-seling
                case "Lava": return new Vector2(2.4f * Mathf.Sin(r * 1.05f) + (c - 1) * 2.3f, r * 5.1f + (c == 1 ? 0.9f : 0f));          // ular
                case "Es": { int k = i / 9, o = i % 9 - 4; return new Vector2(o * 1.25f, k * 15.5f + Mathf.Abs(o) * 1.9f); }             // anak panah
                case "Permen": { int b = i / 5, s = i % 5; return s < 3 ? new Vector2((s - 1) * 3.2f, b * 8.2f) : new Vector2((s - 3.5f) * 3.2f, b * 8.2f + 4.1f); } // papan catur
                default: { int k = i / 9, o = i % 9; if (o == 8) return new Vector2(0f, k * 15f + 5f); float a = o * Mathf.PI / 4f; return new Vector2(Mathf.Sin(a) * 4.3f, k * 15f + 5f - Mathf.Cos(a) * 5f); } // lingkaran
            }
        }
        static void Npc(GameObject g)
        {
            foreach (string n in new[] { "Karakter2", "Karakter7" }) { if (TexT("NPC_" + n) == null) { log += "tekstur NPC_" + n + " belum ada, warna NPC dibiarkan (scripts/peta/npc_warna.py)\n"; continue; } Material a = new Material(AssetDatabase.LoadAssetAtPath<Material>("Assets/StuntMain/NPC/" + n + "_NPC.mat")); a.SetTexture("_BaseMap", TexT("NPC_" + n)); if (T.kode == "Neon") Nyala(a, Color.white * 0.35f, TexT("NPC_" + n)); sudah["NPC_" + n] = Simpan(a, "NPC_" + n); }
            string[] baris = { "Karakter2 3x9 - 05 Runway", "Karakter2 3x9 - 16 Dermaga", "Karakter7 3x3 - 06 Bandul dan Palu", "Karakter7 3x3 - 18 Finish" }; Vector3[] depan = { new Vector3(0f, 92f, 311f), new Vector3(-105f, 8f, 223f), new Vector3(0f, 92f, 410f), new Vector3(-105f, 4f, -6f) }; float[] arah = { 1f, -1f, 1f, -1f }; string lp = "";
            for (int b = 0; b < 4; b++)
            {
                Transform t = g.transform.Find(baris[b]); int i = 0; if (t == null) { log += "barisan hilang " + baris[b] + "\n"; continue; }
                foreach (NPC n in t.GetComponentsInChildren<NPC>(true))
                {
                    Vector2 f = b < 2 ? Formasi(i) : new Vector2((i % 3 - 1) * 2.6f + (i / 3 % 2 == 0 ? 0f : 0.9f), i / 3 * 2.6f); Vector3 p = depan[b] + new Vector3(f.x * arah[b], 0f, f.y * arah[b]); RaycastHit h; if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 4f, ~0, QueryTriggerInteraction.Ignore)) p.y = h.point.y; else lp += n.name + " tidak menapak; ";
                    n.transform.position = p; if (i % 2 == 0 && sudah.ContainsKey(n.karakter7 ? "NPC_Karakter7" : "NPC_Karakter2")) foreach (Renderer r in n.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = sudah[n.karakter7 ? "NPC_Karakter7" : "NPC_Karakter2"]; i++;
                }
                lp += baris[b] + " " + i + "; ";
            }
            // bola besar minggir supaya jalur barisan bersih
            int k = 0; foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(x => x.name.StartsWith("SoccerBall") && x.GetComponent<Rigidbody>() != null)) { if (t.position.z > 300f && t.position.z < 376f && Mathf.Abs(t.position.x) < 14f) { t.position = new Vector3(k % 2 == 0 ? -9.2f : 9.2f, t.position.y, 314f + k * 8f); k++; } }
            log += "npc: " + lp + " bola dipindah " + k + "\n";
        }

        static void Pahlawan(Camera cam, FilmPembuka film, Dictionary<string, GameObject> akar)
        {
            film.urut = T.urutFilm; film.formasi = T.formasiFilm; EditorUtility.SetDirty(film);
            GantiKarakter g = cam.GetComponent<GantiKarakter>(); BikeRider a = g.karakter[g.aktif], b = g.karakter[T.aktif];
            if (a != b)
            {
                b.transform.SetPositionAndRotation(a.transform.position, a.transform.rotation); b.bike.transform.SetPositionAndRotation(a.bike.transform.position, a.bike.transform.rotation);
                a.gameObject.SetActive(false); a.bike.gameObject.SetActive(false); b.gameObject.SetActive(true); b.bike.gameObject.SetActive(true); g.aktif = T.aktif; cam.GetComponent<KameraStunt>().target = b; SuaraLatar l = cam.GetComponent<SuaraLatar>(); if (l != null) { l.pemain = b; EditorUtility.SetDirty(l); } EditorUtility.SetDirty(g); EditorUtility.SetDirty(cam.GetComponent<KameraStunt>());
            }
        }

        // ------------------------------------------------------------ foto
        static void Foto(Camera cam, Transform stage)
        {
            const int w = 640, h = 360; Vector4[] tambah = { new Vector4(0, 153.2f, -34, 0), new Vector4(0, 95.5f, 296, 0), new Vector4(-105, 12, 244, 180), new Vector4(-105, 8, 6, 180), new Vector4(20, 156, 60, 200) }; int n = stage.childCount + tambah.Length; Texture2D l = new Texture2D(w * 4, h * ((n + 3) / 4), TextureFormat.RGB24, false); RenderTexture rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Vector3 p0 = cam.transform.position; Quaternion r0 = cam.transform.rotation; float f0 = cam.fieldOfView; int br = (n + 3) / 4;
            for (int i = 0; i < n; i++)
            {
                if (i < stage.childCount) { Transform t = stage.GetChild(i); cam.transform.SetPositionAndRotation(t.position, t.rotation); cam.fieldOfView = t.GetComponent<Camera>().fieldOfView; } else { Vector4 v = tambah[i - stage.childCount]; cam.transform.SetPositionAndRotation(new Vector3(v.x, v.y, v.z), Quaternion.Euler(9f, v.w, 0f)); cam.fieldOfView = 58f; }
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; l.ReadPixels(new Rect(0, 0, w, h), (i % 4) * w, (br - 1 - i / 4) * h); RenderTexture.active = null;
            }
            cam.transform.SetPositionAndRotation(p0, r0); cam.fieldOfView = f0; File.WriteAllBytes("Rekaman/Tes/peta_" + T.no + ".jpg", l.EncodeToJPG(72)); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(l);
        }
    }
}
