using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Menjalankan menu dari file Perintah.txt di folder project (satu nama menu per baris). Dipakai untuk tes otomatis.
[InitializeOnLoad]
static class Perintah
{
    static readonly string F = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Perintah.txt");
    static double lagi;
    static Perintah() { EditorApplication.update += Cek; }
    static void Cek()
    {
        if (EditorApplication.timeSinceStartup < lagi) return;
        lagi = EditorApplication.timeSinceStartup + 1.5;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(F)) return;
        string[] b = File.ReadAllLines(F);
        if (b.Length == 0 || b[0].Trim().Length == 0) return;
        File.WriteAllText(F, string.Join("\n", b, 1, b.Length - 1));
        lagi = EditorApplication.timeSinceStartup + 4;
        try { bool ok = EditorApplication.ExecuteMenuItem(b[0].Trim()); File.AppendAllText(F + ".log", DateTime.Now.ToString("HH:mm:ss ") + b[0].Trim() + " " + ok + "\n"); }
        catch (Exception e) { File.AppendAllText(F + ".log", b[0] + " GAGAL " + e + "\n"); }
    }
}
