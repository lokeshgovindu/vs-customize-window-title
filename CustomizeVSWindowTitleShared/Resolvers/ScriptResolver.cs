using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Task = System.Threading.Tasks.Task;

namespace ErwinMayerLabs.RenameVSWindowTitle.Resolvers {
    /// <summary>
    /// Resolves [script:Name] and [script:Name:Args] by running a user-provided script and using its
    /// standard output as the tag value.
    /// </summary>
    /// <remarks>
    /// Scripts are managed from the Scripts options page and live in a folder owned by the extension; a second,
    /// optional folder can be configured in the global settings for scripts kept alongside a repository. A tag
    /// can only ever name a script, never supply a command: patterns may come from a solution-side .rn.xml file
    /// that is often checked into source control, so naming is the boundary that keeps such a file harmless.
    /// </remarks>
    public class ScriptResolver : ITagResolver {
        private const string tagName = "script";

        private static readonly Regex ScriptRegex = new Regex(@"^" + tagName + @":(?<name>[^:]+)(?::(?<args>.*))?$", RegexOptions.Compiled);

        /// <summary>
        /// The two generic forms, plus one entry per stored script so that a user's own scripts appear on the
        /// Supported tags page and in the pattern editor's insert-tag menu.
        /// </summary>
        public IEnumerable<string> TagNames {
            get {
                var names = new List<string> { tagName + ":Name", tagName + ":Name:Args" };
                try {
                    names.AddRange(ScriptStore.GetTagNames());
                }
                catch {
                    // Scripts folder unreadable: fall back to the generic entries only.
                }
                return names.Distinct(StringComparer.OrdinalIgnoreCase);
            }
        }

        public bool TryResolve(string tag, AvailableInfo info, out string s) {
            s = null;
            var m = ScriptRegex.Match(tag);
            if (!m.Success) return false;
            var args = m.Groups["args"].Success ? m.Groups["args"].Value : string.Empty;
            s = ScriptRunner.Resolve(name: m.Groups["name"].Value, args: args, info: info) ?? string.Empty;
            return true;
        }
    }

    /// <summary>Outcome of a single script run, as reported to the Scripts options page.</summary>
    internal class ScriptRunResult {
        public string ScriptFp;
        /// <summary>Formatted tag value, or null when the run produced nothing usable.</summary>
        public string Value;
        public int ExitCode;
        public long ElapsedMs;
        public bool TimedOut;
        /// <summary>Why the run could not happen or failed, for display; null on success.</summary>
        public string Error;
    }

    /// <summary>
    /// Runs the scripts backing the [script:...] tags, off the title update thread, and caches their output.
    /// </summary>
    /// <remarks>
    /// The title is recomputed on every IDE event as well as on the rewrite timer, so a script must never be
    /// waited for: Resolve returns the last known output (empty until the first run completes) and refreshes it
    /// in the background when it gets older than the cache period. A new value therefore shows up on the next
    /// title update, which normally happens within a few milliseconds of the script finishing.
    /// </remarks>
    internal static class ScriptRunner {
        /// <summary>Longest output kept, to prevent a misbehaving script from filling the window title.</summary>
        private const int MaxOutputLength = 260;

        /// <summary>Script names are file names inside a scripts folder: no paths, no traversal.</summary>
        private static readonly Regex ValidScriptNameRegex = new Regex(@"^[A-Za-z0-9._ -]+$", RegexOptions.Compiled);

        private class CacheEntry {
            public string Value = string.Empty;
            public DateTime LastRunUtc = DateTime.MinValue;
            public bool IsRunning;
        }

        private static readonly Dictionary<string, CacheEntry> Cache = new Dictionary<string, CacheEntry>(StringComparer.OrdinalIgnoreCase);

        public static string Resolve(string name, string args, AvailableInfo info) {
            var run = Prepare(name: name, args: args, info: info);
            if (run == null) {
                return string.Empty;
            }

            lock (Cache) {
                if (!Cache.TryGetValue(run.Key, out var entry)) {
                    entry = new CacheEntry();
                    Cache[run.Key] = entry;
                }
                if (!entry.IsRunning && (DateTime.UtcNow - entry.LastRunUtc).TotalMilliseconds >= run.CacheMsPeriod) {
                    entry.IsRunning = true;
                    Task.Run(() => Refresh(entry, run));
                }
                return entry.Value;
            }
        }

        /// <summary>
        /// Runs a script synchronously and reports the details, for the Test button on the Scripts page. The
        /// cache is bypassed and left untouched, so testing never masks what the title is actually showing.
        /// </summary>
        public static ScriptRunResult Test(string name, string args, AvailableInfo info) {
            var run = Prepare(name: name, args: args, info: info);
            if (run == null) {
                return new ScriptRunResult { Error = "No script named '" + name + "' was found." };
            }
            try {
                return ExecuteCore(run);
            }
            catch (Exception ex) {
                return new ScriptRunResult { ScriptFp = run.ScriptFp, Error = ex.Message };
            }
        }

        /// <summary>Drops cached output so the next title update re-runs the script (used after an edit).</summary>
        public static void Invalidate() {
            lock (Cache) {
                Cache.Clear();
            }
        }

        /// <summary>Everything needed to run one script: resolved once, then reused by the cache and the runner.</summary>
        private class RunSpec {
            public string ScriptFp;
            public string Args;
            public string WorkingDirectory;
            public Dictionary<string, string> Environment;
            public int TimeoutMs;
            public int CacheMsPeriod;
            public string Key;
        }

        private static RunSpec Prepare(string name, string args, AvailableInfo info) {
            var globalSettings = info?.GlobalSettings;
            var directory = ScriptStore.ManagedDirectory;
            var scriptFp = ResolveScriptFilePath(directory, (name ?? string.Empty).Trim());
            if (scriptFp == null) {
                WriteDebugOutput("[script:" + name + "] ignored: no matching script in " + directory + ".");
                return null;
            }
            var workingDirectory = GetWorkingDirectory(info, Path.GetDirectoryName(scriptFp));
            return new RunSpec {
                ScriptFp = scriptFp,
                Args = args ?? string.Empty,
                WorkingDirectory = workingDirectory,
                Environment = GetEnvironment(info, args ?? string.Empty),
                TimeoutMs = Math.Max(1, globalSettings?.ScriptTimeoutMs ?? CustomizeVSWindowTitle.DefaultScriptTimeoutMs),
                CacheMsPeriod = Math.Max(0, globalSettings?.ScriptCacheMsPeriod ?? CustomizeVSWindowTitle.DefaultScriptCacheMsPeriod),
                Key = scriptFp + "|" + args + "|" + workingDirectory
            };
        }

        private static void Refresh(CacheEntry entry, RunSpec run) {
            string value = null;
            try {
                var result = ExecuteCore(run);
                value = result.Value;
                if (result.TimedOut) {
                    WriteDebugOutput("Script " + run.ScriptFp + " did not complete within " + run.TimeoutMs.ToString(CultureInfo.InvariantCulture) + "ms and was killed.");
                }
                else if (result.ExitCode != 0) {
                    WriteDebugOutput("Script " + run.ScriptFp + " exited with code " + result.ExitCode.ToString(CultureInfo.InvariantCulture) + ".");
                }
            }
            catch (Exception ex) {
                WriteDebugOutput("Script " + run.ScriptFp + " failed: " + ex);
            }
            finally {
                // Always reset IsRunning, otherwise a single unexpected failure would stop the tag from ever
                // being refreshed again.
                lock (Cache) {
                    // A null value means the run did not produce usable output (timeout, failure): keep the
                    // previous one rather than blanking the title, but still record the attempt so we do not
                    // retry immediately.
                    if (value != null) {
                        entry.Value = value;
                    }
                    entry.LastRunUtc = DateTime.UtcNow;
                    entry.IsRunning = false;
                }
            }
        }

        /// <summary>
        /// Returns the full path of the script named by the tag, or null if the name is not a plain file name or
        /// no matching file exists directly inside the scripts folder.
        /// </summary>
        private static string ResolveScriptFilePath(string directory, string name) {
            if (string.IsNullOrEmpty(name) || name.Contains("..") || !ValidScriptNameRegex.IsMatch(name)) {
                return null;
            }
            try {
                if (!string.IsNullOrEmpty(Path.GetExtension(name))) {
                    var fp = Path.Combine(directory, name);
                    return File.Exists(fp) ? fp : null;
                }
                foreach (var extension in ScriptStore.KnownExtensions) {
                    var fp = Path.Combine(directory, name + extension);
                    if (File.Exists(fp)) {
                        return fp;
                    }
                }
            }
            catch {
                // Invalid folder or name: treated as not found.
            }
            return null;
        }

        private static ScriptRunResult ExecuteCore(RunSpec run) {
            GetCommand(scriptFp: run.ScriptFp, args: run.Args, fileName: out var fileName, arguments: out var arguments);
            var startInfo = new ProcessStartInfo {
                FileName = fileName,
                Arguments = arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                CreateNoWindow = true,
                WorkingDirectory = run.WorkingDirectory
            };
            foreach (var variable in run.Environment) {
                startInfo.EnvironmentVariables[variable.Key] = variable.Value ?? string.Empty;
            }
            var result = new ScriptRunResult { ScriptFp = run.ScriptFp };
            var output = new StringBuilder();
            var error = new StringBuilder();
            var stopwatch = Stopwatch.StartNew();
            using (var pProcess = new Process { StartInfo = startInfo }) {
                pProcess.OutputDataReceived += (sender, e) => {
                    if (e.Data == null) return;
                    lock (output) {
                        output.AppendLine(e.Data);
                    }
                };
                // Standard error is redirected and drained so that a chatty script cannot block on a full pipe.
                pProcess.ErrorDataReceived += (sender, e) => {
                    if (e.Data == null) return;
                    lock (error) {
                        if (error.Length < 1000) {
                            error.AppendLine(e.Data);
                        }
                    }
                };
                pProcess.Start();
                pProcess.BeginOutputReadLine();
                pProcess.BeginErrorReadLine();
                if (!pProcess.WaitForExit(run.TimeoutMs)) {
                    try {
                        pProcess.Kill();
                    }
                    catch {
                        // Already gone.
                    }
                    stopwatch.Stop();
                    result.TimedOut = true;
                    result.ElapsedMs = stopwatch.ElapsedMilliseconds;
                    result.Error = "Timed out after " + run.TimeoutMs.ToString(CultureInfo.InvariantCulture) + "ms and was killed.";
                    return result;
                }
                pProcess.WaitForExit(); // Ensures the asynchronous output callbacks have all been delivered.
                stopwatch.Stop();
                result.ExitCode = pProcess.ExitCode;
            }
            result.ElapsedMs = stopwatch.ElapsedMilliseconds;
            lock (output) {
                result.Value = FormatOutput(output.ToString());
            }
            if (result.ExitCode != 0) {
                lock (error) {
                    var text = error.ToString().Trim();
                    result.Error = "Exit code " + result.ExitCode.ToString(CultureInfo.InvariantCulture) +
                                   (text.Length > 0 ? ": " + text : ".");
                }
            }
            return result;
        }

        /// <summary>
        /// Maps a script to the executable and arguments needed to run it.
        /// </summary>
        /// <remarks>
        /// Capturing a script's output requires UseShellExecute = false, which cannot launch a non-executable
        /// file, so every script type needs its interpreter named explicitly. The Windows file association is
        /// no help here: for .py or .sh it usually points at whichever editor the user opened the file with.
        /// </remarks>
        private static void GetCommand(string scriptFp, string args, out string fileName, out string arguments) {
            var suffix = string.IsNullOrEmpty(args) ? string.Empty : " " + args;
            switch (Path.GetExtension(scriptFp).ToLowerInvariant()) {
                case ".ps1":
                    fileName = "powershell.exe";
                    arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + scriptFp + "\"" + suffix;
                    return;
                case ".py":
                    // py.exe, the launcher installed with Python on Windows, picks the right interpreter itself.
                    fileName = FindInterpreter("py.exe", "python.exe") ?? "py.exe";
                    arguments = "\"" + scriptFp + "\"" + suffix;
                    return;
                case ".sh":
                    fileName = FindInterpreter("bash.exe") ?? GitBashFp ?? "bash.exe";
                    arguments = "\"" + scriptFp + "\"" + suffix;
                    return;
                case ".exe":
                case ".com":
                    fileName = scriptFp;
                    arguments = args ?? string.Empty;
                    return;
                default:
                    // .cmd and .bat, plus anything else cmd.exe can run.
                    fileName = "cmd.exe";
                    arguments = "/c \"\"" + scriptFp + "\"" + suffix + "\"";
                    return;
            }
        }

        private static readonly Dictionary<string, string> InterpreterCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Returns the full path of the first of <paramref name="executableNames"/> found on the Windows PATH,
        /// or null. Resolving it here rather than relying on the PATH at launch time keeps the failure
        /// diagnosable: a missing interpreter is reported instead of surfacing as an opaque launch error.
        /// </summary>
        private static string FindInterpreter(params string[] executableNames) {
            foreach (var executableName in executableNames) {
                lock (InterpreterCache) {
                    if (InterpreterCache.TryGetValue(executableName, out var cached)) {
                        if (cached != null) return cached;
                        continue;
                    }
                }
                string found = null;
                try {
                    var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
                    foreach (var dp in paths) {
                        if (string.IsNullOrWhiteSpace(dp)) continue;
                        try {
                            var fp = Path.Combine(dp.Trim(), executableName);
                            if (File.Exists(fp)) {
                                found = fp;
                                break;
                            }
                        }
                        catch {
                            // Malformed PATH entry.
                        }
                    }
                }
                catch {
                    // Fall through: treated as not found.
                }
                lock (InterpreterCache) {
                    InterpreterCache[executableName] = found;
                }
                if (found != null) return found;
            }
            return null;
        }

        /// <summary>Git for Windows ships bash but usually keeps it off the PATH.</summary>
        private static string GitBashFp {
            get {
                foreach (var fp in new[] {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Git\bin\bash.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Git\bin\bash.exe")
                }) {
                    try {
                        if (File.Exists(fp)) return fp;
                    }
                    catch {
                        // Ignore and try the next candidate.
                    }
                }
                return null;
            }
        }

        /// <summary>
        /// A window title is a single line: keep the first non-empty line of output and cap its length.
        /// </summary>
        private static string FormatOutput(string output) {
            if (string.IsNullOrEmpty(output)) return string.Empty;
            foreach (var line in output.Split('\n')) {
                var trimmedLine = line.Trim();
                if (trimmedLine.Length == 0) continue;
                return trimmedLine.Length > MaxOutputLength ? trimmedLine.Substring(0, MaxOutputLength) : trimmedLine;
            }
            return string.Empty;
        }

        /// <summary>
        /// Runs the script where the code is: the solution folder if one is open, else the active document's
        /// folder, else the folder the script itself lives in.
        /// </summary>
        private static string GetWorkingDirectory(AvailableInfo info, string scriptDirectory) {
            try {
                var solutionFullName = info?.Cfg?.SolutionFilePath;
                if (!string.IsNullOrEmpty(solutionFullName)) {
                    return SolutionNameResolver.IsOpenFolderSolution(solutionFullName)
                               ? solutionFullName
                               : Path.GetDirectoryName(solutionFullName);
                }
                if (!string.IsNullOrEmpty(info?.DocumentPath)) {
                    return Path.GetDirectoryName(info.DocumentPath);
                }
            }
            catch {
                // Fall back to the script's own folder.
            }
            return scriptDirectory;
        }

        /// <summary>
        /// Context passed to the script as environment variables, so a script can produce a value that depends
        /// on what is currently open without having to be told through its arguments.
        /// </summary>
        private static Dictionary<string, string> GetEnvironment(AvailableInfo info, string args) {
            // The IDE lookups go through the DTE, which is not available before the package finishes loading;
            // a script should still run in that window, just without those two values.
            var vsProcessId = string.Empty;
            var vsMajorVersionYear = string.Empty;
            try {
                vsProcessId = VsProcessIdResolver.VsProcessId.Value.ToString(CultureInfo.InvariantCulture);
                vsMajorVersionYear = IdeHelper.VsMajorVersionYear.ToString(CultureInfo.InvariantCulture);
            }
            catch {
                // Leave them empty.
            }
            return new Dictionary<string, string> {
                { "CVSWT_SCRIPT_ARGS", args },
                { "CVSWT_SOLUTION_PATH", info?.Cfg?.SolutionFilePath },
                { "CVSWT_SOLUTION_NAME", info?.Cfg?.SolutionName },
                { "CVSWT_SOLUTION_FILE_NAME", info?.Cfg?.SolutionFileName },
                { "CVSWT_DOCUMENT_PATH", info?.DocumentPath },
                { "CVSWT_DOCUMENT_NAME", info?.DocumentName },
                { "CVSWT_WINDOW_NAME", info?.WindowName },
                { "CVSWT_IDE_NAME", info?.IdeName },
                { "CVSWT_VS_PROCESS_ID", vsProcessId },
                { "CVSWT_VS_MAJOR_VERSION_YEAR", vsMajorVersionYear }
            };
        }

        private static void WriteDebugOutput(string message) {
            try {
                if (CustomizeVSWindowTitle.CurrentPackage.UiSettings.EnableDebugMode) {
                    CustomizeVSWindowTitle.WriteOutput(message);
                }
            }
            catch {
                // ignored
            }
        }
    }
}
