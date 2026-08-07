using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace ErwinMayerLabs.RenameVSWindowTitle {
    /// <summary>
    /// The scripts backing the [script:Name] tags, stored in a folder owned by the extension so that the user
    /// never has to pick a path.
    /// </summary>
    /// <remarks>
    /// The folder deliberately lives outside the extension's installation directory: Visual Studio replaces
    /// that directory on every update and removes it on uninstall, which would take the user's scripts with it.
    /// </remarks>
    internal static class ScriptStore {
        /// <summary>Script types that can be created from the Scripts options page.</summary>
        public class ScriptLanguage {
            public string DisplayName { get; }
            public string Extension { get; }
            public string Template { get; }

            public ScriptLanguage(string displayName, string extension, string template) {
                this.DisplayName = displayName;
                this.Extension = extension;
                this.Template = template;
            }

            public override string ToString() {
                return this.DisplayName;
            }
        }

        private const string ContextComment = "the current context is passed in CVSWT_* environment variables:\r\n" +
                                              "CVSWT_SOLUTION_PATH, CVSWT_SOLUTION_NAME, CVSWT_SOLUTION_FILE_NAME, CVSWT_DOCUMENT_PATH,\r\n" +
                                              "CVSWT_DOCUMENT_NAME, CVSWT_WINDOW_NAME, CVSWT_IDE_NAME, CVSWT_VS_PROCESS_ID,\r\n" +
                                              "CVSWT_VS_MAJOR_VERSION_YEAR, CVSWT_SCRIPT_ARGS";

        public static readonly ScriptLanguage[] Languages = {
            new ScriptLanguage("PowerShell", ".ps1",
                               "# The first non-empty line written to standard output becomes the tag value;\r\n" +
                               "# " + ContextComment.Replace("\r\n", "\r\n# ") + "\r\n" +
                               "\r\n" +
                               "Write-Output $env:CVSWT_SOLUTION_NAME\r\n"),
            new ScriptLanguage("Batch", ".cmd",
                               "@echo off\r\n" +
                               "rem The first non-empty line written to standard output becomes the tag value;\r\n" +
                               "rem " + ContextComment.Replace("\r\n", "\r\nrem ") + "\r\n" +
                               "\r\n" +
                               "echo %CVSWT_SOLUTION_NAME%\r\n"),
            new ScriptLanguage("Python", ".py",
                               "# The first non-empty line written to standard output becomes the tag value;\r\n" +
                               "# " + ContextComment.Replace("\r\n", "\r\n# ") + "\r\n" +
                               "import os\r\n" +
                               "\r\n" +
                               "print(os.environ.get('CVSWT_SOLUTION_NAME', ''))\r\n"),
            new ScriptLanguage("Shell", ".sh",
                               "#!/bin/sh\r\n" +
                               "# The first non-empty line written to standard output becomes the tag value;\r\n" +
                               "# " + ContextComment.Replace("\r\n", "\r\n# ") + "\r\n" +
                               "\r\n" +
                               "echo \"$CVSWT_SOLUTION_NAME\"\r\n")
        };

        /// <summary>Extensions recognised when looking a script up, in probing order.</summary>
        public static readonly string[] KnownExtensions = { ".ps1", ".cmd", ".bat", ".exe", ".py", ".sh" };

        /// <summary>A script name is a plain file name: no paths, no traversal.</summary>
        private static readonly Regex ValidNameRegex = new Regex(@"^[A-Za-z0-9._ -]+$", RegexOptions.Compiled);

        public static string ManagedDirectory {
            get {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                    "CustomizeVSWindowTitle", "Scripts");
            }
        }

        public static bool IsValidName(string name) {
            return !string.IsNullOrWhiteSpace(name)
                   && !name.Contains("..")
                   && ValidNameRegex.IsMatch(name)
                   && name.Trim() == name;
        }

        public static string EnsureManagedDirectory() {
            var dp = ManagedDirectory;
            Directory.CreateDirectory(dp);
            return dp;
        }

        /// <summary>File names (with extension) of the scripts in the managed folder, alphabetically.</summary>
        public static List<string> List() {
            try {
                var dp = ManagedDirectory;
                if (!Directory.Exists(dp)) return new List<string>();
                return Directory.GetFiles(dp)
                                .Where(fp => KnownExtensions.Contains(Path.GetExtension(fp), StringComparer.OrdinalIgnoreCase))
                                .Select(Path.GetFileName)
                                .OrderBy(fn => fn, StringComparer.OrdinalIgnoreCase)
                                .ToList();
            }
            catch {
                return new List<string>();
            }
        }

        /// <summary>Tag names for the stored scripts, e.g. "script:workspace", so they show up as supported tags.</summary>
        public static IEnumerable<string> GetTagNames() {
            return List().Select(fn => "script:" + Path.GetFileNameWithoutExtension(fn));
        }

        public static string GetFullPath(string fileName) {
            return Path.Combine(ManagedDirectory, fileName);
        }

        public static string Read(string fileName) {
            return File.ReadAllText(GetFullPath(fileName));
        }

        /// <summary>
        /// True when the text uses bare LF line endings. Worth knowing because a Windows Forms text box only
        /// breaks lines on CRLF, while a shell script has to keep its LF endings: bash treats the stray CR as
        /// part of the command and fails.
        /// </summary>
        public static bool UsesLfLineEndings(string text) {
            return text != null && text.Contains("\n") && !text.Contains("\r\n");
        }

        /// <summary>Converts any mix of CRLF, LF and CR to CRLF, so a text box displays the lines properly.</summary>
        public static string ToCrLf(string text) {
            return text == null ? string.Empty : ToLf(text).Replace("\n", "\r\n");
        }

        public static string ToLf(string text) {
            return text == null ? string.Empty : text.Replace("\r\n", "\n").Replace("\r", "\n");
        }

        /// <summary>Line endings a script of this type is written with: LF for shell scripts, CRLF otherwise.</summary>
        public static bool NeedsLfLineEndings(string fileName) {
            return string.Equals(Path.GetExtension(fileName), ".sh", StringComparison.OrdinalIgnoreCase);
        }

        public static void Save(string fileName, string text) {
            EnsureManagedDirectory();
            File.WriteAllText(GetFullPath(fileName), text ?? string.Empty);
        }

        /// <summary>Creates a script from the language's template and returns its file name.</summary>
        public static string Create(string name, ScriptLanguage language) {
            EnsureManagedDirectory();
            var fileName = name + language.Extension;
            var template = NeedsLfLineEndings(fileName) ? ToLf(language.Template) : language.Template;
            File.WriteAllText(GetFullPath(fileName), template);
            return fileName;
        }

        /// <summary>Renames a script, keeping its extension, and returns the new file name.</summary>
        public static string Rename(string fileName, string newName) {
            var newFileName = newName + Path.GetExtension(fileName);
            File.Move(GetFullPath(fileName), GetFullPath(newFileName));
            return newFileName;
        }

        public static void Delete(string fileName) {
            var fp = GetFullPath(fileName);
            if (File.Exists(fp)) {
                File.Delete(fp);
            }
        }

        public static bool Exists(string fileName) {
            return File.Exists(GetFullPath(fileName));
        }

        /// <summary>True when a script of this name already exists under any known extension.</summary>
        public static bool NameTaken(string name) {
            return KnownExtensions.Any(e => Exists(name + e));
        }
    }
}
