// Warehouse Hunt – Editor Command Bridge
// Lets external tools (build scripts, CI, AI assistants) drive the open Unity Editor
// by dropping small command files into <Project>/Temp/Automation/inbox.
//
// Command file format (one command per line):
//   refresh                       -> AssetDatabase.Refresh()
//   menu:Warehouse Hunt/Generate  -> EditorApplication.ExecuteMenuItem
//   exec:Namespace.Type.Method    -> invoke a public static parameterless method
// The result (including all log messages produced while executing) is written to
// <Project>/Temp/Automation/outbox/<same file name>.log
// Compiler messages are written to <Project>/Temp/Automation/compile.log
//
// This assembly has no dependencies so it keeps working when game code fails to compile.
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

namespace WarehouseHunt.Automation
{
    [InitializeOnLoad]
    public static class EditorCommandBridge
    {
        static readonly string Root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Temp", "Automation"));
        static readonly string Inbox = Path.Combine(Root, "inbox");
        static readonly string Outbox = Path.Combine(Root, "outbox");
        static double _nextPoll;
        static bool _busy;

        static EditorCommandBridge()
        {
            Directory.CreateDirectory(Inbox);
            Directory.CreateDirectory(Outbox);
            EditorApplication.update += Poll;
            CompilationPipeline.compilationStarted += _ => File.WriteAllText(Path.Combine(Root, "compile.log"), "compiling...\n");
            CompilationPipeline.assemblyCompilationFinished += OnAssemblyCompiled;
            File.WriteAllText(Path.Combine(Root, "heartbeat.txt"), DateTime.Now.ToString("O") + " domain reloaded");
        }

        static void OnAssemblyCompiled(string assembly, CompilerMessage[] messages)
        {
            var sb = new StringBuilder();
            foreach (var m in messages)
            {
                if (m.type == CompilerMessageType.Error || m.type == CompilerMessageType.Warning)
                    sb.AppendLine($"{m.type}: {m.file}({m.line},{m.column}): {m.message}");
            }
            File.AppendAllText(Path.Combine(Root, "compile.log"), $"[{Path.GetFileName(assembly)}] {messages.Count(x => x.type == CompilerMessageType.Error)} errors\n{sb}");
        }

        static void Poll()
        {
            if (_busy || EditorApplication.timeSinceStartup < _nextPoll) return;
            _nextPoll = EditorApplication.timeSinceStartup + 0.5;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

            string[] files;
            try { files = Directory.GetFiles(Inbox, "*.cmd").OrderBy(f => f).ToArray(); }
            catch { return; }
            if (files.Length == 0) return;

            _busy = true;
            try
            {
                foreach (var file in files)
                {
                    string[] lines;
                    try { lines = File.ReadAllLines(file); File.Delete(file); }
                    catch { continue; }
                    Execute(Path.GetFileNameWithoutExtension(file), lines);
                }
            }
            finally { _busy = false; }
        }

        static void Execute(string id, string[] lines)
        {
            var log = new StringBuilder();
            Application.LogCallback cb = (msg, stack, type) =>
            {
                log.AppendLine($"[{type}] {msg}");
                if (type == LogType.Exception || type == LogType.Error) log.AppendLine(stack);
            };
            Application.logMessageReceived += cb;
            var started = DateTime.Now;
            try
            {
                foreach (var raw in lines)
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    log.AppendLine("> " + line);
                    try
                    {
                        if (line == "refresh")
                        {
                            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                        }
                        else if (line.StartsWith("menu:"))
                        {
                            bool ok = EditorApplication.ExecuteMenuItem(line.Substring(5));
                            log.AppendLine(ok ? "menu ok" : "menu NOT FOUND");
                        }
                        else if (line.StartsWith("exec:"))
                        {
                            var full = line.Substring(5);
                            int dot = full.LastIndexOf('.');
                            var typeName = full.Substring(0, dot);
                            var method = full.Substring(dot + 1);
                            var type = AppDomain.CurrentDomain.GetAssemblies()
                                .Select(a => a.GetType(typeName, false)).FirstOrDefault(t => t != null);
                            if (type == null) { log.AppendLine("type NOT FOUND: " + typeName); continue; }
                            var mi = type.GetMethod(method, System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                            if (mi == null) { log.AppendLine("method NOT FOUND: " + method); continue; }
                            var result = mi.Invoke(null, null);
                            if (result != null) log.AppendLine("result: " + result);
                        }
                        else log.AppendLine("unknown command");
                    }
                    catch (Exception e)
                    {
                        log.AppendLine("EXCEPTION: " + (e.InnerException ?? e));
                    }
                }
            }
            finally
            {
                Application.logMessageReceived -= cb;
                log.AppendLine($"done in {(DateTime.Now - started).TotalSeconds:0.0}s");
                File.WriteAllText(Path.Combine(Outbox, id + ".log"), log.ToString());
            }
        }
    }
}
