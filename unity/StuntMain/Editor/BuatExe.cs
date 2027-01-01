using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace StuntMain.EditorTools
{
    /// Versi .exe: jauh lebih lancar daripada Play di editor karena tidak menanggung beban Unity Editor.
    public static class BuatExe
    {
        static string Dir { get { return Path.Combine(Directory.GetParent(Directory.GetParent(Application.dataPath).FullName).FullName, "Superhero Stunt EXE 5 Map"); } }
        static string Exe { get { return Path.Combine(Dir, "SuperheroStunt.exe"); } }

        [MenuItem("Stunt Main/4. Buat Versi EXE 60 FPS", false, 4)]
        public static void Buat()
        {
            string log = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Rekaman", "Tes", "build.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(log));
            File.WriteAllText(log, "mulai " + System.DateTime.Now + "\n");
            var ringan = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.RenderPipelineAsset>("Assets/StuntGrafik/Generated/Ringan_RPAsset.asset");
            QualitySettings.renderPipeline = ringan; UnityEngine.Rendering.GraphicsSettings.defaultRenderPipeline = ringan;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            BuildReport r = BuildPipeline.BuildPlayer(System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Where(EditorBuildSettings.scenes, x => x.enabled && File.Exists(x.path)), x => x.path)), Exe, BuildTarget.StandaloneWindows64, BuildOptions.CompressWithLz4);
            File.AppendAllText(log, r.summary.result + " | error " + r.summary.totalErrors + " | " + (r.summary.totalSize / 1048576) + " MB | " + r.summary.totalTime + "\n");
            foreach (BuildStep s in r.steps) foreach (BuildStepMessage m in s.messages) if (m.type == LogType.Error || m.type == LogType.Exception) File.AppendAllText(log, m.type + ": " + m.content + "\n");
        }

        [MenuItem("Stunt Main/Tes FPS EXE Semua Map", false, 43)]
        public static void TesMap() { Process.Start(new ProcessStartInfo(Exe, "-tesfps -semuamap") { WorkingDirectory = Dir, UseShellExecute = false }); }
        [MenuItem("Stunt Main/Tes FPS EXE", false, 42)]
        public static void Tes() { Process.Start(new ProcessStartInfo(Exe, "-tesfps") { WorkingDirectory = Dir, UseShellExecute = false }); }
    }
}
