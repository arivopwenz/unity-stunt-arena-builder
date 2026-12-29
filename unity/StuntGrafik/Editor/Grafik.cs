using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StuntGrafik.EditorTools
{
    public static class Grafik
    {
        const string Root = "Assets/StuntGrafik/", Gen = "Assets/StuntGrafik/Generated/";
        const string Asal = "Assets/Scenes/SuperheroStunt.unity", Hasil = "Assets/Scenes/SuperheroStunt_4K.unity";
        const string KunciLama = "StuntGrafik.PipelineLama";
        static readonly List<string> catatan = new List<string>();

        [MenuItem("Stunt Grafik/1. Terapkan Grafik Ultra 4K", false, 1)]
        public static void Terapkan()
        {
            catatan.Clear();
            UniversalRenderPipelineAsset asal = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (asal == null) { EditorUtility.DisplayDialog("Stunt Grafik", "Project ini tidak memakai URP.", "OK"); return; }
            if (!File.Exists(Asal)) { EditorUtility.DisplayDialog("Stunt Grafik", "Scene " + Asal + " tidak ditemukan.", "OK"); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Folder("Generated");
                Bar("Mengatur tekstur...", 0.05f); Langkah("Tekstur", Tekstur);
                Bar("Mengatur URP...", 0.2f); Langkah("URP", () => Pipeline(asal));
                Bar("Membuka scene...", 0.35f);
                EditorSceneManager.OpenScene(Asal, OpenSceneMode.Single);
                Langkah("Langit dan cahaya", Cahaya);
                Bar("Color grading...", 0.5f); Langkah("Color grading", PascaProses);
                Bar("Material...", 0.6f); Langkah("Normal map", NormalMikro);
                Langkah("Subsurface", Subsurface);
                Bar("Pantulan planar...", 0.75f); Langkah("Pantulan planar", Pantulan);
                Bar("Partikel...", 0.85f); Langkah("Partikel", Partikel);
                Langkah("Kamera", Kamera);
                EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), Hasil);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Hasil, true) };
                AssetDatabase.SaveAssets();
                Debug.Log("[Stunt Grafik] Selesai. Scene: " + Hasil + "\n" + string.Join("\n", catatan.ToArray()));
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Stunt Grafik/2. Mode Ringan (untuk mengedit)", false, 20)]
        public static void Ringan()
        {
            string dari = EditorPrefs.GetString(KunciLama + Application.dataPath, "Assets/Settings/PC_RPAsset.asset"), pr = Gen + "Ringan_RPAsset.asset", rr = Gen + "Ringan_Renderer.asset";
            if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(dari) == null) dari = "Assets/Settings/PC_RPAsset.asset";
            if (AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pr) == null)
            {
                SerializedObject sa = new SerializedObject(AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(dari));
                UnityEngine.Object renderer = sa.FindProperty("m_RendererDataList").GetArrayElementAtIndex(sa.FindProperty("m_DefaultRendererIndex").intValue).objectReferenceValue;
                AssetDatabase.CopyAsset(dari, pr); AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(renderer), rr);
            }
            RenderPipelineAsset p = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(pr);
            ScriptableRendererData d = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(rr);
            foreach (ScriptableRendererFeature f in d.rendererFeatures) if (f != null) { f.SetActive(false); EditorUtility.SetDirty(f); }
            SerializedObject so = new SerializedObject(p);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = d;
            Set(so, "m_DefaultRendererIndex", 0); Set(so, "m_RequireDepthTexture", 0); Set(so, "m_RequireOpaqueTexture", 0);
            Set(so, "m_MSAA", 1); Set(so, "m_RenderScale", 0.6f); Set(so, "m_HDRColorBufferPrecision", 0);
            Set(so, "m_MainLightShadowmapResolution", 1024); Set(so, "m_ShadowDistance", 70f); Set(so, "m_ShadowCascadeCount", 2);
            Set(so, "m_SoftShadowsSupported", 0); Set(so, "m_AdditionalLightsRenderingMode", 0); Set(so, "m_ColorGradingMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            Pakai(p);
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            QualitySettings.lodBias = 1f;
            Debug.Log("[Stunt Grafik] Mode ringan aktif.");
        }

        [MenuItem("Stunt Grafik/3. Mode Ultra (untuk merekam)", false, 21)]
        public static void Ultra()
        {
            RenderPipelineAsset p = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(Gen + "Ultra_RPAsset.asset");
            if (p != null) { Pakai(p); Debug.Log("[Stunt Grafik] Mode ultra aktif."); }
            else EditorUtility.DisplayDialog("Stunt Grafik", "Jalankan dulu menu nomor 1.", "OK");
        }

        [MenuItem("Stunt Grafik/4. Subsurface ke Objek Terpilih", false, 40)]
        public static void SubsurfaceTerpilih()
        {
            Shader s = Cari("StuntGrafik/Subsurface");
            if (s == null) return;
            foreach (GameObject g in Selection.gameObjects)
                foreach (Renderer r in g.GetComponentsInChildren<Renderer>()) Ganti(r, s, new Color(1f, 0.35f, 0.22f), 0.5f);
            EditorSceneManager.MarkAllScenesDirty();
        }

        static void Langkah(string nama, Action a)
        {
            try { a(); catatan.Add("OK     " + nama); }
            catch (Exception e) { catatan.Add("GAGAL  " + nama + ": " + e.Message); Debug.LogException(e); }
        }

        static void Bar(string s, float t) { EditorUtility.DisplayProgressBar("Stunt Grafik", s, t); }
        static void Folder(string n) { if (!AssetDatabase.IsValidFolder(Root + n)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), n); }

        /// Shader yang gagal di-compile tidak dipakai, supaya tidak ada objek berwarna pink.
        static Shader Cari(string nama)
        {
            Shader s = Shader.Find(nama);
            if (s == null || ShaderUtil.ShaderHasError(s)) { catatan.Add("LEWAT  shader " + nama + " gagal di-compile, efeknya dimatikan"); return null; }
            return s;
        }

        static Material Mat(string nama, Shader s)
        {
            string p = Gen + nama + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(p);
            if (m == null) { m = new Material(s) { name = nama }; AssetDatabase.CreateAsset(m, p); }
            else m.shader = s;
            return m;
        }

        // ------------------------------------------------------------ tekstur
        static void Tekstur()
        {
            Atur("Sky_HDR.hdr", TextureImporterType.Default, 4096, t => { t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = TextureWrapMode.Clamp; t.mipmapEnabled = true; });
            Atur("T_Micro_N.png", TextureImporterType.NormalMap, 1024, t => { t.wrapMode = TextureWrapMode.Repeat; t.anisoLevel = 8; });
            Atur("T_Soft.png", TextureImporterType.Default, 128, t => { t.wrapMode = TextureWrapMode.Clamp; t.alphaIsTransparency = true; });
        }

        static void Atur(string file, TextureImporterType tipe, int max, Action<TextureImporter> lain)
        {
            TextureImporter t = AssetImporter.GetAtPath(Root + "Textures/" + file) as TextureImporter;
            if (t == null) throw new FileNotFoundException(file);
            t.textureType = tipe; t.textureShape = TextureImporterShape.Texture2D; t.maxTextureSize = max; t.npotScale = TextureImporterNPOTScale.None;
            lain(t);
            t.SaveAndReimport();
        }

        static Texture2D Tex(string f) { return AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + f); }

        // ------------------------------------------------------------ URP asset + renderer
        static void Pipeline(UniversalRenderPipelineAsset asal)
        {
            string pa = AssetDatabase.GetAssetPath(asal), ua = Gen + "Ultra_RPAsset.asset", ur = Gen + "Ultra_Renderer.asset";
            if (pa != ua)
            {
                EditorPrefs.SetString(KunciLama + Application.dataPath, pa);
                SerializedObject sa = new SerializedObject(asal);
                UnityEngine.Object renderer = sa.FindProperty("m_RendererDataList").GetArrayElementAtIndex(sa.FindProperty("m_DefaultRendererIndex").intValue).objectReferenceValue;
                AssetDatabase.DeleteAsset(ua); AssetDatabase.DeleteAsset(ur);
                if (!AssetDatabase.CopyAsset(pa, ua) || !AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(renderer), ur)) throw new Exception("tidak bisa menyalin URP asset");
            }
            RenderPipelineAsset ultra = AssetDatabase.LoadAssetAtPath<RenderPipelineAsset>(ua);
            ScriptableRendererData data = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(ur);
            SerializedObject so = new SerializedObject(ultra);
            SerializedProperty list = so.FindProperty("m_RendererDataList");
            list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = data;
            Set(so, "m_DefaultRendererIndex", 0);
            Set(so, "m_RequireDepthTexture", 1);
            Set(so, "m_SupportsHDR", 1);
            Set(so, "m_HDRColorBufferPrecision", 1);
            Set(so, "m_MSAA", 1);
            Set(so, "m_RenderScale", 1f);
            Set(so, "m_MainLightRenderingMode", 1);
            Set(so, "m_MainLightShadowsSupported", 1);
            Set(so, "m_MainLightShadowmapResolution", 4096);
            Set(so, "m_ShadowDistance", 260f);
            Set(so, "m_ShadowCascadeCount", 4);
            Set(so, "m_SoftShadowsSupported", 1);
            Set(so, "m_SoftShadowQuality", 3);
            Set(so, "m_ShadowDepthBias", 0.6f);
            Set(so, "m_ShadowNormalBias", 0.5f);
            Set(so, "m_ColorGradingMode", 1);
            Set(so, "m_ColorGradingLutSize", 32);
            SerializedProperty split = so.FindProperty("m_Cascade4Split");
            if (split != null) split.vector3Value = new Vector3(0.045f, 0.14f, 0.40f);
            so.ApplyModifiedPropertiesWithoutUndo();

            AO(data);
            Volumetrik(data);
            EditorUtility.SetDirty(data); EditorUtility.SetDirty(ultra);
            AssetDatabase.SaveAssets();
            Pakai(ultra);
        }

        static void Pakai(RenderPipelineAsset p)
        {
            GraphicsSettings.defaultRenderPipeline = p;
            QualitySettings.renderPipeline = p;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.ForceEnable;
            QualitySettings.lodBias = 2f;
            AssetDatabase.SaveAssets();
        }

        static void AO(ScriptableRendererData data)
        {
            Type t = TypeCache.GetTypesDerivedFrom<ScriptableRendererFeature>().FirstOrDefault(k => k.Name == "ScreenSpaceAmbientOcclusion");
            ScriptableRendererFeature f = data.rendererFeatures.FirstOrDefault(k => k != null && k.GetType().Name == "ScreenSpaceAmbientOcclusion");
            if (f == null)
            {
                if (t == null) { catatan.Add("LEWAT  ambient occlusion tidak ada di versi URP ini"); return; }
                f = Tambah(data, (ScriptableRendererFeature)ScriptableObject.CreateInstance(t), "ScreenSpaceAmbientOcclusion");
            }
            f.SetActive(true);
            SerializedObject so = new SerializedObject(f);
            Set(so, "m_Settings.Downsample", 0); Set(so, "m_Settings.AfterOpaque", 0); Set(so, "m_Settings.Source", 1);
            Set(so, "m_Settings.Intensity", 0.9f); Set(so, "m_Settings.DirectLightingStrength", 0.3f);
            Set(so, "m_Settings.Radius", 0.35f); Set(so, "m_Settings.Falloff", 120f);
            Set(so, "m_Settings.Samples", 0); Set(so, "m_Settings.BlurQuality", 0);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(f);
        }

        static void Volumetrik(ScriptableRendererData data)
        {
            FullScreenPassRendererFeature f = data.rendererFeatures.OfType<FullScreenPassRendererFeature>().FirstOrDefault(k => k.name == "Cahaya Volumetrik");
            Shader s = Cari("StuntGrafik/Cahaya Volumetrik");
            if (s == null) { if (f != null) f.SetActive(false); return; }
            if (f == null) f = (FullScreenPassRendererFeature)Tambah(data, ScriptableObject.CreateInstance<FullScreenPassRendererFeature>(), "Cahaya Volumetrik");
            f.passMaterial = Mat("CahayaVolumetrik", s);
            f.passIndex = 0;
            f.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;
            f.fetchColorBuffer = false;
            f.requirements = ScriptableRenderPassInput.Depth;
            f.SetActive(true);
            EditorUtility.SetDirty(f);
        }

        static ScriptableRendererFeature Tambah(ScriptableRendererData data, ScriptableRendererFeature f, string nama)
        {
            f.name = nama;
            AssetDatabase.AddObjectToAsset(f, data);
            string guid; long id;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out guid, out id);
            SerializedObject so = new SerializedObject(data);
            SerializedProperty a = so.FindProperty("m_RendererFeatures"), b = so.FindProperty("m_RendererFeatureMap");
            a.arraySize++; a.GetArrayElementAtIndex(a.arraySize - 1).objectReferenceValue = f;
            if (b != null) { b.arraySize++; b.GetArrayElementAtIndex(b.arraySize - 1).longValue = id; }
            so.ApplyModifiedPropertiesWithoutUndo();
            return f;
        }

        static void Set(SerializedObject so, string n, float v)
        {
            SerializedProperty p = so.FindProperty(n);
            if (p == null) return;
            if (p.propertyType == SerializedPropertyType.Float) p.floatValue = v;
            else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v > 0.5f;
            else p.intValue = Mathf.RoundToInt(v);
        }

        // ------------------------------------------------------------ cahaya
        static void Cahaya()
        {
            Material sky = Mat("Langit_HDR", Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", Tex("Sky_HDR.hdr"));
            sky.SetFloat("_Exposure", 1.15f);
            sky.SetFloat("_Mapping", 1f);
            sky.EnableKeyword("_MAPPING_LATITUDE_LONGITUDE_LAYOUT");
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;      // warnanya dihitung dari langit HDR di atas
            RenderSettings.ambientSkyColor = new Color(0.86f, 0.96f, 1.12f);
            RenderSettings.ambientEquatorColor = new Color(0.76f, 0.82f, 0.90f);
            RenderSettings.ambientGroundColor = new Color(0.52f, 0.50f, 0.47f);
            RenderSettings.reflectionIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00016f;
            RenderSettings.fogColor = new Color(0.66f, 0.79f, 0.92f);
            Light sun = RenderSettings.sun != null ? RenderSettings.sun : Semua<Light>().FirstOrDefault(l => l.type == LightType.Directional);
            if (sun != null)
            {
                RenderSettings.sun = sun;
                sun.color = new Color(1f, 0.93f, 0.80f);
                sun.intensity = 2.1f;
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.86f;
            }
            foreach (ReflectionProbe p in Semua<ReflectionProbe>()) { p.hdr = true; p.resolution = 512; p.intensity = 1f; }
        }

        static void PascaProses()
        {
            foreach (Volume v in Semua<Volume>()) if (v.isGlobal && v.name != "Grafik Ultra") v.gameObject.SetActive(false);
            string path = Gen + "GrafikUltra.asset";
            AssetDatabase.DeleteAsset(path);
            VolumeProfile pr = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(pr, path);

            pr.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            Bloom b = pr.Add<Bloom>();
            b.threshold.Override(1.15f); b.intensity.Override(0.45f); b.scatter.Override(0.68f); b.highQualityFiltering.Override(true);
            ColorAdjustments c = pr.Add<ColorAdjustments>();
            c.postExposure.Override(0.25f); c.contrast.Override(8f); c.saturation.Override(14f);
            WhiteBalance w = pr.Add<WhiteBalance>();
            w.temperature.Override(6f); w.tint.Override(-2f);
            ShadowsMidtonesHighlights s = pr.Add<ShadowsMidtonesHighlights>();
            s.shadows.Override(new Vector4(0.94f, 0.98f, 1.08f, 0f)); s.highlights.Override(new Vector4(1.05f, 1.01f, 0.94f, 0f));
            MotionBlur m = pr.Add<MotionBlur>();
            m.mode.Override(MotionBlurMode.CameraAndObjects); m.quality.Override(MotionBlurQuality.High); m.intensity.Override(0.12f); m.clamp.Override(0.02f);
            Vignette vg = pr.Add<Vignette>();
            vg.intensity.Override(0.18f); vg.smoothness.Override(0.45f);
            foreach (VolumeComponent k in pr.components) { k.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy; AssetDatabase.AddObjectToAsset(k, pr); }
            EditorUtility.SetDirty(pr);

            Volume vol = new GameObject("Grafik Ultra").AddComponent<Volume>();
            vol.isGlobal = true; vol.priority = 10f; vol.sharedProfile = pr;
        }

        // ------------------------------------------------------------ material
        static void NormalMikro()
        {
            Texture2D mikro = Tex("T_Micro_N.png");
            int n = 0;
            foreach (string g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/StuntArena/Materials" }))
            {
                Material m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(g));
                if (m == null || m.shader.name != "Universal Render Pipeline/Lit" || m.name.StartsWith("Glow") || m.name.StartsWith("Decal") || m.name.StartsWith("Glass") || m.name.StartsWith("Banner")) continue;
                if (m.GetTexture("_BumpMap") == null)
                {
                    m.SetTexture("_BumpMap", mikro); m.EnableKeyword("_NORMALMAP"); m.SetFloat("_BumpScale", 0.8f); n++;
                }
                else if (m.GetTexture("_BumpMap") != mikro) m.SetFloat("_BumpScale", 1.25f);
                if (m.name.StartsWith("Plastic")) m.SetFloat("_Smoothness", 0.80f);
                if (m.name.StartsWith("Deck")) m.SetFloat("_Smoothness", 0.60f);
                EditorUtility.SetDirty(m);
            }
            catatan.Add("       normal mikro ditambahkan ke " + n + " material arena");
        }

        static void Subsurface()
        {
            Shader s = Cari("StuntGrafik/Subsurface");
            if (s == null) return;
            int n = 0;
            foreach (MeshRenderer r in Semua<MeshRenderer>())
            {
                string nama = r.transform.name + " " + (r.transform.parent != null ? r.transform.parent.name : "");
                if (nama.Contains("Balloon") || nama.Contains("GiantDuck")) { Ganti(r, s, Color.clear, 0.9f); n++; }
                else if (r.sharedMaterials.Any(m => m != null && (m.name == "Leaf" || m.name == "Tree" || m.name == "Pine"))) { Ganti(r, s, new Color(0.62f, 0.85f, 0.22f), 1.2f, "Leaf", "Tree", "Pine"); n++; }
            }
            catatan.Add("       subsurface dipasang di " + n + " objek (daun, balon, bebek)");
        }

        static void Ganti(Renderer r, Shader s, Color sss, float kuat, params string[] hanya)
        {
            Material[] ms = r.sharedMaterials;
            for (int i = 0; i < ms.Length; i++)
            {
                Material a = ms[i];
                if (a == null || a.shader.name != "Universal Render Pipeline/Lit" || a.IsKeywordEnabled("_EMISSION") || a.renderQueue >= 2450) continue;
                if (hanya.Length > 0 && !hanya.Contains(a.name)) continue;
                string id; long lid;
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(a, out id, out lid);
                Material b = Mat("SSS_" + a.name + "_" + id.Substring(0, 6), s);
                b.SetTexture("_BaseMap", a.GetTexture("_BaseMap")); b.SetTextureScale("_BaseMap", a.GetTextureScale("_BaseMap")); b.SetTextureOffset("_BaseMap", a.GetTextureOffset("_BaseMap"));
                b.SetTexture("_BumpMap", a.GetTexture("_BumpMap"));
                b.SetFloat("_BumpScale", a.GetFloat("_BumpScale"));
                Color c = a.GetColor("_BaseColor");
                b.SetColor("_BaseColor", c);
                b.SetFloat("_Smoothness", a.GetFloat("_Smoothness") * 0.8f);
                b.SetFloat("_Metallic", a.GetFloat("_Metallic"));
                b.SetFloat("_Cull", a.GetFloat("_Cull"));
                b.SetColor("_SSSColor", sss.a > 0f ? sss : Color.Lerp(c, Color.white, 0.35f));
                b.SetFloat("_SSS", kuat);
                EditorUtility.SetDirty(b);
                ms[i] = b;
            }
            r.sharedMaterials = ms;
        }

        // ------------------------------------------------------------ pantulan planar
        static void Pantulan()
        {
            Transform induk = new GameObject("Pantulan Planar").transform;
            GameObject air = GameObject.Find("Water");
            Shader sa = Cari("StuntGrafik/Air Planar");
            if (air != null && sa != null)
            {
                MeshRenderer mr = air.GetComponent<MeshRenderer>();
                Material lama = mr.sharedMaterial, baru = Mat("Air_Planar", sa);
                baru.CopyPropertiesFromMaterial(lama);
                baru.SetTexture("_Sky", Tex("Sky_HDR.hdr"));
                baru.SetFloat("_Planar", 1f);
                EditorUtility.SetDirty(baru);
                mr.sharedMaterial = baru;
                GameObject g = new GameObject("Cermin Air");
                g.transform.SetParent(induk, false);
                g.transform.position = new Vector3(0, air.transform.position.y, 0);
                PantulanPlanar p = g.AddComponent<PantulanPlanar>();
                p.namaTekstur = "_PantulAir"; p.permukaan = new[] { g.transform }; p.ukuran = new Vector2[0]; p.resolusi = 0.4f;
            }

            Shader sl = Cari("StuntGrafik/Lantai Pantul");
            if (sl == null) return;
            Material ml = Mat("Lantai_Pantul", sl);
            ml.SetTexture("_Mikro", Tex("T_Micro_N.png"));
            Mesh datar = new Mesh { name = "Datar" };
            datar.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(-0.5f, 0, 0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(0.5f, 0, -0.5f) };
            datar.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            datar.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            datar.RecalculateBounds();
            AssetDatabase.DeleteAsset(Gen + "Datar.asset");
            AssetDatabase.CreateAsset(datar, Gen + "Datar.asset");
            List<Transform> daftar = new List<Transform>();
            List<Vector2> ukuran = new List<Vector2>();
            GameObject arena = GameObject.Find("StuntArena");
            foreach (Transform t in arena != null ? arena.GetComponentsInChildren<Transform>() : new Transform[0])
            {
                if (!t.name.StartsWith("Platform_") || (t.parent != null && t.parent.name.StartsWith("Platform_"))) continue;
                string[] u = t.name.Substring(9).Split(' ', '(')[0].Split('x');
                float w, d;
                if (u.Length != 2 || !float.TryParse(u[0], out w) || !float.TryParse(u[1], out d)) continue;
                GameObject g = new GameObject("Kilap " + t.name);
                g.transform.SetParent(induk, false);
                g.transform.position = t.position + Vector3.up * 0.025f;
                g.transform.localScale = new Vector3(w - 1.2f, 1f, d - 1.2f);
                g.AddComponent<MeshFilter>().sharedMesh = datar;
                MeshRenderer mr = g.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ml; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                daftar.Add(g.transform); ukuran.Add(new Vector2(w, d));
            }
            PantulanPlanar pl = new GameObject("Cermin Lantai").AddComponent<PantulanPlanar>();
            pl.transform.SetParent(induk, false);
            pl.namaTekstur = "_PantulLantai"; pl.permukaan = daftar.ToArray(); pl.ukuran = ukuran.ToArray(); pl.resolusi = 0.5f; pl.jarakAktif = 90f;
            catatan.Add("       lantai memantul: " + daftar.Count + " panggung");
        }

        // ------------------------------------------------------------ partikel
        static void Partikel()
        {
            Shader s = Cari("StuntGrafik/Partikel");
            if (s == null) return;
            Material lembut = Mat("Partikel_Lembut", s), kotak = Mat("Partikel_Konfeti", s);
            lembut.SetTexture("_MainTex", Tex("T_Soft.png")); lembut.SetFloat("_Terang", 1.4f);
            kotak.SetFloat("_Terang", 1.1f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                ParticleSystem d = Sistem("Debu Cahaya", cam.transform, new Vector3(0, 1f, 14f), lembut, 500, 45f, 10f, 0f, 0.02f, 0.06f);
                ParticleSystem.ShapeModule sh = d.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(36, 14, 30);
                ParticleSystem.MainModule m = d.main; m.startColor = new Color(1f, 0.93f, 0.72f, 0.55f); m.prewarm = true;
                Melayang(d, 0.35f); Pudar(d);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                ParticleSystem k = Sistem("Konfeti Start", null, new Vector3(i * 14f, 160f, -5f), kotak, 400, 26f, 9f, 2.2f, 0.10f, 0.22f);
                ParticleSystem.ShapeModule sh = k.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(20, 1, 6);
                ParticleSystem.MainModule m = k.main; m.gravityModifier = 0.04f; m.prewarm = true;
                Gradient g = new Gradient { mode = GradientMode.Fixed };
                g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.2f, 0.25f), 0.17f), new GradientColorKey(new Color(1f, 0.75f, 0.1f), 0.34f), new GradientColorKey(new Color(0.2f, 0.85f, 0.35f), 0.5f), new GradientColorKey(new Color(0.15f, 0.6f, 1f), 0.67f), new GradientColorKey(new Color(0.7f, 0.3f, 1f), 0.84f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
                m.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
                m.startRotation3D = true;
                m.startRotationX = Acak(-3f, 3f); m.startRotationY = Acak(-3f, 3f); m.startRotationZ = Acak(-3f, 3f);
                ParticleSystem.RotationOverLifetimeModule r = k.rotationOverLifetime; r.enabled = true; r.separateAxes = true;
                r.x = Acak(-4f, 4f); r.y = Acak(-4f, 4f); r.z = Acak(-2f, 2f);
                k.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
                Melayang(k, 0.8f);
            }
            int motor = 0;
            foreach (MonoBehaviour b in Semua<MonoBehaviour>())
            {
                if (b == null || b.GetType().Name != "StuntBike") continue;
                SerializedProperty roda = new SerializedObject(b).FindProperty("rearWheel");
                Transform t = roda != null ? roda.objectReferenceValue as Transform : null;
                Vector3 titik = t != null ? b.transform.InverseTransformPoint(t.position) : new Vector3(0, 0, -0.7f);
                titik.y = 0.06f;
                ParticleSystem a = Sistem("Asap Ban", b.transform, titik, lembut, 160, 0f, 0.9f, 0.6f, 0.25f, 0.5f);
                ParticleSystem.EmissionModule em = a.emission; em.rateOverDistance = 1.1f;
                ParticleSystem.ShapeModule sh = a.shape; sh.shapeType = ParticleSystemShapeType.Sphere; sh.radius = 0.08f;
                ParticleSystem.MainModule m = a.main; m.startColor = new Color(0.92f, 0.94f, 1f, 0.16f);
                ParticleSystem.SizeOverLifetimeModule so = a.sizeOverLifetime; so.enabled = true; so.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 0.4f, 1, 2.6f));
                Pudar(a);
                motor++;
            }
            catatan.Add("       partikel: debu cahaya, konfeti start, asap ban di " + motor + " motor");
        }

        static ParticleSystem.MinMaxCurve Acak(float a, float b) { return new ParticleSystem.MinMaxCurve(a, b); }

        static ParticleSystem Sistem(string nama, Transform induk, Vector3 pos, Material mat, int max, float laju, float umur, float cepat, float kecil, float besar)
        {
            GameObject g = new GameObject(nama);
            if (induk != null) g.transform.SetParent(induk, false);
            g.transform.localPosition = pos;
            ParticleSystem p = g.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule m = p.main;
            m.simulationSpace = ParticleSystemSimulationSpace.World;
            m.maxParticles = max; m.startLifetime = Acak(umur * 0.7f, umur); m.startSpeed = Acak(0f, cepat); m.startSize = Acak(kecil, besar);
            m.duration = 10f;
            ParticleSystem.EmissionModule e = p.emission; e.rateOverTime = laju;
            ParticleSystemRenderer r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
            return p;
        }

        static void Melayang(ParticleSystem p, float kuat)
        {
            ParticleSystem.NoiseModule n = p.noise;   // noise prosedural untuk gerak angin
            n.enabled = true; n.strength = kuat; n.frequency = 0.18f; n.scrollSpeed = 0.15f; n.octaveCount = 2;
        }

        static void Pudar(ParticleSystem p)
        {
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule c = p.colorOverLifetime;
            c.enabled = true; c.color = new ParticleSystem.MinMaxGradient(g);
        }

        // ------------------------------------------------------------ kamera
        static void Kamera()
        {
            Camera cam = Camera.main;
            if (cam == null) throw new Exception("Main Camera tidak ada");
            cam.allowHDR = true;
            UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true;
            d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.antialiasingQuality = AntialiasingQuality.High;
            d.dithering = true;
            if (cam.GetComponent<Perekam4K>() == null) cam.gameObject.AddComponent<Perekam4K>();
        }

        static IEnumerable<T> Semua<T>() where T : Component
        {
            foreach (GameObject g in EditorSceneManager.GetActiveScene().GetRootGameObjects())
                foreach (T c in g.GetComponentsInChildren<T>(true)) yield return c;
        }
    }
}
