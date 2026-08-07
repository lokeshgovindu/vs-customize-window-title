using ErwinMayerLabs.RenameVSWindowTitle.Resolvers;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace ErwinMayerLabs.RenameVSWindowTitle {
    /// <summary>
    /// The Scripts options page: manages the scripts backing the [script:Name] tags, so the user never has to
    /// create files or pick a folder by hand.
    /// </summary>
    public partial class ScriptsControl : UserControl {
        private const string Caption = "Customize VS Window Title";

        /// <summary>Set while the code changes the selection or the editor, so handlers can ignore the event.</summary>
        private bool Suspended;
        private bool IsDirty;
        private string SelectedFileName;
        /// <summary>Line ending style the selected script had on disk, so saving does not silently change it.</summary>
        private bool SelectedUsesLf;

        public ScriptsControl() {
            this.InitializeComponent();
            foreach (var language in ScriptStore.Languages) {
                var item = new ToolStripMenuItem(language.DisplayName + " (" + language.Extension + ")") { Tag = language };
                item.Click += this.newLanguage_Click;
                this.ctxNew.Items.Add(item);
            }
            this.lkFolder.Text = ScriptStore.ManagedDirectory;
            this.ReloadList(selectFileName: null);
        }

        #region list handling

        private void ReloadList(string selectFileName) {
            this.Suspended = true;
            try {
                var scripts = ScriptStore.List();
                this.lstScripts.Items.Clear();
                foreach (var fileName in scripts) {
                    this.lstScripts.Items.Add(fileName);
                }
                if (selectFileName != null && scripts.Contains(selectFileName, StringComparer.OrdinalIgnoreCase)) {
                    this.lstScripts.SelectedItem = scripts.First(fn => string.Equals(fn, selectFileName, StringComparison.OrdinalIgnoreCase));
                }
                else if (this.lstScripts.Items.Count > 0) {
                    this.lstScripts.SelectedIndex = 0;
                }
            }
            finally {
                this.Suspended = false;
            }
            this.LoadSelectedScript();
        }

        private void LoadSelectedScript() {
            this.Suspended = true;
            try {
                this.SelectedFileName = this.lstScripts.SelectedItem as string;
                var hasSelection = this.SelectedFileName != null;
                this.txEditor.Enabled = hasSelection;
                this.btRename.Enabled = hasSelection;
                this.btDelete.Enabled = hasSelection;
                this.btSave.Enabled = hasSelection;
                this.btTest.Enabled = hasSelection;
                this.btEditExternally.Enabled = hasSelection;
                this.btCopyTag.Enabled = hasSelection;

                if (!hasSelection) {
                    this.txEditor.Text = string.Empty;
                    this.txTag.Text = string.Empty;
                    this.txResult.Text = "No scripts yet. Press New to create one, then use its tag in a pattern.";
                    this.IsDirty = false;
                    return;
                }
                try {
                    var text = ScriptStore.Read(this.SelectedFileName);
                    this.SelectedUsesLf = ScriptStore.UsesLfLineEndings(text);
                    // The text box only breaks lines on CRLF; the original style is restored when saving.
                    this.txEditor.Text = ScriptStore.ToCrLf(text);
                }
                catch (Exception ex) {
                    this.txEditor.Text = string.Empty;
                    this.ShowResult("Could not read " + this.SelectedFileName + ": " + ex.Message, isError: true);
                }
                this.txTag.Text = "[script:" + Path.GetFileNameWithoutExtension(this.SelectedFileName) + "]";
                this.IsDirty = false;
            }
            finally {
                this.Suspended = false;
            }
        }

        private void lstScripts_SelectedIndexChanged(object sender, EventArgs e) {
            if (this.Suspended) return;
            if (this.IsDirty && this.SelectedFileName != null) {
                // Saving beats losing an edit to a stray click, and the file is the user's own script.
                this.Save(quiet: true);
            }
            this.LoadSelectedScript();
        }

        #endregion

        #region new / rename / delete

        private void btNew_Click(object sender, EventArgs e) {
            this.ctxNew.Show(this.btNew, new Point(0, this.btNew.Height));
        }

        private void newLanguage_Click(object sender, EventArgs e) {
            var language = (ScriptStore.ScriptLanguage)((ToolStripMenuItem)sender).Tag;
            var name = this.PromptForName("New " + language.DisplayName + " script", "Script name (letters, digits, . _ - and spaces):", string.Empty);
            if (name == null) return;
            try {
                var fileName = ScriptStore.Create(name, language);
                this.ReloadList(selectFileName: fileName);
                ScriptRunner.Invalidate();
                this.ShowResult("Created " + fileName + ". Use " + this.txTag.Text + " in a pattern.", isError: false);
            }
            catch (Exception ex) {
                MessageBox.Show("Could not create the script: " + ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        private void btRename_Click(object sender, EventArgs e) {
            if (this.SelectedFileName == null) return;
            var current = Path.GetFileNameWithoutExtension(this.SelectedFileName);
            var name = this.PromptForName("Rename script", "New name for '" + current + "':", current);
            if (name == null || string.Equals(name, current, StringComparison.Ordinal)) return;
            try {
                if (this.IsDirty) {
                    this.Save(quiet: true);
                }
                var fileName = ScriptStore.Rename(this.SelectedFileName, name);
                this.ReloadList(selectFileName: fileName);
                ScriptRunner.Invalidate();
                this.ShowResult("Renamed. Remember to update patterns that still use [script:" + current + "].", isError: false);
            }
            catch (Exception ex) {
                MessageBox.Show("Could not rename the script: " + ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        private void btDelete_Click(object sender, EventArgs e) {
            if (this.SelectedFileName == null) return;
            if (MessageBox.Show("Delete " + this.SelectedFileName + "?\r\n\r\nPatterns using its tag will resolve to an empty value.",
                                Caption, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) {
                return;
            }
            try {
                ScriptStore.Delete(this.SelectedFileName);
                this.IsDirty = false;
                this.ReloadList(selectFileName: null);
                ScriptRunner.Invalidate();
            }
            catch (Exception ex) {
                MessageBox.Show("Could not delete the script: " + ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        /// <summary>Asks for a script name and validates it, returning null when cancelled.</summary>
        private string PromptForName(string title, string prompt, string initialValue) {
            while (true) {
                var name = NameInputDialog.Show(this, title, prompt, initialValue);
                if (name == null) return null;
                name = name.Trim();
                if (!ScriptStore.IsValidName(name)) {
                    MessageBox.Show("'" + name + "' is not a valid script name. Use letters, digits, spaces and . _ - only.",
                                    Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    continue;
                }
                if (!string.Equals(name, initialValue, StringComparison.OrdinalIgnoreCase) && ScriptStore.NameTaken(name)) {
                    MessageBox.Show("A script called '" + name + "' already exists.", Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                    continue;
                }
                return name;
            }
        }

        #endregion

        #region edit / save / test

        private void txEditor_TextChanged(object sender, EventArgs e) {
            if (this.Suspended) return;
            this.IsDirty = true;
        }

        /// <summary>Saves pending changes; called by the options page when it is closed with OK.</summary>
        public void SaveIfDirty() {
            if (this.IsDirty && this.SelectedFileName != null) {
                this.Save(quiet: true);
            }
        }

        private bool Save(bool quiet) {
            if (this.SelectedFileName == null) return false;
            try {
                var text = this.SelectedUsesLf || ScriptStore.NeedsLfLineEndings(this.SelectedFileName)
                               ? ScriptStore.ToLf(this.txEditor.Text)
                               : this.txEditor.Text;
                ScriptStore.Save(this.SelectedFileName, text);
                this.IsDirty = false;
                ScriptRunner.Invalidate(); // The title picks the new output up on its next update.
                if (!quiet) {
                    this.ShowResult("Saved " + this.SelectedFileName + ".", isError: false);
                }
                return true;
            }
            catch (Exception ex) {
                MessageBox.Show("Could not save the script: " + ex.Message, Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                return false;
            }
        }

        private void btSave_Click(object sender, EventArgs e) {
            this.Save(quiet: false);
        }

        private void btTest_Click(object sender, EventArgs e) {
            if (this.SelectedFileName == null) return;
            if (this.IsDirty && !this.Save(quiet: true)) return;

            var name = Path.GetFileNameWithoutExtension(this.SelectedFileName);
            var previousCursor = this.Cursor;
            this.Cursor = Cursors.WaitCursor;
            try {
                var info = this.GetCurrentInfo(out var contextNote);
                var result = ScriptRunner.Test(name: name, args: string.Empty, info: info);
                var value = result.Value ?? string.Empty;
                var lines = "[script:" + name + "] -> \"" + value + "\"";
                if (value.Length == 0) {
                    lines += "   (empty: nothing would be shown in the title)";
                }
                lines += "\r\nRan in " + result.ElapsedMs + " ms";
                if (!result.TimedOut) {
                    lines += ", exit code " + result.ExitCode;
                }
                lines += ".";
                if (!string.IsNullOrEmpty(result.Error)) {
                    lines += "\r\n" + result.Error;
                }
                if (!string.IsNullOrEmpty(contextNote)) {
                    lines += "\r\n" + contextNote;
                }
                this.ShowResult(lines, isError: result.TimedOut || !string.IsNullOrEmpty(result.Error));
            }
            catch (Exception ex) {
                this.ShowResult("Test failed: " + ex.Message, isError: true);
            }
            finally {
                this.Cursor = previousCursor;
            }
        }

        /// <summary>
        /// Builds the same context the title update would pass to the script, so a test reflects reality.
        /// </summary>
        private AvailableInfo GetCurrentInfo(out string contextNote) {
            contextNote = null;
            var package = CustomizeVSWindowTitle.CurrentPackage;
            if (package == null) {
                contextNote = "No IDE context available.";
                return null;
            }
            try {
                var solution = Globals.DTE.Solution;
                var solutionFullName = solution?.FullName;
                if (string.IsNullOrEmpty(solutionFullName)) {
                    contextNote = "No solution is open, so CVSWT_SOLUTION_* are empty; open one to test against it.";
                }
                var settings = package.GetSettings(solutionFullName: solutionFullName);
                return AvailableInfo.GetCurrent(ideName: package.IDEName, solution: solution, cfg: settings, globalSettings: package.UiSettings);
            }
            catch (Exception ex) {
                contextNote = "Context unavailable (" + ex.Message + "), the script ran without CVSWT_* values.";
                return null;
            }
        }

        private void ShowResult(string text, bool isError) {
            this.txResult.ForeColor = isError ? Color.Firebrick : SystemColors.WindowText;
            this.txResult.Text = text;
        }

        #endregion

        #region tag / open / folder

        private void btCopyTag_Click(object sender, EventArgs e) {
            if (string.IsNullOrEmpty(this.txTag.Text)) return;
            try {
                Clipboard.SetText(this.txTag.Text);
                this.ShowResult("Copied " + this.txTag.Text + " to the clipboard. Paste it into any pattern.", isError: false);
            }
            catch {
                // Clipboard busy: nothing useful to do.
            }
        }

        /// <summary>
        /// Opens the script in an external editor. The Visual Studio editor is not an option here: this page
        /// runs inside the modal Options dialog, which a document window cannot come up in front of.
        /// </summary>
        private void btEditExternally_Click(object sender, EventArgs e) {
            if (this.SelectedFileName == null) return;
            if (this.IsDirty && !this.Save(quiet: true)) return;
            var fp = ScriptStore.GetFullPath(this.SelectedFileName);
            var editorFp = FindExternalEditor();
            try {
                Process.Start(new ProcessStartInfo(editorFp, "\"" + fp + "\"") { UseShellExecute = false })?.Dispose();
                this.ShowResult("Editing " + this.SelectedFileName + " in " + Path.GetFileName(editorFp) +
                                ". Save there, then click back into this page: the text below refreshes from disk.", isError: false);
            }
            catch (Exception ex) {
                MessageBox.Show("Could not open the script in " + Path.GetFileName(editorFp) + ": " + ex.Message,
                                Caption, MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
            }
        }

        /// <summary>
        /// Visual Studio Code when it is installed, otherwise Notepad. Both are launched directly rather than
        /// through the file association, which for a .ps1 or .py can be set to run the script rather than edit it.
        /// </summary>
        private static string FindExternalEditor() {
            foreach (var candidate in new[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Microsoft VS Code\Code.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Microsoft VS Code\Code.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft VS Code\Code.exe")
            }) {
                try {
                    if (File.Exists(candidate)) return candidate;
                }
                catch {
                    // Try the next candidate.
                }
            }
            return "notepad.exe";
        }

        /// <summary>
        /// Picks up edits made in the external editor when the user comes back to the page. An unsaved edit in
        /// the box wins, so nothing typed here is lost.
        /// </summary>
        private void ScriptsControl_Enter(object sender, EventArgs e) {
            if (this.Suspended || this.IsDirty || this.SelectedFileName == null) return;
            try {
                if (!ScriptStore.Exists(this.SelectedFileName)) {
                    this.ReloadList(selectFileName: null);
                    return;
                }
                var onDisk = ScriptStore.Read(this.SelectedFileName);
                this.SelectedUsesLf = ScriptStore.UsesLfLineEndings(onDisk);
                var displayText = ScriptStore.ToCrLf(onDisk);
                if (displayText == this.txEditor.Text) return;
                this.Suspended = true;
                try {
                    this.txEditor.Text = displayText;
                }
                finally {
                    this.Suspended = false;
                }
                this.IsDirty = false;
                this.ShowResult("Reloaded " + this.SelectedFileName + " after an external edit.", isError: false);
            }
            catch {
                // Unreadable right now (editor still writing): leave the box as it is.
            }
        }

        private void lkFolder_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
            try {
                var dp = ScriptStore.EnsureManagedDirectory();
                if (this.SelectedFileName != null) {
                    Process.Start("explorer.exe", "/select,\"" + ScriptStore.GetFullPath(this.SelectedFileName) + "\"")?.Dispose();
                }
                else {
                    Process.Start("explorer.exe", "\"" + dp + "\"")?.Dispose();
                }
            }
            catch {
                // Explorer unavailable: nothing useful to do.
            }
        }

        #endregion
    }

    /// <summary>Minimal modal prompt for a script name (WinForms has no built-in input box).</summary>
    internal static class NameInputDialog {
        public static string Show(IWin32Window owner, string title, string prompt, string initialValue) {
            using (var form = new Form {
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(420, 110)
            }) {
                var label = new Label { Left = 12, Top = 14, Width = 396, Text = prompt, AutoSize = false };
                var textBox = new TextBox { Left = 12, Top = 40, Width = 396, Text = initialValue ?? string.Empty };
                var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Left = 252, Top = 72, Width = 75 };
                var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Left = 333, Top = 72, Width = 75 };
                form.Controls.Add(label);
                form.Controls.Add(textBox);
                form.Controls.Add(ok);
                form.Controls.Add(cancel);
                form.AcceptButton = ok;
                form.CancelButton = cancel;
                textBox.SelectAll();
                return form.ShowDialog(owner) == DialogResult.OK && textBox.Text.Trim().Length > 0
                           ? textBox.Text.Trim()
                           : null;
            }
        }
    }
}
