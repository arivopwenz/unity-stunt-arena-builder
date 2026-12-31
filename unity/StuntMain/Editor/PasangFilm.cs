using System.Collections.Generic;
using System.IO;
using System.Linq;
using StuntCharacters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StuntMain.EditorTools
{
    /// Film pembukaan, roar, idle Karakter7, dan kepala raksasa di setiap stage.
    /// Jalankan lagi setelah menu 5, karena menu 5 membuat ulang NPC.
    public static class PasangFilm
    {
        const string K = "Assets/StuntMain/Kepala/";
        class Taruh { public string nama; public Vector3 pos, lihat; public float tinggi; public Taruh(string n, float x, float y, float z, float lx, float ly, float lz, float t) { nama = n; pos = new Vector3(x, y, z); lihat = new Vector3(lx, ly, lz); tinggi = t; } }

        // posisi dasar, titik yang dihadapi (arah datangnya pemain), tinggi (m)
        static readonly Taruh[] Daftar =
        {
            new Taruh("Karakter2", -46, 138, 70, 0, 151, -15, 25), new Taruh("Karakter7", 47, 138, 74, 0, 151, -15, 25),
            new Taruh("Karakter6", -60, 92, 222, 0, 130, 140, 29), new Taruh("Karakter3", 60, 92, 228, 0, 130, 140, 27),
            new Taruh("Karakter1", -46, 79, 352, 0, 92, 290, 25), new Taruh("Karakter5", 46, 79, 360, 0, 92, 290, 25),
            new Taruh("Karakter4", -48, 80, 450, 0, 94, 390, 25), new Taruh("Karakter8", 52, 78, 520, 10, 90, 470, 26),
            new Taruh("Karakter10", 60, 68, 578, 15, 88, 520, 26),
            new Taruh("Karakter7", 15, 62, 768, 15, 84, 650, 44),
            new Taruh("Karakter9", -155, 66, 500, -105, 84, 565, 27), new Taruh("Karakter2", -52, 64, 505, -105, 84, 570, 27),
            new Taruh("Karakter6", -152, 18, 330, -105, 30, 410, 29), new Taruh("Karakter5", -62, 14, 300, -105, 25, 380, 25),
            new Taruh("Karakter8", -172, 5, 162, -105, 10, 228, 27), new Taruh("Karakter1", -48, 9, 162, -105, 10, 228, 27),
            new Taruh("Karakter4", -158, 5, 92, -105, 12, 162, 26), new Taruh("Karakter3", -62, 8, 88, -105, 12, 162, 26),
            new Taruh("Karakter7", -160, 3, -100, -105, 8, 25, 40), new Taruh("Karakter6", -105, 3, -122, -105, 8, 25, 42), new Taruh("Karakter2", -50, 3, -100, -105, 8, 25, 40),
            // SUPER RAKSASA: melayang di luar lintasan, satu untuk tiap karakter, plus tiga di belakang finish
            new Taruh("Karakter6", 165, 72, 150, 0, 150, -10, 100), new Taruh("Karakter2", 172, 52, 325, 0, 100, 210, 98), new Taruh("Karakter8", 190, 34, 620, 0, 90, 500, 88),
            new Taruh("Karakter3", 118, 42, 870, 10, 90, 640, 118), new Taruh("Karakter5", -130, 42, 880, -50, 84, 690, 118),
            new Taruh("Karakter9", -292, 26, 585, -105, 84, 640, 95), new Taruh("Karakter10", -272, 22, 400, -105, 60, 480, 80),
            new Taruh("Karakter1", -275, 14, 110, -105, 10, 215, 98), new Taruh("Karakter4", -270, 30, -50, -80, 60, 60, 88),
            new Taruh("Karakter7", -105, 32, -370, -105, 8, 25, 135), new Taruh("Karakter2", 48, 8, -290, -90, 8, 25, 112), new Taruh("Karakter6", -262, 8, -300, -115, 8, 25, 115),
        };
        const float BatasJumbo = 70f;
        // aksesori tinggi (tanduk, topi) tidak ikut dihitung sebagai tinggi wajah
        static readonly Dictionary<string, float> Kali = new Dictionary<string, float> { { "Karakter4", 1.45f }, { "Karakter10", 1.3f }, { "Karakter8", 1.35f }, { "Karakter7", 1.2f }, { "Karakter9", 1.15f } };

        static readonly Vector3[] Jalur =
        {
            new Vector3(-30, 186, -72), new Vector3(-24, 173, 20), new Vector3(-12, 184, 106), new Vector3(-14, 148, 205), new Vector3(-33, 121, 295), new Vector3(-36, 124, 385),
            new Vector3(-46, 128, 465), new Vector3(-18, 116, 555), new Vector3(34, 116, 628), new Vector3(-40, 120, 716), new Vector3(-152, 114, 668), new Vector3(-158, 112, 545),
            new Vector3(-176, 96, 430), new Vector3(-176, 62, 320), new Vector3(-150, 42, 222), new Vector3(-132, 40, 130), new Vector3(-130, 42, 72), new Vector3(-108, 40, 40),
        };
        static readonly Vector3[] Lihat =
        {
            new Vector3(0, 150, 5), new Vector3(0, 150, 90), new Vector3(0, 134, 180), new Vector3(0, 96, 270), new Vector3(0, 92, 365), new Vector3(2, 100, 445),
            new Vector3(10, 90, 530), new Vector3(16, 84, 610), new Vector3(-25, 82, 690), new Vector3(-100, 84, 668), new Vector3(-105, 86, 575), new Vector3(-104, 84, 470),
            new Vector3(-88, 52, 400), new Vector3(-104, 22, 300), new Vector3(-105, 9, 175), new Vector3(-105, 9, 80), new Vector3(-105, 7, -5), new Vector3(-105, 27, -88),
        };

        [MenuItem("Stunt Main/7. Pasang Film Pembuka, Roar, dan Kepala Raksasa", false, 7)]
        public static void Pasang()
        {
            var scene = EditorSceneManager.GetActiveScene();
            string log = "";
            AudioClip rh = Klip("Roar_Karakter2"), rv = Klip("Roar_Karakter7"), rt = Klip("Roar_Karakter6");
            AudioClip[] kaget = Enumerable.Range(1, 8).Select(i => Klip("Kaget_" + i)).ToArray();
            Transform[] semua = scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<Transform>(true)).ToArray();

            // pose untuk pemain
            foreach (BikeRider b in semua.Select(t => t.GetComponent<BikeRider>()).Where(x => x != null))
            {
                PoseKarakter p = b.GetComponent<PoseKarakter>(); if (p == null) p = b.gameObject.AddComponent<PoseKarakter>();
                p.tanganDepan = b.name == "Karakter7"; EditorUtility.SetDirty(p);
            }
            // pose untuk NPC lewat prefab
            foreach (string n in new[] { "Karakter2_NPC", "Karakter7_NPC" })
            {
                string path = "Assets/StuntMain/NPC/" + n + ".prefab";
                GameObject g = PrefabUtility.LoadPrefabContents(path);
                NPC npc = g.GetComponent<NPC>();
                PoseKarakter p = npc.dekat.GetComponent<PoseKarakter>(); if (p == null) p = npc.dekat.AddComponent<PoseKarakter>();
                p.tanganDepan = n == "Karakter7_NPC"; npc.pose = p; npc.karakter7 = n == "Karakter7_NPC"; npc.kaliDekat = npc.karakter7 ? 1.7f : 1f;
                PrefabUtility.SaveAsPrefabAsset(g, path); PrefabUtility.UnloadPrefabContents(g);
            }
            BarisanNPC bar = semua.Select(t => t.GetComponent<BarisanNPC>()).First(x => x != null);
            bar.roarKarakter2 = rh; bar.roarKarakter7 = rv; bar.kaget = kaget; EditorUtility.SetDirty(bar);

            Camera cam = Camera.main;
            NyawaPemain ny = cam.GetComponent<NyawaPemain>(); ny.kaget = kaget; EditorUtility.SetDirty(ny);

            // kepala raksasa
            GameObject lama = GameObject.Find("Kepala Raksasa"); if (lama != null) Object.DestroyImmediate(lama);
            Transform akar = new GameObject("Kepala Raksasa").transform;
            foreach (string n in Daftar.Select(d => d.nama).Distinct()) log += Impor(n);
            List<Bounds> kotak = new List<Bounds>();
            int no = 0;
            foreach (Taruh d in Daftar)
            {
                no++;
                GameObject g = new GameObject(no.ToString("00") + (d.tinggi > BatasJumbo ? " JUMBO " : " ") + d.nama); g.transform.SetParent(akar, false);
                Vector3 arah = d.lihat - d.pos; arah.y = 0f;
                g.transform.SetPositionAndRotation(d.pos, Quaternion.LookRotation(arah));
                GameObject m = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(K + "Kepala_" + d.nama + ".fbx"), g.transform);
                m.name = "Model"; m.transform.localPosition = Vector3.zero; m.transform.localRotation = Quaternion.identity; m.transform.localScale = Vector3.one;
                Bounds asal = m.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                float s = d.tinggi * (Kali.ContainsKey(d.nama) ? Kali[d.nama] : 1f) / asal.size.y;
                m.transform.localScale = Vector3.one * s;
                KepalaRaksasa k = g.AddComponent<KepalaRaksasa>(); k.model = m.transform;
                k.mengaum = d.nama == "Karakter2" || d.nama == "Karakter7" || d.nama == "Karakter6";
                k.roar = d.nama == "Karakter2" ? rh : d.nama == "Karakter7" ? rv : d.nama == "Karakter6" ? rt : null;
                k.jarakRoar = d.tinggi > BatasJumbo ? d.tinggi * 2.4f : d.tinggi * 3.6f;
                k.apung = Mathf.Clamp(d.tinggi * 0.035f, 0.9f, 3.5f); k.kaliSuara = d.tinggi > BatasJumbo ? 2f : 1f;
                Bounds w = m.GetComponentInChildren<Renderer>().bounds; kotak.Add(w);
                log += g.name + " bounds " + w.center.ToString("F0") + " " + w.size.ToString("F0") + "\n";
            }

            Physics.SyncTransforms();
            for (int i = 0; i < kotak.Count; i++)
            {
                Bounds b = kotak[i]; string kena = string.Join(",", Physics.OverlapBox(b.center, b.extents * 0.8f).Select(c => c.name).Distinct().Take(5));
                if (kena.Length > 0) log += "TEMBUS " + (i + 1) + " " + Daftar[i].nama + ": " + kena + "\n";
                for (int j = i + 1; j < kotak.Count; j++) if (b.Intersects(kotak[j])) log += "TUMPUK " + (i + 1) + " & " + (j + 1) + "\n";
            }

            // tiang palu dimulai dari permukaan platform (92 m), tidak menggantung di bawahnya
            foreach (Transform t in semua.Where(x => x != null && x.name == "Windmill_Tower" && x.parent != null && x.parent.name == "06_Pendulum"))
            {
                t.position = new Vector3(t.position.x, 91.9f, t.position.z); t.localScale = new Vector3(0.93f, 0.42f, 0.93f); EditorUtility.SetDirty(t);
                log += "tiang palu dipotong " + t.position.ToString("F0") + "\n";
            }

            FilmPembuka f = cam.GetComponent<FilmPembuka>(); if (f == null) f = cam.gameObject.AddComponent<FilmPembuka>();
            f.enabled = true; f.jalur = Jalur; f.lihat = Lihat; f.roarKarakter2 = rh; f.roarKarakter7 = rv; f.roarKarakter6 = rt; EditorUtility.SetDirty(f);
            // jarak aman jalur drone
            Physics.SyncTransforms();
            for (int i = 0; i <= 200; i++)
            {
                Vector3 p, l; f.Jalur(i / 200f, out p, out l);
                for (int j = 0; j < kotak.Count; j++) { float jr = Mathf.Sqrt(kotak[j].SqrDistance(p)); if (jr < 5f) log += "DEKAT drone " + i + " " + p.ToString("F0") + " kepala " + Daftar[j].nama + " " + jr.ToString("F1") + "\n"; }
                if (Physics.CheckSphere(p, 2.5f)) log += "KENA drone " + i + " " + p.ToString("F0") + " " + Physics.OverlapSphere(p, 2.5f)[0].name + "\n";
            }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Rekaman/Tes/film.txt", log + "SELESAI " + no);
            Debug.Log("[Stunt Main] Film, roar, dan " + no + " kepala raksasa terpasang.");
        }

        static string Impor(string n)
        {
            string p = K + "Kepala_" + n + ".fbx", kurang = "";
            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(p);
            mi.globalScale = 1f; mi.useFileScale = true; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = mi.importLights = false; mi.isReadable = false;
            foreach (string mat in AssetDatabase.LoadAllAssetsAtPath(p).OfType<Material>().Select(x => x.name).Concat(((GameObject)AssetDatabase.LoadAssetAtPath<GameObject>(p)).GetComponentsInChildren<Renderer>().SelectMany(r => r.sharedMaterials).Where(x => x != null).Select(x => x.name)).Distinct())
            {
                string[] cari = AssetDatabase.FindAssets(mat + " t:Material", new[] { "Assets/StuntCharacters" }).Select(AssetDatabase.GUIDToAssetPath).Where(x => Path.GetFileNameWithoutExtension(x) == mat).ToArray();
                if (cari.Length == 0) { kurang += " " + mat; continue; }
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), mat), AssetDatabase.LoadAssetAtPath<Material>(cari[0]));
            }
            mi.SaveAndReimport();
            return kurang.Length > 0 ? n + " material kurang:" + kurang + "\n" : "";
        }

        static AudioClip Klip(string n) { AudioClip k = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/StuntMain/Audio/" + n + ".wav"); if (k == null) Debug.LogError("klip hilang " + n); return k; }
    }
}
