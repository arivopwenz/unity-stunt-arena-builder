using System.Collections.Generic;
using System.Linq;
using StuntCharacters;
using StuntSuara;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StuntMain.EditorTools
{
    public static class PasangMain
    {
        // urutan tombol 1..9, 0. Ubah di Inspector Main Camera > Ganti Karakter kalau mau.
        static readonly string[] Urutan = { "Karakter1", "Karakter2", "Karakter3", "Karakter4", "Karakter5", "Karakter6", "Karakter7", "Karakter8", "Karakter9", "Karakter10" };

        [MenuItem("Stunt Main/1. Pasang Kamera, Ganti Karakter, dan 60 FPS", false, 1)]
        public static void Pasang()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SuperheroStunt_4K.unity", OpenSceneMode.Single);
            List<Transform> semua = new List<Transform>();
            foreach (GameObject g in scene.GetRootGameObjects()) semua.AddRange(g.GetComponentsInChildren<Transform>(true));
            Camera cam = semua.Select(t => t.GetComponent<Camera>()).First(c => c != null && c.CompareTag("MainCamera"));

            List<BikeRider> r = semua.Select(t => t.GetComponent<BikeRider>()).Where(x => x != null).ToList();
            BikeRider[] urut = r.OrderBy(x => { int i = System.Array.IndexOf(Urutan, x.name); return i < 0 ? 99 : i; }).ToArray();
            Vector3 start = new Vector3(0f, 150.1f, -17f);
            for (int i = 0; i < urut.Length; i++)
            {
                BikeRider b = urut[i];
                b.playerControlled = true; b.autoDemo = false;
                CharacterMotion cm = b.GetComponent<CharacterMotion>();
                cm.autoCycle = false; cm.moveForward = false;
                SuaraMotor s = b.bike.GetComponent<SuaraMotor>();
                if (s != null) { s.pemain = true; EditorUtility.SetDirty(s); }
                Ambil<PoseLompat>(b.gameObject);
                b.bike.gameObject.SetActive(i == 0);
                b.gameObject.SetActive(i == 0);
                EditorUtility.SetDirty(b); EditorUtility.SetDirty(cm);
            }
            urut[0].bike.transform.SetPositionAndRotation(start, Quaternion.identity);
            urut[0].transform.SetPositionAndRotation(start + new Vector3(-1.6f, -0.1f, 0f), Quaternion.identity);

            foreach (MonoBehaviour m in cam.GetComponents<MonoBehaviour>()) if (m != null && (m.GetType().Name == "StuntCamera" || m.GetType().Name == "CinematicCamera")) m.enabled = false;
            KameraStunt k = Ambil<KameraStunt>(cam.gameObject);
            k.target = urut[0];
            GantiKarakter gk = Ambil<GantiKarakter>(cam.gameObject);
            gk.karakter = urut; gk.aktif = 0; gk.start = start;
            SuaraLatar l = cam.GetComponent<SuaraLatar>();
            if (l != null) { l.pemain = urut[0]; EditorUtility.SetDirty(l); }

            NyawaPemain ny = Ambil<NyawaPemain>(cam.gameObject);
            ny.teriakTinggi = Klip("StuntMain/Audio/Teriak_Tinggi"); ny.teriakSedang = Klip("StuntMain/Audio/Teriak_Sedang"); ny.teriakBerat = Klip("StuntMain/Audio/Teriak_Berat");
            ny.cebur = Klip("StuntSuara/Audio/Cebur_Air"); ny.mendarat = Klip("StuntSuara/Audio/Mendarat");
            Ambil<LayarMati>(cam.gameObject).enabled = false;

            Penjaga60 p = Ambil<Penjaga60>(cam.gameObject);
            p.matikanDiRingan = semua.Where(t => t.name == "Debu Cahaya").Select(t => t.gameObject).ToArray();
            int kecil = 0, sedang = 0;
            foreach (Transform t in semua)
            {
                if (t.name == "Mobil" || t.name.StartsWith("Cone") || t.name.StartsWith("Decal_") || t.name.StartsWith("SoccerBall")) kecil += Lapis(t, p.lapisanKecil);
                else if (t.name.StartsWith("Palm") || t.name.StartsWith("Buoy") || t.name.StartsWith("TyreStack") || t.name.StartsWith("Container") || t.name.StartsWith("Barrier") || t.name.StartsWith("LightPole") || t.name.StartsWith("GlassCube")) sedang += Lapis(t, p.lapisanSedang);
            }
            cam.farClipPlane = 6500f;

            // motion blur dimatikan total: penyebab utama pusing saat FPS rendah
            VolumeProfile vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/StuntGrafik/Generated/GrafikUltra.asset");
            MotionBlur mb;
            if (vp != null && vp.TryGet(out mb)) { mb.active = false; EditorUtility.SetDirty(mb); EditorUtility.SetDirty(vp); }

            UniversalRenderPipelineAsset u = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/StuntGrafik/Generated/Ringan_RPAsset.asset");
            if (u != null)
            {
                SerializedObject so = new SerializedObject(u);
                Set(so, "m_RenderScale", 0.7f); Set(so, "m_ShadowDistance", 55f); Set(so, "m_ShadowCascadeCount", 1);
                Set(so, "m_MainLightShadowmapResolution", 2048); Set(so, "m_SoftShadowsSupported", 1); Set(so, "m_SoftShadowQuality", 1);
                Set(so, "m_UpscalingFilter", 3); Set(so, "m_FsrOverrideSharpness", 1); Set(so, "m_FsrSharpness", 0.9f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(u);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stunt Main] Selesai: " + string.Join(", ", urut.Select((x, i) => (i + 1) % 10 + "=" + x.name).ToArray()) + " | benda kecil " + kecil + ", sedang " + sedang);
        }

        static AudioClip Klip(string n)
        {
            AudioClip k = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/" + n + ".wav");
            if (k == null) Debug.LogError("[Stunt Main] klip hilang: " + n);
            return k;
        }

        static void Set(SerializedObject so, string n, float v)
        {
            SerializedProperty p = so.FindProperty(n);
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
            else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0.5f;
            else p.intValue = Mathf.RoundToInt(v);
        }

        static int Lapis(Transform t, int lapisan)
        {
            int n = 0;
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true)) { c.gameObject.layer = lapisan; n++; }
            return n;
        }

        static T Ambil<T>(GameObject g) where T : Component { T c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }
    }
}
