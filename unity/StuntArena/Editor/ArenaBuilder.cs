#pragma warning disable 0649
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
#if ARENA_URP
using UnityEngine.Rendering.Universal;
#endif

namespace StuntArena.EditorTools
{
    public static class ArenaBuilder
    {
        [Serializable] class Mat { public string name, tex, nrm, mode; public float[] color; public float metallic, smoothness, emission; public bool doubleSided; }
        [Serializable] class Module { public string name; public float[] center, size; public string[] slots, defaults; }
        [Serializable] class Inst { public string mod, group, anim; public float[] pos, rot, axis; public float scale, speed, angle, period, phase; public string[] mats; public bool collider; }
        [Serializable] class Marker { public string name; public float[] pos; public float yaw; }
        [Serializable] class CamKey { public float[] pos, look; }
        [Serializable] class Layout { public Mat[] materials; public Module[] modules; public Inst[] instances; public Marker[] markers; public CamKey[] cam; public float[] terrainOrigin; }

        const string Root = "Assets/StuntArena/";
        static readonly Vector3 SunDirection = new Vector3(0.52f, -0.69f, 0.50f);
        static bool urp;
        static Layout data;
        static Dictionary<string, Material> materials;
        static Dictionary<string, Module> modules;
        static Dictionary<string, GameObject> models;

        [MenuItem("Stunt Arena/1. Bangun Scene Arena", false, 1)]
        public static void BuildScene()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            urp = pipeline != null && pipeline.GetType().Name.Contains("Universal");
            if (pipeline != null && !urp)
            {
                EditorUtility.DisplayDialog("Stunt Arena", "Paket ini mendukung URP dan Built-in Render Pipeline. Project ini memakai pipeline lain (HDRP).", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/arena_layout.json");
                if (json == null) throw new FileNotFoundException(Root + "Data/arena_layout.json tidak ditemukan. Jangan pindahkan folder StuntArena.");
                data = JsonUtility.FromJson<Layout>(json.text);
                Progress("Mengatur tekstur dan model...", 0.05f);
                ConfigureImports();
                Progress("Membuat material...", 0.35f);
                CreateMaterials();
                LoadModels();
                Progress("Membuat prefab...", 0.5f);
                CreatePrefabs();
                Progress("Menyusun arena...", 0.65f);
                ComposeScene();
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        [MenuItem("Stunt Arena/2. Set Kualitas Bayangan (500 m)", false, 2)]
        public static void SetShadows()
        {
            QualitySettings.shadowDistance = 500f;
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            if (pipeline != null)
            {
                SerializedObject so = new SerializedObject(pipeline);
                SetFloat(so, "m_ShadowDistance", 500f);
                SetInt(so, "m_ShadowCascadeCount", 4);
                SetInt(so, "m_MainLightShadowmapResolution", 4096);
                SetInt(so, "m_MSAA", 4);
                so.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
            }
            Debug.Log("[Stunt Arena] Jarak bayangan sekarang 500 m.");
        }

        static void SetFloat(SerializedObject so, string n, float v) { SerializedProperty p = so.FindProperty(n); if (p != null) p.floatValue = v; }
        static void SetInt(SerializedObject so, string n, int v) { SerializedProperty p = so.FindProperty(n); if (p != null) p.intValue = v; }
        static void Progress(string text, float t) { EditorUtility.DisplayProgressBar("Stunt Arena", text, t); }
        static Vector3 V(float[] a) { return new Vector3(a[0], a[1], a[2]); }

        static void Folder(string name)
        {
            if (!AssetDatabase.IsValidFolder(Root + name)) AssetDatabase.CreateFolder(Root.TrimEnd('/'), name);
        }

        // ---------------------------------------------------------------- import
        static void ConfigureImports()
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { Root + "Textures" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null || ti.userData == "arena") continue;
                    string n = Path.GetFileNameWithoutExtension(path);
                    bool decal = n.StartsWith("D_"), mask = n == "T_WaterMask", big = n == "T_Terrain" || n == "T_Sky";
                    ti.textureType = n.EndsWith("_N") ? TextureImporterType.NormalMap : TextureImporterType.Default;
                    ti.sRGBTexture = !(mask || n.EndsWith("_N"));
                    ti.alphaIsTransparency = decal || n == "T_Glass_A" || n == "T_Perf_A";
                    ti.wrapMode = decal || mask || n == "T_Terrain" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                    ti.maxTextureSize = big ? 4096 : 2048;
                    ti.textureShape = TextureImporterShape.Texture2D;
                    ti.anisoLevel = 8;
                    ti.mipmapEnabled = true;
                    if (decal || n == "T_Perf_A") { ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.5f; }
                    ti.userData = "arena";
                    ti.SaveAndReimport();
                }
                foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { Root + "Models" }))
                {
                    ModelImporter mi = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as ModelImporter;
                    if (mi == null || mi.userData == "arena") continue;
                    mi.globalScale = 1f;
                    mi.useFileScale = true;
                    mi.importAnimation = false;
                    mi.animationType = ModelImporterAnimationType.None;
                    mi.importCameras = false;
                    mi.importLights = false;
                    mi.importNormals = ModelImporterNormals.Import;
                    mi.isReadable = true;
                    mi.userData = "arena";
                    mi.SaveAndReimport();
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh();
        }

        static Texture2D Tex(string n)
        {
            if (string.IsNullOrEmpty(n)) return null;
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + n + ".png");
            return t != null ? t : AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Textures/" + n + ".jpg");
        }

        // ---------------------------------------------------------------- materials
        static void CreateMaterials()
        {
            Folder("Materials");
            materials = new Dictionary<string, Material>();
            foreach (Mat m in data.materials)
            {
                string path = Root + "Materials/" + m.name + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = MakeMaterial(m); AssetDatabase.CreateAsset(mat, path); } // material yang sudah kamu ubah tidak ditimpa
                materials[m.name] = mat;
            }
        }

        static Material MakeMaterial(Mat m)
        {
            bool cutout = m.mode == "cutout", glass = m.mode == "transparent";
            string shader = urp ? "Universal Render Pipeline/Lit" : (m.doubleSided ? "StuntArena/Cutout Two Sided (Built-in)" : "Standard");
            Material mat = new Material(Shader.Find(shader)) { name = m.name, enableInstancing = true };
            Color c = new Color(m.color[0], m.color[1], m.color[2], 1f);
            Texture2D tex = Tex(m.tex), nrm = Tex(m.nrm);

            mat.SetColor(urp ? "_BaseColor" : "_Color", c);
            if (tex != null) mat.SetTexture(urp ? "_BaseMap" : "_MainTex", tex);
            if (nrm != null) { mat.SetTexture("_BumpMap", nrm); mat.EnableKeyword("_NORMALMAP"); }
            mat.SetFloat("_Metallic", m.metallic);
            mat.SetFloat(urp ? "_Smoothness" : "_Glossiness", m.smoothness);
            if (m.emission > 0f)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                mat.SetColor("_EmissionColor", c.linear * m.emission);
                if (tex != null) mat.SetTexture("_EmissionMap", tex);
            }
            if (cutout)
            {
                mat.SetFloat("_Cutoff", 0.5f);
                mat.EnableKeyword("_ALPHATEST_ON");
                mat.SetOverrideTag("RenderType", "TransparentCutout");
                if (urp) mat.SetFloat("_AlphaClip", 1f);
                else if (!m.doubleSided) mat.SetFloat("_Mode", 1f);
                mat.renderQueue = (int)RenderQueue.AlphaTest;
            }
            if (glass)
            {
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                if (urp)
                {
                    mat.SetFloat("_Surface", 1f);
                    mat.SetFloat("_Blend", 0f);
                    mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                }
                else { mat.SetFloat("_Mode", 2f); mat.EnableKeyword("_ALPHABLEND_ON"); }
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            if (urp && m.doubleSided) { mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; }
            return mat;
        }

        // ---------------------------------------------------------------- models
        static void LoadModels()
        {
            modules = new Dictionary<string, Module>();
            models = new Dictionary<string, GameObject>();
            foreach (Module m in data.modules)
            {
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Models/" + m.name + ".fbx");
                if (go == null) throw new FileNotFoundException("Model hilang: " + m.name + ".fbx");
                modules[m.name] = m;
                models[m.name] = go;
                CheckModel(m, go);
            }
        }

        // Bandingkan ukuran dan posisi hasil impor dengan data aslinya.
        static void CheckModel(Module m, GameObject go)
        {
            MeshFilter mf = go.GetComponentInChildren<MeshFilter>();
            Matrix4x4 toRoot = go.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            Bounds b = mf.sharedMesh.bounds;
            Vector3 center = toRoot.MultiplyPoint3x4(b.center);
            Vector3 size = toRoot.MultiplyVector(b.size);
            size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
            float tolerance = 0.05f + V(m.size).magnitude * 0.01f;
            if ((center - V(m.center)).magnitude > tolerance || (size - V(m.size)).magnitude > tolerance)
                Debug.LogWarning("[Stunt Arena] " + m.name + ": hasil impor berbeda. Dapat " + center + " / " + size + ", seharusnya " + V(m.center) + " / " + V(m.size));
        }

        static GameObject Spawn(string module, string[] mats, bool collider, bool moving, string physics)
        {
            Module m = modules[module];
            GameObject holder = new GameObject(module);
            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(models[module]);
            model.transform.SetParent(holder.transform, false);
            foreach (MeshRenderer r in holder.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] list = r.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                {
                    int slot = list[i] != null ? Array.IndexOf(m.slots, list[i].name) : -1;
                    if (slot < 0) slot = Mathf.Min(i, m.slots.Length - 1);
                    list[i] = materials[mats[slot]];
                }
                r.sharedMaterials = list;
            }
            if (physics == "SoccerBall")
            {
                SphereCollider s = holder.AddComponent<SphereCollider>();
                s.center = new Vector3(0, 3, 0); s.radius = 3f;
                holder.AddComponent<Rigidbody>().mass = 15f;
            }
            else if (physics != null)
            {
                BoxCollider bc = holder.AddComponent<BoxCollider>();
                bc.center = V(m.center); bc.size = V(m.size);
                holder.AddComponent<Rigidbody>().mass = 4f;
            }
            else if (collider)
            {
                foreach (MeshFilter mf in holder.GetComponentsInChildren<MeshFilter>())
                    mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                if (moving)
                {
                    Rigidbody rb = holder.AddComponent<Rigidbody>();
                    rb.isKinematic = true;
                    rb.interpolation = RigidbodyInterpolation.Interpolate;
                }
            }
            if (module == "Boost")
            {
                BoxCollider trigger = holder.AddComponent<BoxCollider>();
                trigger.isTrigger = true; trigger.center = new Vector3(0, 1.2f, 0); trigger.size = new Vector3(8, 2.4f, 9);
                holder.AddComponent<BoostPad>();
            }
            return holder;
        }

        static void CreatePrefabs()
        {
            Folder("Prefabs");
            foreach (Module m in data.modules)
            {
                if (m.name.StartsWith("Terrain") || m.name.StartsWith("Town") || m.name.StartsWith("Forest")) continue;
                string path = Root + "Prefabs/" + m.name + ".prefab";
                if (File.Exists(path)) continue;
                string physics = m.name == "SoccerBall" || m.name == "Cone" ? m.name : null;
                bool collider = !(m.name.StartsWith("Decal") || m.name == "Boost" || m.name == "Balloon" || m.name == "Palm");
                GameObject go = Spawn(m.name, m.defaults, collider, false, physics);
                PrefabUtility.SaveAsPrefabAsset(go, path);
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ---------------------------------------------------------------- scene
        static void ComposeScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform root = new GameObject("StuntArena").transform;
            root.rotation = Quaternion.Euler(0, 180, 0);
            Dictionary<string, Transform> groups = new Dictionary<string, Transform>();

            foreach (Inst d in data.instances)
            {
                Transform parent;
                if (!groups.TryGetValue(d.group, out parent))
                {
                    parent = new GameObject(d.group).transform;
                    parent.SetParent(root, false);
                    groups[d.group] = parent;
                }
                bool physics = d.anim == "physics", moving = !physics && !string.IsNullOrEmpty(d.anim);
                GameObject go = Spawn(d.mod, d.mats, d.collider, moving, physics ? d.mod : null);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = V(d.pos);
                go.transform.localRotation = new Quaternion(d.rot[0], d.rot[1], d.rot[2], d.rot[3]);
                go.transform.localScale = Vector3.one * d.scale;
                if (moving)
                {
                    ObstacleMotion om = go.AddComponent<ObstacleMotion>();
                    om.mode = d.anim == "spin" ? ObstacleMotion.Mode.Spin : d.anim == "swing" ? ObstacleMotion.Mode.Swing : ObstacleMotion.Mode.Move;
                    om.axis = V(d.axis); om.speed = d.speed; om.amount = d.angle; om.period = d.period; om.phase = d.phase;
                }
                else if (!physics)
                {
                    foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
                }
            }

            Transform marks = new GameObject("SpawnPoints (taruh kendaraan di sini)").transform;
            foreach (Marker m in data.markers)
            {
                Transform t = new GameObject(m.name).transform;
                t.SetParent(marks, false);
                t.position = V(m.pos);
                t.rotation = Quaternion.Euler(0, m.yaw, 0);
            }

            CreateWater();
            CreateLighting();
            CreateCamera();

            Folder("Scenes");
            string path = AssetDatabase.GenerateUniqueAssetPath(Root + "Scenes/StuntArena.unity");
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stunt Arena] Selesai: " + data.instances.Length + " objek. Scene tersimpan di " + path);
        }

        static void CreateWater()
        {
            Folder("Generated");
            string meshPath = Root + "Generated/WaterMesh.asset", matPath = Root + "Materials/Water.mat";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                const int n = 220; const float half = 9000f;
                Vector3[] v = new Vector3[(n + 1) * (n + 1)];
                int[] tri = new int[n * n * 6];
                for (int z = 0, k = 0; z <= n; z++)
                    for (int x = 0; x <= n; x++, k++)
                    {
                        float a = x * 2f / n - 1f, b = z * 2f / n - 1f; // rapat di tengah, renggang di tepi
                        v[k] = new Vector3(half * (0.07f * a + 0.93f * a * a * a * a * a), 0, half * (0.07f * b + 0.93f * b * b * b * b * b));
                    }
                for (int z = 0, k = 0; z < n; z++)
                    for (int x = 0; x < n; x++)
                    {
                        int i = z * (n + 1) + x;
                        tri[k++] = i; tri[k++] = i + n + 1; tri[k++] = i + 1;
                        tri[k++] = i + 1; tri[k++] = i + n + 1; tri[k++] = i + n + 2;
                    }
                mesh = new Mesh { name = "WaterMesh", vertices = v, triangles = tri };
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("StuntArena/Water"));
                mat.SetTexture("_Waves", Tex("T_Water_N"));
                mat.SetTexture("_Mask", Tex("T_WaterMask"));
                mat.SetTexture("_Sky", Tex("T_Sky"));
                mat.SetVector("_Origin", new Vector4(data.terrainOrigin[0], data.terrainOrigin[1], data.terrainOrigin[2], 0));
                mat.SetVector("_SunDir", -SunDirection.normalized);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            GameObject water = new GameObject("Water");
            water.transform.position = new Vector3(-40, 0, 280);
            water.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = water.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        static void CreateLighting()
        {
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.957f, 0.87f);
            sun.intensity = 1.45f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.LookRotation(SunDirection);

            string skyPath = Root + "Materials/Sky.mat";
            Material sky = AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Panoramic"));
                sky.SetTexture("_MainTex", Tex("T_Sky"));
                sky.SetFloat("_Exposure", 1f);
                AssetDatabase.CreateAsset(sky, skyPath);
            }
            RenderSettings.skybox = sky;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.74f, 0.90f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.60f, 0.65f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.38f, 0.38f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogDensity = 0.00013f;
            RenderSettings.fogColor = new Color(0.68f, 0.82f, 0.93f);

            ReflectionProbe probe = new GameObject("Reflection Probe").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(-50, 190, 280);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.OnAwake;
            probe.size = new Vector3(6000, 2000, 6000);
            probe.farClipPlane = 6000f;
            probe.resolution = 256;
        }

        static void CreateCamera()
        {
            GameObject go = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            cam.fieldOfView = 55f;
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 9000f;
            cam.allowHDR = true;
            CinematicCamera cc = go.AddComponent<CinematicCamera>();
            cc.positions = new Vector3[data.cam.Length];
            cc.targets = new Vector3[data.cam.Length];
            for (int i = 0; i < data.cam.Length; i++) { cc.positions[i] = V(data.cam[i].pos); cc.targets[i] = V(data.cam[i].look); }
            go.transform.position = cc.positions[0];
            go.transform.LookAt(cc.targets[0]);
#if ARENA_URP
            if (!urp) return;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            string path = Root + "Generated/PostProcess.asset";
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
                Bloom bloom = profile.Add<Bloom>();
                bloom.threshold.Override(1.1f);
                bloom.intensity.Override(0.5f);
                ColorAdjustments grade = profile.Add<ColorAdjustments>();
                grade.contrast.Override(8f);
                grade.saturation.Override(14f);
                foreach (VolumeComponent c in profile.components) AssetDatabase.AddObjectToAsset(c, profile);
                EditorUtility.SetDirty(profile);
            }
            Volume volume = new GameObject("Post Processing").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = profile;
#endif
        }
    }
}
