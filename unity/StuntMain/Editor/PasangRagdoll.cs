using System;
using System.Collections.Generic;
using System.Linq;
using StuntCharacters;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StuntMain.EditorTools
{
    /// Ragdoll untuk semua karakter, dan barisan NPC Karakter2 3x9 serta Karakter7 3x3 di empat stage.
    public static class PasangRagdoll
    {
        [Serializable] class Ukuran { public string nama; public float tinggi, kepala, kepalaY, kepalaZ, lengan, siku, paha, betis; public float[] pinggul, dada; }
        [Serializable] class Data { public Ukuran[] karakter; }
        const string N = "Assets/StuntMain/NPC/";

        [MenuItem("Stunt Main/5. Pasang Ragdoll dan Barisan NPC", false, 5)]
        public static void Pasang()
        {
            var scene = EditorSceneManager.GetActiveScene();
            Data data = JsonUtility.FromJson<Data>(AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/StuntMain/Data/ukuran_tubuh.json").text);
            string log = "";
            foreach (BikeRider b in scene.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<BikeRider>(true)))
            {
                Ukuran u = data.karakter.First(x => x.nama == b.name);
                log += b.name + " " + Isi(b.gameObject, u) + "\n";
                if (b.bike != null) foreach (Transform t in b.bike.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Ragdoll.LapisanMotor;
            }
            GameObject lama = GameObject.Find("NPC");
            if (lama != null) UnityEngine.Object.DestroyImmediate(lama);
            GameObject karakter2 = Buat("Karakter2_NPC", data.karakter.First(x => x.nama == "Karakter2"), 0.916f, ref log);
            GameObject karakter7 = Buat("Karakter7_NPC", data.karakter.First(x => x.nama == "Karakter7"), 1.176f, ref log);
            GameObject akar = new GameObject("NPC");
            BarisanNPC m = akar.AddComponent<BarisanNPC>();
            m.tabrak = Klip("StuntSuara/Audio/Tabrakan"); m.jatuh = Klip("StuntSuara/Audio/Mendarat"); m.teriak = Klip("StuntMain/Audio/Teriak_Berat");
            Physics.SyncTransforms();
            // menghadap ke arah datangnya pemain, barisan memanjang ke belakang
            log += Baris(akar.transform, "Karakter2 3x9 - 05 Runway", karakter2, new Vector3(0f, 92f, 316f), 180f, 3, 9, 2.7f, 2.4f);
            log += Baris(akar.transform, "Karakter2 3x9 - 16 Dermaga", karakter2, new Vector3(-105f, 8f, 214f), 0f, 3, 9, 2.7f, 2.4f);
            log += Baris(akar.transform, "Karakter7 3x3 - 06 Bandul dan Palu", karakter7, new Vector3(0f, 92f, 411f), 180f, 3, 3, 2.4f, 2.4f);
            log += Baris(akar.transform, "Karakter7 3x3 - 18 Finish", karakter7, new Vector3(-105f, 4f, -7f), 0f, 3, 3, 2.4f, 2.4f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            System.IO.File.WriteAllText("Rekaman/Tes/ragdoll.txt", log + "SELESAI");
            Debug.Log("[Stunt Main] Ragdoll dan NPC terpasang.");
        }

        static AudioClip Klip(string n) { AudioClip k = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/" + n + ".wav"); if (k == null) Debug.LogError("klip hilang " + n); return k; }

        static string Isi(GameObject g, Ukuran u)
        {
            Ragdoll r = g.GetComponent<Ragdoll>(); if (r == null) r = g.AddComponent<Ragdoll>();
            r.tinggi = u.tinggi; r.kepala = u.kepala; r.kepalaY = u.kepalaY; r.kepalaZ = u.kepalaZ; r.lengan = u.lengan; r.siku = u.siku; r.paha = u.paha; r.betis = u.betis;
            r.lamaBangun = 1.5f; r.pinggul = u.pinggul; r.dada = u.dada;
            r.massa = Mathf.Clamp(75f * Mathf.Pow(u.tinggi / 1.8f, 3f) * Mathf.Sqrt(u.dada[0] / 0.38f), 65f, 260f);
            Dictionary<Transform, Matrix4x4> rest = new Dictionary<Transform, Matrix4x4>();
            foreach (SkinnedMeshRenderer s in g.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Matrix4x4[] bp = s.sharedMesh.bindposes; Transform[] bones = s.bones;
                for (int i = 0; i < bones.Length && i < bp.Length; i++)
                    if (bones[i] != null && !rest.ContainsKey(bones[i])) rest[bones[i]] = g.transform.worldToLocalMatrix * s.transform.localToWorldMatrix * bp[i].inverse;
            }
            Transform hips = g.GetComponentsInChildren<Transform>(true).First(t => t.name == "Hips");
            Transform[] urut = hips.GetComponentsInChildren<Transform>(true).Where(t => rest.ContainsKey(t)).ToArray();
            r.tulang = urut;
            r.posRest = urut.Select(t => (Vector3)rest[t].GetColumn(3)).ToArray();
            r.rotRest = urut.Select(t => Quaternion.LookRotation(rest[t].GetColumn(2), rest[t].GetColumn(1))).ToArray();
            EditorUtility.SetDirty(r);
            string[] wajib = { "Hips", "Head", "LeftArm", "LeftForeArm", "LeftHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightArm", "RightForeArm", "RightHand", "RightUpLeg", "RightLeg", "RightFoot" };
            string kurang = string.Join(",", wajib.Where(w => !urut.Any(t => t.name == w)).ToArray());
            int kp = Array.FindIndex(urut, t => t.name == "Head"), lk = Array.FindIndex(urut, t => t.name == "LeftFoot");
            return "tulang " + urut.Length + (kurang.Length > 0 ? " KURANG " + kurang : "") + " kepala " + (kp >= 0 ? r.posRest[kp].ToString("F2") : "-") + " kaki kiri " + (lk >= 0 ? r.posRest[lk].ToString("F2") : "-") + " skala " + hips.lossyScale.ToString("F2") + " massa " + r.massa.ToString("F0");
        }

        static string Baris(Transform akar, string nama, GameObject prefab, Vector3 depan, float hadap, int kolom, int baris, float jarakX, float jarakZ)
        {
            Transform g = new GameObject(nama).transform; g.SetParent(akar, false);
            g.SetPositionAndRotation(depan, Quaternion.Euler(0f, hadap, 0f));
            float yMin = 9999f, yMaks = -9999f; int n = 0;
            for (int z = 0; z < baris; z++) for (int x = 0; x < kolom; x++)
            {
                GameObject o = (GameObject)PrefabUtility.InstantiatePrefab(prefab, g);
                Vector3 p = g.TransformPoint(new Vector3((x - (kolom - 1) * 0.5f) * jarakX, 0f, -z * jarakZ));
                RaycastHit h;
                if (Physics.Raycast(p + Vector3.up * 1.2f, Vector3.down, out h, 4f, ~0, QueryTriggerInteraction.Ignore)) { p.y = h.point.y; n++; }
                o.transform.SetPositionAndRotation(p, g.rotation);
                o.name = prefab.name + " " + (z + 1) + "-" + (x + 1);
                yMin = Mathf.Min(yMin, p.y); yMaks = Mathf.Max(yMaks, p.y);
            }
            return nama + ": " + kolom * baris + " NPC, menapak " + n + ", y " + yMin.ToString("F2") + ".." + yMaks.ToString("F2") + "\n";
        }

        static GameObject Buat(string nama, Ukuran u, float jalan, ref string log)
        {
            foreach (string t in new[] { "_Base.jpg", "_Normal.jpg" })
            {
                TextureImporter ti = (TextureImporter)AssetImporter.GetAtPath(N + nama + t);
                ti.textureType = t == "_Normal.jpg" ? TextureImporterType.NormalMap : TextureImporterType.Default;
                ti.textureShape = TextureImporterShape.Texture2D; ti.sRGBTexture = t != "_Normal.jpg"; ti.maxTextureSize = 1024; ti.mipmapEnabled = true; ti.SaveAndReimport();
            }
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(N + nama + ".mat");
            if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(mat, N + nama + ".mat"); }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(N + nama + "_Base.jpg")); mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(N + nama + "_Normal.jpg")); mat.EnableKeyword("_NORMALMAP");
            mat.SetFloat("_Metallic", 0f); mat.SetFloat("_Smoothness", 0.38f); mat.enableInstancing = true; EditorUtility.SetDirty(mat);

            string fbx = N + nama + ".fbx", far = N + nama + "_Jauh.fbx";
            ModelImporter mi = (ModelImporter)AssetImporter.GetAtPath(fbx);
            mi.globalScale = 1f; mi.useFileScale = true; mi.importCameras = mi.importLights = false; mi.importAnimation = true;
            mi.animationType = ModelImporterAnimationType.Generic; mi.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            ModelImporterClipAnimation[] clips = mi.defaultClipAnimations;
            foreach (ModelImporterClipAnimation c in clips) { c.name = c.takeName.Substring(c.takeName.LastIndexOf('|') + 1); c.loopTime = c.name != "Wave"; }
            mi.clipAnimations = clips;
            mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), nama), mat);
            mi.SaveAndReimport();
            ModelImporter mf = (ModelImporter)AssetImporter.GetAtPath(far);
            mf.globalScale = 1f; mf.useFileScale = true; mf.importAnimation = false; mf.animationType = ModelImporterAnimationType.None;
            mf.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), nama), mat);
            mf.SaveAndReimport();

            Dictionary<string, AnimationClip> k = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>().Where(c => !c.name.StartsWith("__preview__")).ToDictionary(c => c.name);
            string pc = N + nama + ".controller";
            AssetDatabase.DeleteAsset(pc);
            AnimatorController ac = AnimatorController.CreateAnimatorControllerAtPath(pc);
            ac.AddParameter("Speed", AnimatorControllerParameterType.Float);
            BlendTree tree; AnimatorState st = ac.CreateBlendTreeInController("Gerak", out tree);
            tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false; tree.AddChild(k["Idle"], 0f); tree.AddChild(k["Walk"], 1f);
            ac.layers[0].stateMachine.defaultState = st;

            GameObject root = new GameObject(nama);
            GameObject dekat = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(fbx), root.transform); dekat.name = "Dekat";
            GameObject jauh = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(far), root.transform); jauh.name = "Jauh";
            Animator an = dekat.GetComponent<Animator>(); if (an == null) an = dekat.AddComponent<Animator>();
            an.runtimeAnimatorController = ac; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            foreach (Renderer r in jauh.GetComponentsInChildren<Renderer>()) { r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
            foreach (Renderer r in dekat.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
            log += nama + " " + Isi(dekat, u) + " | jauh " + jauh.GetComponentInChildren<Renderer>().bounds.ToString("F2") + " dekat " + dekat.GetComponentInChildren<SkinnedMeshRenderer>().bounds.ToString("F2") + "\n";
            CapsuleCollider cc = root.AddComponent<CapsuleCollider>(); cc.isTrigger = true;
            cc.radius = u.dada[0] * 0.62f; cc.height = u.tinggi; cc.center = new Vector3(0f, u.tinggi * 0.5f, 0f);
            NPC n = root.AddComponent<NPC>(); n.dekat = dekat; n.jauh = jauh; n.ragdoll = dekat.GetComponent<Ragdoll>(); n.animator = an; n.badan = cc; n.lajuJalan = jalan; n.jari = u.dada[0] * 0.55f;
            dekat.SetActive(false);
            GameObject pf = PrefabUtility.SaveAsPrefabAsset(root, N + nama + ".prefab");
            UnityEngine.Object.DestroyImmediate(root);
            return pf;
        }
    }
}
