#pragma warning disable 0649
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace StuntCharacters.EditorTools
{
    public static class CharacterSetup
    {
        [Serializable] class Mat { public string name, @base, normal, ms, emis, mode; public float[] color, color2; public float metallic, smooth, emisPow; public bool doubleSided; }
        [Serializable] class Character { public string name; public float height, walkSpeed, runSpeed, radius, bikeScale; public float[] mountPoint; public Mat[] materials, accessories, bikeMaterials; }
        [Serializable] class BikeData { public float[] head, front, rear, stand, steerAxis; public float steerAngle, frontRadius, rearRadius; }
        [Serializable] class Data { public Character[] characters; public BikeData bike; }

        const string Root = "Assets/StuntCharacters/";
        static readonly string[] Dances = { "Dance_Groove", "Dance_Disco", "Dance_Shuffle" };
        static bool urp;

        [MenuItem("Stunt Characters/1. Siapkan Karakter, Motor, dan Scene Demo", false, 1)]
        public static void Setup()
        {
            RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
            urp = pipeline != null && pipeline.GetType().Name.Contains("Universal");
            if (pipeline != null && !urp)
            {
                EditorUtility.DisplayDialog("Stunt Characters", "Paket ini mendukung URP dan Built-in Render Pipeline. Project ini memakai pipeline lain (HDRP).", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                TextAsset json = AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/characters.json");
                if (json == null) throw new FileNotFoundException(Root + "Data/characters.json tidak ditemukan. Jangan pindahkan folder StuntCharacters.");
                Data data = JsonUtility.FromJson<Data>(json.text);
                if (!AssetDatabase.IsValidFolder(Root + "Prefabs")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Prefabs");
                List<GameObject> prefabs = new List<GameObject>(), bikes = new List<GameObject>();
                EnsureFolder(Root + "Accessories"); EnsureFolder(Root + "Accessories/Materials"); EnsureFolder(Root + "Bike/Materials"); EnsureFolder(Root + "Prefabs/Motor");
                EditorUtility.DisplayProgressBar("Stunt Characters", "Menyiapkan motor...", 0f);
                ImportTextures(Root + "Bike/Textures");
                ImportBike();
                for (int i = 0; i < data.characters.Length; i++)
                {
                    Character c = data.characters[i];
                    EditorUtility.DisplayProgressBar("Stunt Characters", "Menyiapkan " + c.name + "...", (float)i / data.characters.Length);
                    ImportTextures(Dir(c) + "Textures");
                    Dictionary<string, Material> mats = CreateMaterials(c.materials, Dir(c) + "Materials", Dir(c) + "Textures/");
                    foreach (KeyValuePair<string, Material> kv in CreateMaterials(c.accessories, Root + "Accessories/Materials", "")) mats[kv.Key] = kv.Value;
                    ImportModel(c, mats);
                    prefabs.Add(CreatePrefab(c, CreateController(c)));
                    bikes.Add(CreateBike(c, data.bike));
                    AssetDatabase.SaveAssets();
                    EditorUtility.UnloadUnusedAssetsImmediate();
                    GC.Collect();
                    Debug.Log("[Stunt Characters] siap: " + c.name);
                }
                CreateDemoScene(data, prefabs, bikes);
            }
            finally { EditorUtility.ClearProgressBar(); }
        }

        static string Dir(Character c) { return Root + "Characters/" + c.name + "/"; }

        static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(path.Substring(0, path.LastIndexOf('/')), path.Substring(path.LastIndexOf('/') + 1));
        }

        static void ImportTextures(string dir)
        {
            if (!AssetDatabase.IsValidFolder(dir)) return;
            foreach (string guid in AssetDatabase.FindAssets("t:Texture", new[] { dir }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid), n = Path.GetFileNameWithoutExtension(path);
                TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti == null || ti.userData == "stunt") continue;
                bool normal = n.EndsWith("_Normal"), linear = n.EndsWith("_MS");
                ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.sRGBTexture = !(normal || linear);
                ti.textureShape = TextureImporterShape.Texture2D;
                ti.maxTextureSize = 2048;
                ti.anisoLevel = 4;
                ti.alphaIsTransparency = n == "Flame_Mask";
                ti.userData = "stunt";
                ti.SaveAndReimport();
            }
        }

        static Texture2D Tex(string dir, string file)
        {
            return string.IsNullOrEmpty(file) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(dir + file);
        }

        static Dictionary<string, Material> CreateMaterials(Mat[] list, string dir, string texDir)
        {
            EnsureFolder(dir);
            Dictionary<string, Material> result = new Dictionary<string, Material>();
            foreach (Mat m in list)
            {
                string path = dir + "/" + m.name + ".mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) { mat = MakeMaterial(texDir, m); AssetDatabase.CreateAsset(mat, path); } // material yang sudah kamu ubah tidak ditimpa
                result[m.name] = mat;
            }
            return result;
        }

        static Material MakeMaterial(string texDir, Mat m)
        {
            if (m.mode == "flame")
            {
                Material flame = new Material(Shader.Find("StuntCharacters/Wheel Flame")) { name = m.name };
                flame.SetTexture("_Mask", Tex(texDir, "Flame_Mask.png"));
                flame.SetColor("_Outer", new Color(m.color[0], m.color[1], m.color[2], 1f));
                flame.SetColor("_Inner", new Color(m.color2[0], m.color2[1], m.color2[2], 1f));
                return flame;
            }
            bool twoSidedBuiltin = !urp && m.doubleSided;
            Material mat = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : twoSidedBuiltin ? "StuntCharacters/Two Sided (Built-in)" : "Standard")) { name = m.name };
            Color color = new Color(m.color[0], m.color[1], m.color[2], 1f);
            Texture2D baseTex = Tex(texDir, m.@base), normal = Tex(texDir, m.normal), ms = Tex(texDir, m.ms), emis = Tex(texDir, m.emis);
            mat.SetColor(urp ? "_BaseColor" : "_Color", color);
            if (baseTex != null) mat.SetTexture(urp ? "_BaseMap" : "_MainTex", baseTex);
            if (normal != null) { mat.SetTexture("_BumpMap", normal); mat.EnableKeyword("_NORMALMAP"); }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword(urp ? "_METALLICSPECGLOSSMAP" : "_METALLICGLOSSMAP");
                mat.SetFloat("_Metallic", 1f);
                mat.SetFloat(urp ? "_Smoothness" : "_GlossMapScale", 1f);
            }
            else
            {
                mat.SetFloat("_Metallic", m.metallic);
                mat.SetFloat(urp ? "_Smoothness" : twoSidedBuiltin ? "_GlossMapScale" : "_Glossiness", m.smooth);
            }
            if (m.emisPow > 0f && !twoSidedBuiltin)
            {
                mat.EnableKeyword("_EMISSION");
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
                if (emis != null) mat.SetTexture("_EmissionMap", emis);
                mat.SetColor("_EmissionColor", (emis != null ? Color.white : color.linear) * m.emisPow);
            }
            if (m.mode == "glass")
            {
                color.a = 0.45f;
                mat.SetColor(urp ? "_BaseColor" : "_Color", color);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                mat.SetFloat("_ZWrite", 0f);
                if (urp) { mat.SetFloat("_Surface", 1f); mat.SetFloat("_Blend", 0f); mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); }
                else { mat.SetFloat("_Mode", 2f); mat.EnableKeyword("_ALPHABLEND_ON"); }
                mat.renderQueue = (int)RenderQueue.Transparent;
            }
            if (urp && m.doubleSided) { mat.SetFloat("_Cull", 0f); mat.doubleSidedGI = true; }
            return mat;
        }

        static void ImportModel(Character c, Dictionary<string, Material> mats)
        {
            string path = Dir(c) + c.name + ".fbx";
            ModelImporter mi = AssetImporter.GetAtPath(path) as ModelImporter;
            if (mi == null) throw new FileNotFoundException("Model hilang: " + path);
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = true;
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            mi.animationCompression = ModelImporterAnimationCompression.KeyframeReduction;
            mi.animationRotationError = 0.1f;
            mi.animationPositionError = 0.1f;
            foreach (KeyValuePair<string, Material> kv in mats)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            foreach (ModelImporterClipAnimation clip in clips)
            {
                clip.name = clip.takeName.Substring(clip.takeName.LastIndexOf('|') + 1);
                clip.loopTime = clip.name != "Wave" && clip.name != "Mount" && clip.name != "Dismount";
            }
            mi.clipAnimations = clips;
            mi.SaveAndReimport();
        }

        static AnimatorController CreateController(Character c)
        {
            string path = Dir(c) + c.name + ".controller";
            AnimatorController old = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (old != null)
            {
                foreach (AnimatorControllerParameter p in old.parameters) if (p.name == "Riding") return old;
                AssetDatabase.DeleteAsset(path); // versi lama tanpa animasi motor
            }
            Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
            foreach (UnityEngine.Object o in AssetDatabase.LoadAllAssetsAtPath(Dir(c) + c.name + ".fbx"))
            {
                AnimationClip clip = o as AnimationClip;
                if (clip != null && !clip.name.StartsWith("__preview__")) clips[clip.name] = clip;
            }
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            ac.AddParameter("Dance", AnimatorControllerParameterType.Int);
            ac.AddParameter("Wave", AnimatorControllerParameterType.Trigger);
            ac.AddParameter("Riding", AnimatorControllerParameterType.Bool);
            ac.AddParameter("Steer", AnimatorControllerParameterType.Float);
            AnimatorStateMachine sm = ac.layers[0].stateMachine;

            BlendTree tree;
            AnimatorState move = ac.CreateBlendTreeInController("Locomotion", out tree);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(Clip(c, clips, "Idle"), 0f);
            tree.AddChild(Clip(c, clips, "Walk"), 1f);
            tree.AddChild(Clip(c, clips, "Run"), 2f);
            sm.defaultState = move;

            AnimatorState wave = sm.AddState("Wave");
            wave.motion = Clip(c, clips, "Wave");
            AnimatorStateTransition toWave = sm.AddAnyStateTransition(wave);
            toWave.AddCondition(AnimatorConditionMode.If, 0f, "Wave");
            toWave.duration = 0.2f; toWave.hasExitTime = false; toWave.canTransitionToSelf = false;
            AnimatorStateTransition back = wave.AddTransition(move);
            back.hasExitTime = true; back.exitTime = 0.93f; back.duration = 0.2f;

            for (int i = 0; i < Dances.Length; i++)
            {
                AnimatorState dance = sm.AddState(Dances[i]);
                dance.motion = Clip(c, clips, Dances[i]);
                AnimatorStateTransition enter = sm.AddAnyStateTransition(dance);
                enter.AddCondition(AnimatorConditionMode.Equals, i + 1, "Dance");
                enter.duration = 0.25f; enter.hasExitTime = false; enter.canTransitionToSelf = false;
                AnimatorStateTransition exit = dance.AddTransition(move);
                exit.AddCondition(AnimatorConditionMode.Equals, 0, "Dance");
                exit.duration = 0.25f; exit.hasExitTime = false;
            }

            // naik -> berkendara (belok kiri/lurus/kanan) -> turun
            AnimatorState mount = sm.AddState("Mount"), dismount = sm.AddState("Dismount");
            mount.motion = Clip(c, clips, "Mount");
            dismount.motion = Clip(c, clips, "Dismount");
            BlendTree rideTree;
            AnimatorState ride = ac.CreateBlendTreeInController("Ride", out rideTree);
            rideTree.blendParameter = "Steer";
            rideTree.useAutomaticThresholds = false;
            rideTree.AddChild(Clip(c, clips, "Ride_Left"), -1f);
            rideTree.AddChild(Clip(c, clips, "Ride"), 0f);
            rideTree.AddChild(Clip(c, clips, "Ride_Right"), 1f);
            Link(move, mount, AnimatorConditionMode.If, 0.12f);
            Then(mount, ride, 0.97f, 0.08f);
            Link(ride, dismount, AnimatorConditionMode.IfNot, 0.12f);
            Then(dismount, move, 0.95f, 0.14f);
            sm.defaultState = move;
            AssetDatabase.SaveAssets();
            return ac;
        }

        static void Link(AnimatorState from, AnimatorState to, AnimatorConditionMode mode, float duration)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.AddCondition(mode, 0f, "Riding");
            t.hasExitTime = false; t.hasFixedDuration = true; t.duration = duration;
        }

        static void Then(AnimatorState from, AnimatorState to, float exitTime, float duration)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = true; t.exitTime = exitTime; t.hasFixedDuration = true; t.duration = duration;
        }

        static AnimationClip Clip(Character c, Dictionary<string, AnimationClip> clips, string name)
        {
            AnimationClip clip;
            if (!clips.TryGetValue(name, out clip)) throw new Exception(c.name + ": animasi " + name + " tidak ditemukan di FBX.");
            return clip;
        }

        static GameObject CreatePrefab(Character c, AnimatorController controller)
        {
            string path = Root + "Prefabs/" + c.name + ".prefab";
            GameObject old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null && old.GetComponent<BikeRider>() != null) return old;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Dir(c) + c.name + ".fbx"));
            Animator animator = go.GetComponent<Animator>();
            if (animator == null) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) r.updateWhenOffscreen = true;
            CharacterMotion motion = go.AddComponent<CharacterMotion>();
            motion.walkSpeed = c.walkSpeed;
            motion.runSpeed = c.runSpeed;
            go.AddComponent<BikeRider>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        // ---------------------------------------------------------------- motor
        static void ImportBike()
        {
            ModelImporter mi = AssetImporter.GetAtPath(Root + "Bike/SuperBike.fbx") as ModelImporter;
            if (mi == null) throw new FileNotFoundException("Model motor hilang: " + Root + "Bike/SuperBike.fbx");
            mi.globalScale = 1f;
            mi.useFileScale = true;
            mi.importAnimation = false;
            mi.animationType = ModelImporterAnimationType.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.SaveAndReimport();
        }

        static Vector3 V(float[] a) { return new Vector3(a[0], a[1], a[2]); }

        static Transform Node(string name, Transform parent, Vector3 position)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            return t;
        }

        static Transform Part(string part, Transform parent, Vector3 position, Character c, Dictionary<string, Material> mats)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Bike/SuperBike.fbx");
            foreach (MeshRenderer source in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (source.gameObject.name != "Bike_" + part) continue;
                GameObject go = new GameObject(part);
                go.transform.SetParent(parent, false);
                go.transform.localPosition = position;
                go.AddComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                Material[] list = source.sharedMaterials;
                for (int i = 0; i < list.Length; i++)
                {
                    string slot = list[i] != null ? list[i].name : "Black";
                    Material m;
                    if (!mats.TryGetValue(c.name + "_" + slot, out m) && !mats.TryGetValue("Bike_" + slot, out m))
                        Debug.LogWarning("[Stunt Characters] Material motor tidak ditemukan: " + slot);
                    list[i] = m;
                }
                r.sharedMaterials = list;
                if (part.EndsWith("Flame")) r.shadowCastingMode = ShadowCastingMode.Off;
                return go.transform;
            }
            throw new Exception("Bagian motor tidak ditemukan: " + part);
        }

        static GameObject CreateBike(Character c, BikeData d)
        {
            Dictionary<string, Material> mats = CreateMaterials(c.bikeMaterials, Root + "Bike/Materials", Root + "Bike/Textures/");
            string path = Root + "Prefabs/Motor/Motor_" + c.name + ".prefab";
            GameObject old = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (old != null) return old;
            float s = c.bikeScale;
            GameObject root = new GameObject("Motor_" + c.name);
            Transform lean = Node("Lean", root.transform, Vector3.zero);
            Transform model = Node("Model", lean, Vector3.zero);
            model.localScale = Vector3.one * s;
            Part("Body", model, Vector3.zero, c, mats);
            Transform steer = Node("Steer", model, V(d.head));
            Part("Steer", steer, -V(d.head), c, mats);
            Transform front = Part("FrontWheel", steer, V(d.front) - V(d.head), c, mats);
            Transform rear = Part("RearWheel", model, V(d.rear), c, mats);
            Transform stand = Node("Stand", model, V(d.stand));
            Part("Stand", stand, -V(d.stand), c, mats);
            GameObject flameA = Part("FrontFlame", steer, V(d.front) - V(d.head), c, mats).gameObject;
            GameObject flameB = Part("RearFlame", model, V(d.rear), c, mats).gameObject;
            flameA.SetActive(false);
            flameB.SetActive(false);

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.mass = 220f;
            CapsuleCollider capsule = root.AddComponent<CapsuleCollider>();
            capsule.direction = 2;
            capsule.radius = 0.30f * s;
            capsule.height = 1.95f * s;
            capsule.center = new Vector3(0, 0.305f * s, 0);
            capsule.sharedMaterial = SlipperyMaterial();

            StuntBike bike = root.AddComponent<StuntBike>();
            bike.lean = lean; bike.steer = steer; bike.frontWheel = front; bike.rearWheel = rear; bike.stand = stand;
            bike.mountPoint = Node("MountPoint", lean, V(c.mountPoint));
            bike.flames = new[] { flameA, flameB };
            bike.steerAxis = V(d.steerAxis); bike.steerAngle = d.steerAngle;
            bike.frontRadius = d.frontRadius; bike.rearRadius = d.rearRadius; bike.size = s;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

#if UNITY_6000_0_OR_NEWER
        static PhysicsMaterial SlipperyMaterial()
        {
            string path = Root + "Bike/Materials/Licin.physicMaterial";
            PhysicsMaterial m = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);
            if (m != null) return m;
            m = new PhysicsMaterial("Licin") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f, frictionCombine = PhysicsMaterialCombine.Minimum };
#else
        static PhysicMaterial SlipperyMaterial()
        {
            string path = Root + "Bike/Materials/Licin.physicMaterial";
            PhysicMaterial m = AssetDatabase.LoadAssetAtPath<PhysicMaterial>(path);
            if (m != null) return m;
            m = new PhysicMaterial("Licin") { dynamicFriction = 0f, staticFriction = 0f, bounciness = 0f, frictionCombine = PhysicMaterialCombine.Minimum };
#endif
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        [MenuItem("Stunt Characters/2. Taruh Karakter Terpilih + Motor di Arena", false, 2)]
        public static void PlaceInArena()
        {
            GameObject prefab = Selection.activeObject as GameObject;
            string name = prefab != null ? prefab.name : "";
            GameObject character = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + name + ".prefab");
            GameObject motor = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Motor/Motor_" + name + ".prefab");
            if (character == null || motor == null)
            {
                EditorUtility.DisplayDialog("Stunt Characters", "Pilih dulu satu prefab karakter di " + Root + "Prefabs, lalu jalankan menu ini lagi.", "OK");
                return;
            }
            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;
            for (int i = 1; i <= 8; i++)
            {
                GameObject spawn = GameObject.Find("Spawn_" + i);
                if (spawn == null) break;
                position = spawn.transform.position;
                rotation = spawn.transform.rotation;
                bool used = false;
                foreach (GameObject g in SceneManager.GetActiveScene().GetRootGameObjects())
                    if (g.GetComponent<StuntBike>() != null && Vector3.Distance(g.transform.position, position) < 2.5f) used = true;
                if (!used) break;
            }
            BikeRider rider = PlacePair(character, motor, position, rotation);
            rider.playerControlled = true;
            Camera cam = Camera.main;
            if (cam != null)
            {
                foreach (MonoBehaviour b in cam.GetComponents<MonoBehaviour>()) if (b != null && b.GetType().Name == "CinematicCamera") b.enabled = false;
                StuntCamera follow = cam.GetComponent<StuntCamera>();
                if (follow == null) follow = cam.gameObject.AddComponent<StuntCamera>();
                follow.target = rider;
                cam.transform.position = position - rotation * Vector3.forward * 6f + Vector3.up * 2.5f;
            }
            EditorSceneManager.MarkSceneDirty(rider.gameObject.scene);
            Selection.activeGameObject = rider.gameObject;
        }

        static BikeRider PlacePair(GameObject character, GameObject motor, Vector3 position, Quaternion rotation)
        {
            GameObject bike = (GameObject)PrefabUtility.InstantiatePrefab(motor);
            bike.transform.position = position + Vector3.up * 0.02f;
            bike.transform.rotation = rotation;
            GameObject go = (GameObject)PrefabUtility.InstantiatePrefab(character);
            StuntBike sb = bike.GetComponent<StuntBike>();
            go.transform.position = position + rotation * (sb.mountPoint.localPosition + new Vector3(-0.9f, 0, 0.2f));
            go.transform.rotation = rotation;
            BikeRider rider = go.GetComponent<BikeRider>();
            rider.bike = sb;
            return rider;
        }

        static void Block(string name, Vector3 center, Vector3 size, Color color)
        {
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name;
            g.transform.position = center;
            g.transform.localScale = size;
            string path = Root + "Demo/" + name + ".mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find(urp ? "Universal Render Pipeline/Lit" : "Standard"));
                m.SetColor(urp ? "_BaseColor" : "_Color", color);
                AssetDatabase.CreateAsset(m, path);
            }
            g.GetComponent<MeshRenderer>().sharedMaterial = m;
        }

        static void CreateDemoScene(Data data, List<GameObject> prefabs, List<GameObject> bikes)
        {
            if (!AssetDatabase.IsValidFolder(Root + "Demo")) AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Demo");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Block("Lantai", new Vector3(0, -0.5f, 30f), new Vector3(120, 1f, 160), new Color(1f, 0.6f, 0.1f));
            BikeRider player = null;
            for (int i = 0; i < prefabs.Count; i++)
            {
                float x = (i - (prefabs.Count - 1) * 0.5f) * 3.6f;
                BikeRider rider = PlacePair(prefabs[i], bikes[i], new Vector3(x, 0, 0), Quaternion.Euler(0, 180, 0));
                rider.autoDemo = i != 0;
                if (i == 0)
                {
                    player = rider;
                    player.playerControlled = true;
                    player.bike.transform.SetPositionAndRotation(new Vector3(0, 0.02f, -9f), Quaternion.identity);
                    player.transform.SetPositionAndRotation(new Vector3(-2.2f, 0, -9f), Quaternion.identity);
                }
            }
            Light sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45, 25, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.62f, 0.68f, 0.75f);
            GameObject camera = new GameObject("Main Camera") { tag = "MainCamera" };
            Camera cam = camera.AddComponent<Camera>();
            camera.AddComponent<AudioListener>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.55f, 0.77f, 0.97f);
            cam.fieldOfView = 50f;
            camera.transform.position = new Vector3(0, 3f, -15f);
            camera.transform.rotation = Quaternion.Euler(6, 0, 0);
            StuntCamera follow = camera.AddComponent<StuntCamera>();
            follow.target = player;
            cam.farClipPlane = 1500f;
            string path = AssetDatabase.GenerateUniqueAssetPath(Root + "Demo/CharacterDemo.unity");
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.SaveAssets();
            Debug.Log("[Stunt Characters] Selesai: " + prefabs.Count + " karakter dan motornya. Prefab ada di " + Root + "Prefabs, scene demo di " + path);
        }
    }
}
