using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace WarehouseHunt.EditorTools
{
    /// <summary>
    /// Blender ⇄ Unity bridge: runs the Blender asset pipeline (Assets/Art/Blender/Scripts/build_all.py)
    /// in background mode, then reimports textures/models and rebuilds materials and prefabs.
    /// </summary>
    public static class BlenderBridge
    {
        const string PrefKey = "WarehouseHunt.BlenderPath";

        public static string BlenderPath
        {
            get
            {
                var p = EditorPrefs.GetString(PrefKey, "");
                if (!string.IsNullOrEmpty(p) && File.Exists(p)) return p;
                p = Detect();
                if (!string.IsNullOrEmpty(p)) EditorPrefs.SetString(PrefKey, p);
                return p;
            }
            set => EditorPrefs.SetString(PrefKey, value);
        }

        static string Detect()
        {
            var roots = new[]
            {
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) + "/Blender Foundation",
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86) + "/Blender Foundation",
                "/Applications/Blender.app/Contents/MacOS",
                "/usr/bin", "/snap/bin"
            };
            foreach (var r in roots)
            {
                if (!Directory.Exists(r)) continue;
                var exe = Directory.GetFiles(r, Application.platform == RuntimePlatform.WindowsEditor ? "blender.exe" : "blender", SearchOption.AllDirectories)
                    .OrderByDescending(f => f).FirstOrDefault();
                if (exe != null) return exe.Replace('\\', '/');
            }
            return null;
        }

        [MenuItem("Warehouse Hunt/Blender/Set Blender Path...", priority = 40)]
        static void SetPath()
        {
            var p = EditorUtility.OpenFilePanel("Blender executable", Path.GetDirectoryName(BlenderPath ?? ""), Application.platform == RuntimePlatform.WindowsEditor ? "exe" : "");
            if (!string.IsNullOrEmpty(p)) BlenderPath = p;
        }

        [MenuItem("Warehouse Hunt/Blender/Open Blender Source Folder", priority = 41)]
        static void OpenSources() => EditorUtility.RevealInFinder(Path.GetFullPath("Assets/Art/Blender/Sources~"));

        [MenuItem("Warehouse Hunt/Pipeline/1 - Run Blender (Textures + Models)", priority = 21)]
        public static void RunAll() => Run("");

        [MenuItem("Warehouse Hunt/Blender/Rebuild Models Only", priority = 42)]
        public static void RunModels() => Run("--models");

        [MenuItem("Warehouse Hunt/Blender/Rebuild Textures Only", priority = 43)]
        public static void RunTextures() => Run("--textures");

        /// <summary>Runs Blender synchronously; returns true on success.</summary>
        public static bool Run(string args)
        {
            var blender = BlenderPath;
            if (string.IsNullOrEmpty(blender))
            {
                EditorUtility.DisplayDialog("Warehouse Hunt", "Blender wurde nicht gefunden. Bitte über 'Warehouse Hunt > Blender > Set Blender Path...' festlegen.", "OK");
                return false;
            }
            string script = Path.GetFullPath(Path.Combine(WHPaths.BlenderScripts, "build_all.py"));
            var psi = new ProcessStartInfo
            {
                FileName = blender,
                Arguments = $"-b --factory-startup --python \"{script}\" -- {args}",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            var sw = Stopwatch.StartNew();
            try
            {
                EditorUtility.DisplayProgressBar("Warehouse Hunt", "Blender baut Texturen und Modelle …", 0.3f);
                using var proc = Process.Start(psi);
                string output = proc.StandardOutput.ReadToEnd();
                string err = proc.StandardError.ReadToEnd();
                proc.WaitForExit();
                File.WriteAllText(Path.GetFullPath("Logs/BlenderPipeline.log"), output + "\n" + err);
                if (proc.ExitCode != 0 || !output.Contains("WAREHOUSE HUNT PIPELINE DONE"))
                {
                    Debug.LogError($"[Warehouse Hunt] Blender pipeline failed (exit {proc.ExitCode}). See Logs/BlenderPipeline.log\n{err}\n{Tail(output, 40)}");
                    return false;
                }
                Debug.Log($"[Warehouse Hunt] Blender pipeline finished in {sw.Elapsed.TotalSeconds:0.0}s\n{Tail(output, 6)}");
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return true;
        }

        static string Tail(string s, int lines)
        {
            var l = s.Split('\n');
            return string.Join("\n", l.Skip(Math.Max(0, l.Length - lines)));
        }
    }
}
