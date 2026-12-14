using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using Debug = UnityEngine.Debug;

namespace PlanErfuellt.EditorTools
{
    /// <summary>
    /// Test-Build mit Messung auf einen Klick: baut das Spiel, startet es im Fenster mit -perflog -perfstart, lässt es
    /// MeasureSec laufen und schreibt die Durchschnittswerte ans Ende von Docs/Leistungsmessungen.md (Datum, Commit,
    /// Rechner). Der Editor bleibt währenddessen bedienbar. „Komplett neu“ leert den Build-Zwischenspeicher (nötig
    /// nach Änderungen am StaticMeshMerger, dauert aber wegen der Shader bis zu 40 Minuten).
    /// </summary>
    public static class PerfTestRun
    {
        /// <summary>Laufzeit des Spiels; die ersten WarmupBlocks Messblöcke (je 5 s, Laden und Einschwingen) zählen nicht.</summary>
        const int MeasureSec = 60;
        const int WarmupBlocks = 2;
        const int Width = 1920, Height = 1080;
        const string LogPath = "Temp/perf_player.log";
        const string ResultDoc = "Docs/Leistungsmessungen.md";
        public const string ResultPath = "Temp/perf_result.txt";

        static Process game;

        [MenuItem("Plan erfüllt/Test-Build: bauen und messen")]
        public static void Run() => Run(false);

        [MenuItem("Plan erfüllt/Test-Build: komplett neu bauen und messen (langsam)")]
        public static void RunClean() => Run(true);

        public static void Run(bool clean)
        {
            if (game != null && !game.HasExited)
            {
                Debug.LogWarning("[PerfTest] Läuft schon.");
                return;
            }
            File.Delete(ResultPath);
            var summary = WindowsBuild.Build(clean ? BuildOptions.CleanBuildCache : BuildOptions.None);
            if (summary.result != BuildResult.Succeeded)
            {
                File.WriteAllText(ResultPath, "Build fehlgeschlagen: " + summary.result);
                Debug.LogError("[PerfTest] Build fehlgeschlagen, keine Messung.");
                return;
            }
            File.Delete(LogPath);
            string exe = Path.GetFullPath($"{WindowsBuild.OutDir}/{WindowsBuild.ExeName}");
            string args = $"-screen-fullscreen 0 -screen-width {Width} -screen-height {Height} -perflog -perfstart " +
                          $"-perfquit {MeasureSec} -logFile \"{Path.GetFullPath(LogPath)}\"";
            game = Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false });
            EditorApplication.update += WaitForGame;
            Debug.Log($"[PerfTest] Spiel läuft {MeasureSec} s …");
        }

        static void WaitForGame()
        {
            if (game == null || !game.HasExited) return;
            EditorApplication.update -= WaitForGame;
            game = null;
            string line = Evaluate();
            File.WriteAllText(ResultPath, line);
            if (!File.Exists(ResultDoc))
                File.WriteAllText(ResultDoc, "# Leistungsmessungen\n\nAutomatisch von *Plan erfüllt > Test-Build: bauen und messen* " +
                    $"(Grafik wie eingestellt, {Width}×{Height} im Fenster, Schicht ohne Einführung mit Kuh, Mittelwerte ohne die ersten {WarmupBlocks * 5} s).\n\n" +
                    "| Datum | Commit | Rechner | FPS | Mittel ms | schlechtestes Bild ms | Hauptthread ms | Draw Calls | Schattenwerfer | Dreiecke |\n" +
                    "|---|---|---|---|---|---|---|---|---|---|\n");
            File.AppendAllText(ResultDoc, line + "\n");
            Debug.Log("[PerfTest] " + line);
        }

        /// <summary>Liest die [Perf]-Zeilen aus dem Spiel-Log und bildet eine Tabellenzeile.</summary>
        static string Evaluate()
        {
            if (!File.Exists(LogPath)) return "| Fehler: kein Spiel-Log |";
            var lines = File.ReadAllLines(LogPath);
            string device = lines.Select(l => Regex.Match(l, @"\[Perf\] Start: ([^,]+), [^,]+, ([^,]+?)\s*,")).Where(m => m.Success)
                .Select(m => m.Groups[1].Value + " / " + m.Groups[2].Value).FirstOrDefault() ?? "?";
            var rx = new Regex(@"\[Perf\] (\d+) FPS, Mittel ([\d,\.]+) ms, schlechtester ([\d,\.]+) ms, Hauptthread ([\d,\.]+) ms.*Draw Calls (\d+), SetPass \d+, Schattenwerfer (\d+), Dreiecke (\d+)");
            var blocks = lines.Select(l => rx.Match(l)).Where(m => m.Success).Skip(WarmupBlocks).ToList();
            if (blocks.Count == 0) return $"| {DateTime.Now:yyyy-MM-dd HH:mm} | {Commit()} | {device} | keine Messwerte |";
            double Avg(int g) => blocks.Average(m => Num(m.Groups[g].Value));
            double Max(int g) => blocks.Max(m => Num(m.Groups[g].Value));
            return $"| {DateTime.Now:yyyy-MM-dd HH:mm} | {Commit()} | {device} | {Avg(1):F0} | {Avg(2):F1} | {Max(3):F1} | {Avg(4):F1} | " +
                   $"{Avg(5):F0} | {Avg(6):F0} | {Avg(7) / 1e6:F2} Mio. |";
        }

        /// <summary>Zahlen aus dem Log: Komma oder Punkt als Dezimaltrenner.</summary>
        static double Num(string v) => double.Parse(v.Replace(',', '.'), CultureInfo.InvariantCulture);

        static string Commit()
        {
            try
            {
                var p = Process.Start(new ProcessStartInfo("git", "rev-parse --short HEAD") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                string hash = p.StandardOutput.ReadToEnd().Trim();
                p.WaitForExit();
                var d = Process.Start(new ProcessStartInfo("git", "status --porcelain --untracked-files=no") { RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true });
                bool dirty = d.StandardOutput.ReadToEnd().Trim().Length > 0;
                d.WaitForExit();
                return dirty ? hash + " (+ lokale Änderungen)" : hash;
            }
            catch (Exception)
            {
                return "?";
            }
        }
    }
}
