using System;
using System.IO;
using UnityEditor;
using UnityEngine;

/// Contoh pemasang bertahap yang tahan domain reload. Taruh di Assets/Editor,
/// lalu buat file Pasang_Langkah.txt berisi 0 di folder utama project.
[InitializeOnLoad]
static class PasangAsset
{
    static readonly string Proj = Directory.GetParent(Application.dataPath).FullName;
    static readonly string StepFile = Path.Combine(Proj, "Pasang_Langkah.txt");
    static readonly string LogFile = Path.Combine(Proj, "Pasang_Log.txt");
    static double idleSince = -1;

    // satu langkah per baris: "paket:<path .unitypackage>" atau "menu:<path menu>"
    static readonly string[] Langkah =
    {
        "menu:Stunt Arena/1. Bangun Scene Arena",
        "menu:Stunt Arena/2. Set Kualitas Bayangan (500 m)",
    };

    static PasangAsset()
    {
        if (!File.Exists(StepFile)) return;
        Application.logMessageReceived += OnLog;
        EditorApplication.update += Tick;
    }

    static void OnLog(string msg, string stack, LogType type)
    {
        if (type == LogType.Log) return;
        Write(type + ": " + msg.Split('\n')[0]);
    }

    static void Write(string s)
    {
        try { File.AppendAllText(LogFile, DateTime.Now.ToString("HH:mm:ss ") + s + "\n"); } catch (IOException) { }
    }

    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) { idleSince = -1; return; }
        if (idleSince < 0) { idleSince = EditorApplication.timeSinceStartup; return; }
        if (EditorApplication.timeSinceStartup - idleSince < 6) return;
        idleSince = -1;
        int n;
        if (!File.Exists(StepFile) || !int.TryParse(File.ReadAllText(StepFile).Trim(), out n) || n >= Langkah.Length) { EditorApplication.update -= Tick; return; }
        File.WriteAllText(StepFile, (n + 1).ToString()); // dinaikkan dulu supaya crash tidak berulang terus
        string isi = Langkah[n].Substring(Langkah[n].IndexOf(':') + 1);
        Write("== langkah " + n + " " + isi);
        try
        {
            if (Langkah[n].StartsWith("paket:")) AssetDatabase.ImportPackage(isi, false);
            else Write("menu -> " + EditorApplication.ExecuteMenuItem(isi));
        }
        catch (Exception e) { Write("GAGAL: " + e); }
        Write("-- selesai langkah " + n);
    }
}
