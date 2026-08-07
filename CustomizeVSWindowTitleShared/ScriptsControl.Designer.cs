namespace ErwinMayerLabs.RenameVSWindowTitle {
    public partial class ScriptsControl : System.Windows.Forms.UserControl {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing) {
            if (disposing && this.components != null) {
                this.components.Dispose();
            }
            base.Dispose(disposing);
        }

        private System.Windows.Forms.Panel pnlToolbar;
        private System.Windows.Forms.Button btNew;
        private System.Windows.Forms.Button btRename;
        private System.Windows.Forms.Button btDelete;
        private System.Windows.Forms.ContextMenuStrip ctxNew;
        private System.Windows.Forms.SplitContainer splitMain;
        private System.Windows.Forms.ListBox lstScripts;
        private System.Windows.Forms.TextBox txEditor;
        private System.Windows.Forms.Panel pnlBottom;
        private System.Windows.Forms.Panel pnlTagRow;
        private System.Windows.Forms.Label lbTagCaption;
        private System.Windows.Forms.TextBox txTag;
        private System.Windows.Forms.Button btCopyTag;
        private System.Windows.Forms.Button btEditExternally;
        private System.Windows.Forms.Button btSave;
        private System.Windows.Forms.Button btTest;
        private System.Windows.Forms.TextBox txResult;
        private System.Windows.Forms.LinkLabel lkFolder;

        private void InitializeComponent() {
            this.components = new System.ComponentModel.Container();
            this.pnlToolbar = new System.Windows.Forms.Panel();
            this.btNew = new System.Windows.Forms.Button();
            this.btRename = new System.Windows.Forms.Button();
            this.btDelete = new System.Windows.Forms.Button();
            this.ctxNew = new System.Windows.Forms.ContextMenuStrip(this.components);
            this.splitMain = new System.Windows.Forms.SplitContainer();
            this.lstScripts = new System.Windows.Forms.ListBox();
            this.txEditor = new System.Windows.Forms.TextBox();
            this.pnlBottom = new System.Windows.Forms.Panel();
            this.pnlTagRow = new System.Windows.Forms.Panel();
            this.lbTagCaption = new System.Windows.Forms.Label();
            this.txTag = new System.Windows.Forms.TextBox();
            this.btCopyTag = new System.Windows.Forms.Button();
            this.btEditExternally = new System.Windows.Forms.Button();
            this.btSave = new System.Windows.Forms.Button();
            this.btTest = new System.Windows.Forms.Button();
            this.txResult = new System.Windows.Forms.TextBox();
            this.lkFolder = new System.Windows.Forms.LinkLabel();
            this.pnlToolbar.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).BeginInit();
            this.splitMain.Panel1.SuspendLayout();
            this.splitMain.Panel2.SuspendLayout();
            this.splitMain.SuspendLayout();
            this.pnlBottom.SuspendLayout();
            this.pnlTagRow.SuspendLayout();
            this.SuspendLayout();
            //
            // pnlToolbar
            //
            this.pnlToolbar.Controls.Add(this.btNew);
            this.pnlToolbar.Controls.Add(this.btRename);
            this.pnlToolbar.Controls.Add(this.btDelete);
            this.pnlToolbar.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlToolbar.Location = new System.Drawing.Point(0, 0);
            this.pnlToolbar.Name = "pnlToolbar";
            this.pnlToolbar.Size = new System.Drawing.Size(700, 32);
            this.pnlToolbar.TabIndex = 0;
            //
            // btNew
            //
            this.btNew.Location = new System.Drawing.Point(0, 3);
            this.btNew.Name = "btNew";
            this.btNew.Size = new System.Drawing.Size(90, 25);
            this.btNew.TabIndex = 0;
            this.btNew.Text = "&New...";
            this.btNew.UseVisualStyleBackColor = true;
            this.btNew.Click += new System.EventHandler(this.btNew_Click);
            //
            // btRename
            //
            this.btRename.Location = new System.Drawing.Point(96, 3);
            this.btRename.Name = "btRename";
            this.btRename.Size = new System.Drawing.Size(90, 25);
            this.btRename.TabIndex = 1;
            this.btRename.Text = "&Rename...";
            this.btRename.UseVisualStyleBackColor = true;
            this.btRename.Click += new System.EventHandler(this.btRename_Click);
            //
            // btDelete
            //
            this.btDelete.Location = new System.Drawing.Point(192, 3);
            this.btDelete.Name = "btDelete";
            this.btDelete.Size = new System.Drawing.Size(90, 25);
            this.btDelete.TabIndex = 2;
            this.btDelete.Text = "&Delete";
            this.btDelete.UseVisualStyleBackColor = true;
            this.btDelete.Click += new System.EventHandler(this.btDelete_Click);
            //
            // ctxNew
            //
            this.ctxNew.Name = "ctxNew";
            this.ctxNew.Size = new System.Drawing.Size(160, 26);
            //
            // splitMain
            //
            this.splitMain.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitMain.Location = new System.Drawing.Point(0, 32);
            this.splitMain.Name = "splitMain";
            this.splitMain.Panel1.Controls.Add(this.lstScripts);
            this.splitMain.Panel1MinSize = 120;
            this.splitMain.Panel2.Controls.Add(this.txEditor);
            this.splitMain.Panel2MinSize = 200;
            this.splitMain.Size = new System.Drawing.Size(700, 358);
            this.splitMain.SplitterDistance = 180;
            this.splitMain.TabIndex = 1;
            //
            // lstScripts
            //
            this.lstScripts.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lstScripts.IntegralHeight = false;
            this.lstScripts.Location = new System.Drawing.Point(0, 0);
            this.lstScripts.Name = "lstScripts";
            this.lstScripts.Size = new System.Drawing.Size(180, 358);
            this.lstScripts.TabIndex = 0;
            this.lstScripts.SelectedIndexChanged += new System.EventHandler(this.lstScripts_SelectedIndexChanged);
            //
            // txEditor
            //
            this.txEditor.AcceptsReturn = true;
            this.txEditor.AcceptsTab = true;
            this.txEditor.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txEditor.Font = new System.Drawing.Font("Consolas", 11F);
            this.txEditor.Location = new System.Drawing.Point(0, 0);
            this.txEditor.MaxLength = 0;
            this.txEditor.Multiline = true;
            this.txEditor.Name = "txEditor";
            this.txEditor.ScrollBars = System.Windows.Forms.ScrollBars.Both;
            this.txEditor.Size = new System.Drawing.Size(516, 358);
            this.txEditor.TabIndex = 0;
            this.txEditor.WordWrap = false;
            this.txEditor.TextChanged += new System.EventHandler(this.txEditor_TextChanged);
            //
            // pnlBottom
            //
            // Docked rows rather than fixed positions, so the page stays usable at the Options dialog's
            // default (small) size as well as when the user enlarges it.
            this.pnlTagRow.Controls.Add(this.lbTagCaption);
            this.pnlTagRow.Controls.Add(this.txTag);
            this.pnlTagRow.Controls.Add(this.btCopyTag);
            this.pnlTagRow.Controls.Add(this.btEditExternally);
            this.pnlTagRow.Controls.Add(this.btSave);
            this.pnlTagRow.Controls.Add(this.btTest);
            this.pnlTagRow.Dock = System.Windows.Forms.DockStyle.Top;
            this.pnlTagRow.Location = new System.Drawing.Point(0, 0);
            this.pnlTagRow.Name = "pnlTagRow";
            this.pnlTagRow.Size = new System.Drawing.Size(700, 33);
            this.pnlTagRow.TabIndex = 0;
            this.pnlBottom.Controls.Add(this.txResult);
            this.pnlBottom.Controls.Add(this.lkFolder);
            this.pnlBottom.Controls.Add(this.pnlTagRow);
            this.pnlBottom.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.pnlBottom.Location = new System.Drawing.Point(0, 390);
            this.pnlBottom.Name = "pnlBottom";
            this.pnlBottom.Size = new System.Drawing.Size(700, 130);
            this.pnlBottom.TabIndex = 2;
            //
            // lbTagCaption
            //
            this.lbTagCaption.AutoSize = true;
            this.lbTagCaption.Location = new System.Drawing.Point(0, 9);
            this.lbTagCaption.Name = "lbTagCaption";
            this.lbTagCaption.Size = new System.Drawing.Size(28, 13);
            this.lbTagCaption.TabIndex = 0;
            this.lbTagCaption.Text = "Tag:";
            //
            // txTag
            //
            this.txTag.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left)
                        | System.Windows.Forms.AnchorStyles.Right)));
            this.txTag.Location = new System.Drawing.Point(34, 5);
            this.txTag.Name = "txTag";
            this.txTag.ReadOnly = true;
            this.txTag.Size = new System.Drawing.Size(282, 22);
            this.txTag.TabIndex = 1;
            //
            // btCopyTag
            //
            this.btCopyTag.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btCopyTag.Location = new System.Drawing.Point(322, 4);
            this.btCopyTag.Name = "btCopyTag";
            this.btCopyTag.Size = new System.Drawing.Size(60, 25);
            this.btCopyTag.TabIndex = 2;
            this.btCopyTag.Text = "&Copy";
            this.btCopyTag.UseVisualStyleBackColor = true;
            this.btCopyTag.Click += new System.EventHandler(this.btCopyTag_Click);
            //
            // btEditExternally
            //
            this.btEditExternally.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btEditExternally.Location = new System.Drawing.Point(388, 4);
            this.btEditExternally.Name = "btEditExternally";
            this.btEditExternally.Size = new System.Drawing.Size(140, 25);
            this.btEditExternally.TabIndex = 3;
            this.btEditExternally.Text = "&Edit externally...";
            this.btEditExternally.UseVisualStyleBackColor = true;
            this.btEditExternally.Click += new System.EventHandler(this.btEditExternally_Click);
            //
            // btSave
            //
            this.btSave.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btSave.Location = new System.Drawing.Point(534, 4);
            this.btSave.Name = "btSave";
            this.btSave.Size = new System.Drawing.Size(75, 25);
            this.btSave.TabIndex = 4;
            this.btSave.Text = "&Save";
            this.btSave.UseVisualStyleBackColor = true;
            this.btSave.Click += new System.EventHandler(this.btSave_Click);
            //
            // btTest
            //
            this.btTest.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btTest.Location = new System.Drawing.Point(615, 4);
            this.btTest.Name = "btTest";
            this.btTest.Size = new System.Drawing.Size(75, 25);
            this.btTest.TabIndex = 5;
            this.btTest.Text = "&Test";
            this.btTest.UseVisualStyleBackColor = true;
            this.btTest.Click += new System.EventHandler(this.btTest_Click);
            //
            // txResult
            //
            this.txResult.BackColor = System.Drawing.SystemColors.Control;
            this.txResult.BorderStyle = System.Windows.Forms.BorderStyle.None;
            this.txResult.Dock = System.Windows.Forms.DockStyle.Fill;
            this.txResult.Font = new System.Drawing.Font("Consolas", 11F);
            this.txResult.Location = new System.Drawing.Point(0, 33);
            this.txResult.Multiline = true;
            this.txResult.Name = "txResult";
            this.txResult.ReadOnly = true;
            this.txResult.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txResult.Size = new System.Drawing.Size(690, 70);
            this.txResult.TabIndex = 6;
            this.txResult.Text = "Select a script and press Test to run it against the solution currently open.";
            //
            // lkFolder
            //
            this.lkFolder.Dock = System.Windows.Forms.DockStyle.Bottom;
            this.lkFolder.Location = new System.Drawing.Point(0, 111);
            this.lkFolder.Name = "lkFolder";
            this.lkFolder.Size = new System.Drawing.Size(700, 19);
            this.lkFolder.TabIndex = 7;
            this.lkFolder.Text = "Scripts folder";
            this.lkFolder.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this.lkFolder.UseCompatibleTextRendering = false;
            this.lkFolder.LinkClicked += new System.Windows.Forms.LinkLabelLinkClickedEventHandler(this.lkFolder_LinkClicked);
            //
            // ScriptsControl
            //
            this.Controls.Add(this.splitMain);
            this.Controls.Add(this.pnlBottom);
            this.Controls.Add(this.pnlToolbar);
            this.Name = "ScriptsControl";
            this.Size = new System.Drawing.Size(700, 520);
            this.Enter += new System.EventHandler(this.ScriptsControl_Enter);
            this.pnlToolbar.ResumeLayout(false);
            this.pnlTagRow.ResumeLayout(false);
            this.splitMain.Panel1.ResumeLayout(false);
            this.splitMain.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitMain)).EndInit();
            this.splitMain.ResumeLayout(false);
            this.pnlBottom.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
