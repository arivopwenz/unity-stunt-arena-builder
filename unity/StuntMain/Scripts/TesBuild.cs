using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace StuntMain
{
    /// Hanya jalan kalau .exe dibuka dengan argumen -tesfps: main sendiri, catat FPS, lalu keluar.
    public class TesBuild : MonoBehaviour
    {
        readonly List<float> dt = new List<float>();
        Keyboard kb;
        string file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Mulai()
        {
            if (Application.isEditor || !Environment.GetCommandLineArgs().Contains("-tesfps")) return;
            new GameObject("TesBuild").AddComponent<TesBuild>();
        }

        void Update() { dt.Add(Time.unscaledDeltaTime); }
        void Tekan(params Key[] k) { InputSystem.QueueStateEvent(kb, new KeyboardState(k)); }
        void Tulis(string s) { File.AppendAllText(file, s + "\n"); }
        void Ukur(string n)
        {
            List<float> u = dt.Skip(1).OrderByDescending(x => x).ToList(); dt.Clear();
            int k = Mathf.Max(1, u.Count / 100);
            Penjaga60 p = Camera.main.GetComponent<Penjaga60>();
            Tulis(n + " | rata2 " + (1f / u.Average()).ToString("F1") + " | 1% terendah " + (1f / u.Take(k).Average()).ToString("F1") + " | terburuk " + (u[0] * 1000f).ToString("F0") + " ms | skala " + p.Skala.ToString("F2") + " | " + Screen.width + "x" + Screen.height);
        }

        IEnumerator SemuaMap()
        {
            DontDestroyOnLoad(gameObject); file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "TesMap.txt"); File.WriteAllText(file, SystemInfo.graphicsDeviceName + " " + DateTime.Now + "\n");
            Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; kb = InputSystem.AddDevice<Keyboard>("KeyboardTes");
            for (int m = 0; m < 5; m++)
            {
                if (m > 0) { Tekan(Key.M); yield return new WaitForSecondsRealtime(0.3f); Tekan(); yield return new WaitForSecondsRealtime(3f); }
                while (!Pemanasan.Selesai) yield return null; Tulis("== " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name + " siap pada detik " + Time.realtimeSinceStartup.ToString("F0")); yield return new WaitForSecondsRealtime(4f);
                GantiKarakter g = Camera.main.GetComponent<GantiKarakter>(); BarisanNPC bar = FindAnyObjectByType<BarisanNPC>(); Tulis("   pahlawan " + g.Pemain.name);
                Tekan(Key.E); yield return new WaitForSecondsRealtime(0.2f); Tekan(); float t = 0f; while (!g.Pemain.OnBike && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
                Tekan(Key.W); dt.Clear(); yield return new WaitForSecondsRealtime(15f); Ukur("   jalan"); Tulis("   sampai di " + g.Pemain.transform.position);
                Tekan(); g.KeStart(); if (!g.Pemain.OnBike) g.Pemain.NaikLangsung(); g.Pemain.bike.Pindah(new Vector3(0f, 92.05f, 284f), Quaternion.identity, Vector3.forward * 14f); Camera.main.GetComponent<KameraStunt>().Langsung();
                int jatuh = 0; dt.Clear(); for (t = 0f; t < 4f; t += Time.unscaledDeltaTime) { float z = g.Pemain.bike.transform.position.z; if (Mathf.Repeat(t, 1.1f) < 0.55f) Tekan(Key.W, Key.D); else Tekan(Key.W, Key.A); jatuh = Mathf.Max(jatuh, bar.Jatuh); yield return null; if (z > 372f) break; }
                Ukur("   tabrak Karakter2 zigzag"); Tulis("   NPC jatuh " + jatuh + ", masih di motor " + g.Pemain.OnBike); Tekan(); yield return new WaitForSecondsRealtime(1f);
            }
            Tulis("SELESAI"); Application.Quit();
        }

        IEnumerator Start()
        {
            if (Environment.GetCommandLineArgs().Contains("-semuamap")) { yield return SemuaMap(); yield break; }
            file = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "TesFPS.txt");
            File.WriteAllText(file, SystemInfo.graphicsDeviceName + " " + SystemInfo.graphicsDeviceType + " " + DateTime.Now + "\n");
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            kb = InputSystem.AddDevice<Keyboard>("KeyboardTes");
            GantiKarakter g = Camera.main.GetComponent<GantiKarakter>();
            KameraBebas b = Camera.main.GetComponent<KameraBebas>();
            while (!Pemanasan.Selesai) yield return null;
            Tulis("pemanasan selesai pada detik " + Time.realtimeSinceStartup.ToString("F1"));
            yield return new WaitForSecondsRealtime(4f);
            dt.Clear(); yield return new WaitForSecondsRealtime(10f); Ukur("berdiri di start");
            Tekan(Key.E); yield return new WaitForSecondsRealtime(0.2f); Tekan();
            float t = 0f; while (!g.Pemain.OnBike && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Tekan(Key.W); dt.Clear(); yield return new WaitForSecondsRealtime(20f); Ukur("naik motor 20 detik"); Tulis("   sampai di " + g.Pemain.bike.transform.position); 
            Tekan(Key.R); yield return new WaitForSecondsRealtime(0.2f); Tekan(Key.W); yield return new WaitForSecondsRealtime(0.3f);
            Tekan(Key.Comma, Key.W); yield return new WaitForSecondsRealtime(0.2f); Tekan(Key.W); dt.Clear(); yield return new WaitForSecondsRealtime(12f); Ukur("drone 12 detik");
            Tekan(Key.Comma); yield return new WaitForSecondsRealtime(0.2f); Tekan(); yield return new WaitForSecondsRealtime(3f);
            BarisanNPC bar = FindAnyObjectByType<BarisanNPC>();
            Vector3[] dari = { new Vector3(0f, 92.05f, 286f), new Vector3(-105f, 8.05f, 230f) }; string[] nm = { "tabrak 27 Karakter2 di Runway", "tabrak 27 Karakter2 di Dermaga" };
            for (int i = 0; i < 2; i++)
            {
                g.KeStart(); if (!g.Pemain.OnBike) g.Pemain.NaikLangsung();
                g.Pemain.bike.Pindah(dari[i], Quaternion.Euler(0f, i * 180f, 0f), Vector3.zero); Camera.main.GetComponent<KameraStunt>().Langsung();
                yield return new WaitForSecondsRealtime(3f);
                Tekan(Key.W); dt.Clear(); yield return new WaitForSecondsRealtime(3.4f); int jatuh = bar.Jatuh; Tekan(Key.S); yield return new WaitForSecondsRealtime(3f); jatuh = Mathf.Max(jatuh, bar.Jatuh); Tekan(); Ukur(nm[i]); Tulis("   NPC jatuh " + jatuh);
            }
            for (int i = 0; i < b.JumlahStage; i++) { b.KeStage(i); yield return new WaitForSecondsRealtime(1.2f); dt.Clear(); yield return new WaitForSecondsRealtime(2.5f); Ukur("kamera " + b.kameraStage.GetChild(i).name); }
            b.Keluar(); yield return new WaitForSecondsRealtime(1f);
            FilmPembuka f = Camera.main.GetComponent<FilmPembuka>(); f.Mulai(); dt.Clear(); int ke = 0; string nm2 = f.Nama;
            while (f.Aktif) { if (f.Ke != ke) { Ukur("film " + nm2); ke = f.Ke; nm2 = f.Nama; } yield return null; }
            Ukur("film " + nm2);
            Tulis("SELESAI");
            Application.Quit();
        }
    }
}
