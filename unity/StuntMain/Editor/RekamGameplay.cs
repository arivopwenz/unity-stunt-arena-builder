using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StuntMain
{
    /// Merekam permainan lengkap semua karakter secara otomatis. Pengaturan: Rekaman/Gameplay/atur.txt
    [InitializeOnLoad]
    static class RekamGameplay
    {
        /// Tiap map punya folder rekamannya sendiri, scene asli memakai Rekaman/Gameplay
        static string Dir { get { string n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name; return Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman", n.StartsWith("Map") ? n : "Gameplay"); } }
        const string Kunci = "StuntMain.RekamGameplay";
        static Sutradara s; static bool latarLama; static InputSettings.BackgroundBehavior bgLama;
        static readonly List<InputDevice> mati = new List<InputDevice>();
#if UNITY_EDITOR_WIN
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint f);
        static void Bangun(bool ya) { SetThreadExecutionState(ya ? 0x80000001u : 0x80000000u); }
#else
        static void Bangun(bool ya) { }
#endif
        static RekamGameplay() { EditorApplication.playModeStateChanged += Status; }

        [MenuItem("Stunt Main/8. Rekam Gameplay Lengkap Otomatis", false, 8)]
        static void Jalankan()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Directory.CreateDirectory(Dir); SessionState.SetBool(Kunci, true); EditorApplication.EnterPlaymode();
        }

        [MenuItem("Stunt Main/9. Lanjutkan Rekaman (satu bagian berikutnya)", false, 9)]
        static void Lanjut() { if (Berikut() >= 0) { SessionState.SetBool(Kunci + ".satu", true); Jalankan(); } }
        /// Bagian pertama yang belum selesai direkam, -1 kalau sudah semua
        static int Berikut() { for (int i = 0; i <= 11; i++) if (!File.Exists(Path.Combine(Dir, "selesai_" + i.ToString("00") + ".txt"))) return i; return -1; }

        [MenuItem("Stunt Main/Buka Ulang Unity (membersihkan memori)", false, 60)]
        static void BukaUlang() { EditorApplication.OpenProject(Directory.GetParent(Application.dataPath).FullName); }

        static void Status(PlayModeStateChange p)
        {
            if (!SessionState.GetBool(Kunci, false)) return;
            if (p == PlayModeStateChange.EnteredPlayMode)
            {
                latarLama = Application.runInBackground; Application.runInBackground = true;
                bgLama = InputSystem.settings.backgroundBehavior; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                // papan ketik dan mouse sungguhan tidak ikut mengendalikan permainan selama merekam
                mati.Clear(); foreach (InputDevice d in InputSystem.devices) if (d.enabled && (d is Keyboard || d is Pointer || d is Gamepad)) { mati.Add(d); }
                foreach (InputDevice d in mati) InputSystem.DisableDevice(d);
                s = new GameObject("Sutradara").AddComponent<Sutradara>(); s.folder = Dir;
                string f = Path.Combine(Dir, "atur.txt");
                if (File.Exists(f)) foreach (string b in File.ReadAllLines(f))
                {
                    string[] a = b.Split('='); if (a.Length != 2) continue; string k = a[0].Trim(), v = a[1].Trim();
                    if (k == "lebar") s.lebar = int.Parse(v); else if (k == "tinggi") s.tinggi = int.Parse(v); else if (k == "fps") s.fps = int.Parse(v); else if (k == "bitrate") s.bitrate = int.Parse(v);
                    else if (k == "skala") s.skala = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture);
                    else if (k == "dekatDari") s.dekatDari = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); else if (k == "dekatSampai") s.dekatSampai = float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); else if (k == "dekatTiap") s.dekatTiap = int.Parse(v);
                    else if (k == "video") s.video = v == "1"; else if (k == "foto") s.foto = v == "1"; else if (k == "segmen") s.segmen = v;
                }
                if (SessionState.GetBool(Kunci + ".satu", false)) { s.segmen = Berikut().ToString(); SessionState.SetBool(Kunci + ".satu", false); }
                Application.logMessageReceived += Log; EditorApplication.update += Cek; Bangun(true); s.Mulai();
            }
            else if (p == PlayModeStateChange.ExitingPlayMode)
            {
                SessionState.SetBool(Kunci, false); EditorApplication.update -= Cek; Application.logMessageReceived -= Log; Bangun(false);
                foreach (InputDevice d in mati) if (d != null && d.added) InputSystem.EnableDevice(d); mati.Clear();
                InputSystem.settings.backgroundBehavior = bgLama; Application.runInBackground = latarLama;
            }
        }
        static int galat;
        static void Log(string m, string st, LogType t) { if (t == LogType.Log || t == LogType.Warning || s == null || galat++ > 60) return; s.Tulis(t + ": " + m + " @ " + st.Split('\n')[0]); }
        static void Cek() { if (s != null && s.Selesai) EditorApplication.ExitPlaymode(); }
    }
}
