using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.VisualStudio.Shell;

namespace ErwinMayerLabs.RenameVSWindowTitle {
    /// <summary>
    /// Hosts the Scripts management UI as an options page, the same way the solution overrides page hosts its
    /// own control.
    /// </summary>
    [ClassInterface(ClassInterfaceType.AutoDual)]
    [CLSCompliant(false), ComVisible(true)]
    public class ScriptsPageGrid : DialogPage {
        private ScriptsControl ScriptsControl;

        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        protected override IWin32Window Window {
            get {
                this.ScriptsControl = new ScriptsControl {
                    Dock = DockStyle.Fill,
                    Location = new System.Drawing.Point(0, 0)
                };
                return this.ScriptsControl;
            }
        }

        protected override void OnApply(PageApplyEventArgs e) {
            base.OnApply(e);
            if (e.ApplyBehavior != ApplyKind.Apply) {
                return;
            }
            // Scripts are files, saved as they are edited; this only flushes an edit left in the box.
            this.ScriptsControl?.SaveIfDirty();
        }

        protected override void OnClosed(EventArgs e) {
            base.OnClosed(e);
            this.ScriptsControl?.SaveIfDirty();
        }
    }
}
