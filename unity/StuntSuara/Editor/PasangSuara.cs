using System.Collections.Generic;
using System.Linq;
using StuntCharacters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace StuntSuara.EditorTools
{
    public static class PasangSuara
    {
        const string Root = "Assets/StuntSuara/Audio/";

        [MenuItem("Stunt Suara/1. Pasang Semua Sound Effect ke Scene 4K", false, 1)]
        public static void Pasang()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/SuperheroStunt_4K.unity", OpenSceneMode.Single);
            List<Transform> semua = new List<Transform>();
            foreach (GameObject g in scene.GetRootGameObjects()) semua.AddRange(g.GetComponentsInChildren<Transform>(true));

            BikeRider pemain = semua.Select(t => t.GetComponent<BikeRider>()).FirstOrDefault(r => r != null && r.playerControlled);
            int motor = 0, rintangan = 0, cincin = 0;
            foreach (Transform t in semua)
            {
                StuntBike b = t.GetComponent<StuntBike>();
                if (b != null)
                {
                    SuaraMotor s = Ambil<SuaraMotor>(t.gameObject);
                    s.pemain = pemain != null && pemain.bike == b;
                    s.idle = K("Mesin_Idle"); s.rendah = K("Mesin_Rendah"); s.tinggi = K("Mesin_Tinggi"); s.nyala = K("Mesin_Nyala"); s.ban = K("Ban_Decit");
                    s.boost = K("Boost"); s.mendarat = K("Mendarat"); s.tabrakan = K("Tabrakan"); s.pantul = K("Pantul_Balon"); s.cincin = K("Cincin");
                    s.cebur = K("Cebur_Air"); s.standar = K("Standar_Motor"); s.naik = K("Naik_Motor");
                    motor++;
                }
                if (t.GetComponent("ObstacleMotion") != null && (Nama(t, "Sweeper_Arm") || Nama(t, "SpikeLog") || Nama(t, "Pendulum_Ball") || Nama(t, "Hammer") || Nama(t, "Crusher") || Nama(t, "Windmill_Blades")))
                {
                    AudioSource a = Ambil<AudioSource>(t.gameObject);
                    a.clip = K("Putar_Rintangan"); a.loop = true; a.playOnAwake = false; a.spatialBlend = 1f; a.dopplerLevel = 0f;
                    a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 5f; a.maxDistance = Nama(t, "Windmill_Blades") ? 90f : 45f; a.volume = 0.1f;
                    Ambil<SuaraRintangan>(t.gameObject);
                    rintangan++;
                }
                if (Nama(t, "RingGate") && (t.parent == null || !Nama(t.parent, "RingGate")) && t.Find("Suara Cincin") == null)
                {
                    Renderer[] rs = t.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    Bounds bo = rs[0].bounds; foreach (Renderer r in rs) bo.Encapsulate(r.bounds);
                    GameObject g = new GameObject("Suara Cincin");
                    g.transform.position = bo.center;
                    g.transform.SetParent(t, true);
                    SphereCollider c = g.AddComponent<SphereCollider>();
                    c.isTrigger = true; c.radius = Mathf.Max(3f, Mathf.Max(bo.size.x, bo.size.z) * 0.36f);
                    cincin++;
                }
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                if (cam.GetComponent<AudioListener>() == null) cam.gameObject.AddComponent<AudioListener>();
                SuaraLatar l = Ambil<SuaraLatar>(cam.gameObject);
                l.pemain = pemain; l.angin = K("Angin"); l.laut = K("Laut"); l.langkah = K("Langkah"); l.konfeti = K("Konfeti"); l.hitung = K("Hitung"); l.hitungGo = K("Hitung_Go");
                Ambil<TesFPS>(cam.gameObject);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[Stunt Suara] Selesai: " + motor + " motor, " + rintangan + " rintangan, " + cincin + " cincin, pemain " + (pemain != null ? pemain.name : "TIDAK ADA"));
        }

        static bool Nama(Transform t, string n) { return t.name.StartsWith(n); }
        static T Ambil<T>(GameObject g) where T : Component { T c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }
        static AudioClip K(string n)
        {
            AudioClip k = AssetDatabase.LoadAssetAtPath<AudioClip>(Root + n + ".wav");
            if (k == null) Debug.LogError("[Stunt Suara] klip hilang: " + n);
            return k;
        }
    }
}
