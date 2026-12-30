using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StuntMain
{
    /// Menjaga 60 FPS di Mode Ringan: resolusi render naik-turun sendiri, efek berat dan benda jauh dimatikan.
    /// Tidak mengubah apa pun di Mode Ultra atau saat merekam 4K.
    public class Penjaga60 : MonoBehaviour
    {
        public float targetFps = 60f;
        [Range(0.4f, 1f)] public float skalaMin = 0.5f;
        [Range(0.4f, 1f)] public float skalaMaks = 0.9f;
        [Tooltip("Lapisan benda kecil dan jarak tampilnya (m)")] public int lapisanKecil = 8, lapisanSedang = 9;
        public float jarakKecil = 170f, jarakSedang = 420f;
        public GameObject[] matikanDiRingan;

        public float Skala { get; private set; }

        UniversalRenderPipelineAsset urp;
        float skalaAsal, waktu, jumlah, tahan;
        int targetLama;
        bool ringan;

        void OnEnable()
        {
            urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            ringan = urp != null && urp.name.Contains("Ringan");
            targetLama = Application.targetFrameRate;
            Camera cam = GetComponent<Camera>();
            float[] j = new float[32];
            j[lapisanKecil] = ringan ? jarakKecil : 900f;
            j[lapisanSedang] = ringan ? jarakSedang : 0f;
            cam.layerCullDistances = j;
            if (matikanDiRingan != null) foreach (GameObject g in matikanDiRingan) if (g != null) g.SetActive(!ringan);
            if (!ringan) { Skala = urp != null ? urp.renderScale : 1f; return; }

            Application.targetFrameRate = Mathf.RoundToInt(targetFps);
            skalaAsal = urp.renderScale;
            Skala = skalaAsal;
            waktu = jumlah = 0f; tahan = 3f;
            UniversalAdditionalCameraData d = cam.GetUniversalAdditionalCameraData();
            d.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            d.dithering = false;
        }

        void OnDisable()
        {
            Application.targetFrameRate = targetLama;
            if (ringan && urp != null) urp.renderScale = skalaAsal;
        }

        void Update()
        {
            if (!ringan || Time.captureFramerate > 0) return;
            float dt = Time.unscaledDeltaTime;
            if (tahan > 0f) { tahan -= dt; return; }
            if (dt > 0.25f) return;
            waktu += dt; jumlah++;
            if (waktu < 0.75f) return;
            float fps = jumlah / waktu;
            waktu = jumlah = 0f;
            float baru = Skala;
            if (fps < targetFps * 0.95f) baru = Skala - (fps < targetFps * 0.8f ? 0.1f : 0.05f);
            else if (fps > targetFps * 0.985f) { baru = Skala + 0.05f; tahan = 4f; }
            baru = Mathf.Clamp(baru, skalaMin, skalaMaks);
            if (Mathf.Abs(baru - Skala) > 0.001f) { Skala = baru; urp.renderScale = baru; }
        }
    }
}
