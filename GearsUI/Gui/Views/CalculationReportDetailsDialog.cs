using System.Drawing;
using System.Windows.Forms;

namespace Bolsover.Gears.Gui.Views
{
    /// <summary>Collects optional project metadata to include with a calculation report.</summary>
    internal sealed class CalculationReportDetailsDialog : Form
    {
        private readonly TextBox _project = new TextBox();
        private readonly TextBox _author = new TextBox();
        private readonly TextBox _revision = new TextBox();

        private CalculationReportDetailsDialog()
        {
            Text = "Calculation report details";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(480, 190);

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(12)
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            AddField(layout, 0, "Project", _project);
            AddField(layout, 1, "Author", _author);
            AddField(layout, 2, "Revision", _revision);

            var buttons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            var ok = new Button { Text = "Continue", DialogResult = DialogResult.OK, AutoSize = true };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, AutoSize = true };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            layout.Controls.Add(buttons, 1, 3);
            Controls.Add(layout);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public static bool TryShow(IWin32Window owner, out string project, out string author, out string revision)
        {
            using (var dialog = new CalculationReportDetailsDialog())
            {
                var accepted = dialog.ShowDialog(owner) == DialogResult.OK;
                project = dialog._project.Text;
                author = dialog._author.Text;
                revision = dialog._revision.Text;
                return accepted;
            }
        }

        private static void AddField(TableLayoutPanel layout, int row, string labelText, Control editor)
        {
            layout.Controls.Add(new Label { Text = labelText, TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill }, 0, row);
            editor.Dock = DockStyle.Fill;
            layout.Controls.Add(editor, 1, row);
        }
    }
}