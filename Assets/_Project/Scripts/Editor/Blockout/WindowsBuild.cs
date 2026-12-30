using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Windows-Build (Phase 12): Produktname, Vollbild 1920 × 1080, Szenen aus den Build-Einstellungen,
    /// Ausgabe nach Builds/Windows. Ergebnis zusätzlich in Temp/build_result.txt (für Läufe ohne Fenster).
    /// </summary>
    public static class WindowsBuild
    {
        public const string OutDir = "Builds/Windows";
        /// <summary>Entwicklungs-Build mit Konsole (F12) und Debug-Menü (F1), nur zum Testen.</summary>
        public const string TestOutDir = "Builds/Windows_Test";
        public const string ExeName = "PlanErfuellt.exe";
        public const string ResultPath = "Temp/build_result.txt";

        [MenuItem("Plan erfüllt/Windows-Build erstellen")]
        public static void Build() => Build(BuildOptions.None);

        [MenuItem("Plan erfüllt/Test-Build mit Konsole erstellen")]
        public static void BuildTest() => Build(BuildOptions.Development, TestOutDir);

        /// <summary>Baut das Spiel. CleanBuildCache baut alle Szenen neu (nötig nach Änderungen an Szenen-Nachbearbeitung wie dem StaticMeshMerger).</summary>
        public static BuildSummary Build(BuildOptions buildOptions, string outDir = OutDir)
        {
            PlayerSettings.productName = "Plan erfüllt";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.SetStaticBatchingForPlatform(BuildTarget.StandaloneWindows64, true);

            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = $"{outDir}/{ExeName}",
                target = BuildTarget.StandaloneWindows64,
                options = buildOptions
            };
            System.IO.File.Delete(ResultPath);
            var report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            string text = $"{s.result} · {s.totalSize / (1024f * 1024f):0.0} MB · {s.totalTime.TotalSeconds:0} s · Fehler {s.totalErrors} · Warnungen {s.totalWarnings} · {s.outputPath}";
            System.IO.File.WriteAllText(ResultPath, text);
            Debug.Log("Windows-Build: " + text);
            return s;
        }
    }
}
