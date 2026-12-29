using System.Collections;
using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using Unity.Collections;
using UnityEditor;
using UnityEditor.Media;
#endif

namespace StuntGrafik
{
    /// F9 = foto 4K, F10 = mulai/berhenti merekam video 4K. Hasil ada di folder Rekaman di dalam project.
    /// Setiap frame ditunggu sampai selesai, jadi video tetap mulus walau di layar terlihat lambat.
    public class Perekam4K : MonoBehaviour
    {
        // ubah di sini kalau perlu
        const int lebar = 3840, tinggi = 2160, fps = 30, bitrate = 45000000;
        public bool Merekam { get; private set; }

#if UNITY_EDITOR
        MediaEncoder enc;
#endif
        bool minta, foto;
        int jumlah;
        RenderTexture rt;
        string pesan = "";
        float sampaiKapan;

        void OnGUI()
        {
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F10) { minta = !minta; if (minta) StartCoroutine(Rekam()); e.Use(); }
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F9 && !Merekam && !foto) { StartCoroutine(Foto()); e.Use(); }
            if (e.type != EventType.Repaint) return;
            if (rt != null) GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), rt, ScaleMode.ScaleToFit, false);
            if (Merekam) GUI.Label(new Rect(16, 12, 700, 30), "MEREKAM 4K  " + (jumlah / (float)fps).ToString("F1") + " detik   (F10 = berhenti)");
            else if (Time.realtimeSinceStartup < sampaiKapan) GUI.Label(new Rect(16, 12, 1200, 30), pesan);
        }

        void Tampil(string s) { pesan = s; sampaiKapan = Time.realtimeSinceStartup + 8f; Debug.Log("[Stunt Grafik] " + s); }

        static string Folder()
        {
            string d = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman");
            Directory.CreateDirectory(d);
            return d;
        }

        static string Nama(string akhir) { return Path.Combine(Folder(), "Stunt_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + akhir); }

        RenderTexture Pasang(Camera cam)
        {
            rt = new RenderTexture(lebar, tinggi, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            return rt;
        }

        void Lepas(Camera cam)
        {
            if (cam != null) cam.targetTexture = null;
            if (rt != null) { rt.Release(); Destroy(rt); rt = null; }
        }

        void Salin(Texture2D gambar)
        {
            RenderTexture lama = RenderTexture.active;
            RenderTexture.active = rt;
            gambar.ReadPixels(new Rect(0, 0, lebar, tinggi), 0, 0, false);
            gambar.Apply(false);
            RenderTexture.active = lama;
        }

        IEnumerator Foto()
        {
            foto = true;
            Camera cam = Camera.main;
            if (cam != null)
            {
                Pasang(cam);
                yield return null;
                yield return new WaitForEndOfFrame();
                Texture2D g = new Texture2D(lebar, tinggi, TextureFormat.RGB24, false);
                Salin(g);
                string f = Nama("_4K.png");
                File.WriteAllBytes(f, g.EncodeToPNG());
                Destroy(g);
                Lepas(cam);
                Tampil("Foto 4K tersimpan: " + f);
            }
            foto = false;
        }

        IEnumerator Rekam()
        {
#if UNITY_EDITOR
            Camera cam = Camera.main;
            if (Merekam || cam == null) { minta = false; yield break; }
            Merekam = true;
            jumlah = 0;
            string f = Nama("_4K.mp4");
            Pasang(cam);
            Texture2D g = new Texture2D(lebar, tinggi, TextureFormat.RGBA32, false);
            H264EncoderAttributes h = new H264EncoderAttributes { gopSize = fps, numConsecutiveBFrames = 2, profile = VideoEncodingProfile.H264High };
            VideoTrackEncoderAttributes v = new VideoTrackEncoderAttributes(h)
            {
                frameRate = new MediaRational(fps), width = lebar, height = tinggi, targetBitRate = bitrate
            };
            Time.captureFramerate = fps;
            yield return null;
            AudioTrackAttributes suara = new AudioTrackAttributes { sampleRate = new MediaRational(AudioSettings.outputSampleRate), channelCount = 2, language = "" };
            bool adaSuara = AudioSettings.speakerMode == AudioSpeakerMode.Stereo && AudioRenderer.Start();
            enc = adaSuara ? new MediaEncoder(f, v, suara) : new MediaEncoder(f, v);
            while (minta && enc != null)
            {
                yield return new WaitForEndOfFrame();
                if (enc == null) break;
                Salin(g);
                enc.AddFrame(g);
                if (adaSuara)
                {
                    int n = AudioRenderer.GetSampleCountForCaptureFrame();
                    using (NativeArray<float> sampel = new NativeArray<float>(n * 2, Allocator.Temp))
                    {
                        AudioRenderer.Render(sampel);
                        if (n > 0) enc.AddSamples(sampel);
                    }
                }
                jumlah++;
            }
            Tutup();
            Time.captureFramerate = 0;
            Destroy(g);
            Lepas(cam);
            Merekam = false;
            Tampil("Video 4K tersimpan: " + f);
#else
            yield break;
#endif
        }

        /// Menutup file video. Dipanggil juga saat Play dihentikan supaya videonya tidak rusak.
        void Tutup()
        {
#if UNITY_EDITOR
            if (enc != null) { AudioRenderer.Stop(); enc.Dispose(); enc = null; }
#endif
        }

        void OnDisable()
        {
            minta = false;
            Merekam = false;
            Tutup();
            Lepas(GetComponent<Camera>());
            Time.captureFramerate = 0;
        }
    }
}
