using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace StuntSuara
{
    /// F8 = ukur FPS selama 10 detik. Hasil tampil di layar dan ditambahkan ke Rekaman/FPS.txt
    public class TesFPS : MonoBehaviour
    {
        public float durasi = 10f;
        readonly List<float> data = new List<float>(4000);
        float mulai = -1f, sampai;
        string pesan = "";
        readonly float[] suara = new float[1024];
        float keras;

        void OnEnable() { mulai = -1f; }

        void OnGUI()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F8 && mulai < 0f) { data.Clear(); keras = 0f; mulai = Time.realtimeSinceStartup; e.Use(); }
            if (e.type != EventType.Repaint) return;
            if (mulai >= 0f) GUI.Label(new Rect(16, 40, 600, 30), "Mengukur FPS...");
            else if (Time.realtimeSinceStartup < sampai) GUI.Label(new Rect(16, 40, 1200, 30), pesan);
        }

        void Update()
        {
            if (mulai < 0f) return;
            data.Add(Time.unscaledDeltaTime);
            AudioListener.GetOutputData(suara, 0);
            float jumlah = 0f; foreach (float x in suara) jumlah += x * x;
            keras = Mathf.Max(keras, Mathf.Sqrt(jumlah / suara.Length));
            if (Time.realtimeSinceStartup - mulai < durasi) return;
            mulai = -1f;
            if (data.Count < 3) return;
            data.RemoveAt(0);
            float total = 0f; foreach (float t in data) total += t;
            List<float> urut = new List<float>(data); urut.Sort(); urut.Reverse();
            int n = Mathf.Max(1, urut.Count / 100); float buruk = 0f;
            for (int i = 0; i < n; i++) buruk += urut[i];
            string mode = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "?";
            pesan = "FPS rata-rata " + (data.Count / total).ToString("F1") + " | 1% terendah " + (n / buruk).ToString("F1") + " | " + Screen.width + "x" + Screen.height + " | " + mode + " | " + SystemInfo.graphicsDeviceName;
            sampai = Time.realtimeSinceStartup + 10f;
            string d = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman");
            Directory.CreateDirectory(d);
            File.AppendAllText(Path.Combine(d, "FPS.txt"), DateTime.Now.ToString("HH:mm:ss ") + pesan + " | skala " + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset ? ((UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline).renderScale : 0f).ToString("F2") + " | frame " + data.Count + " | suara puncak RMS " + keras.ToString("F3") + "\n");
            Debug.Log("[Stunt Suara] " + pesan);
        }
    }
}
