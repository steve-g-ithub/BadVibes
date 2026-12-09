using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BadVibes.Core.UI
{
    /// <summary>Shows one wallop record. The controller adds updates, briefs a supervisor or closes the record here.</summary>
    public sealed class RecordForm : Form
    {
        private readonly BadVibesController _controller;
        private readonly string _id;
        private readonly Label _heading;
        private readonly Label _status;
        private readonly TextBox _summary;
        private readonly ListView _updates;
        private readonly TextBox _newUpdate;
        private readonly Button _wallopAgain;
        private readonly Button _closeRecord;

        public RecordForm(BadVibesController controller, string id)
        {
            _controller = controller;
            _id = id;
            Theme.ApplyForm(this, "BadVibes - Wallop record");

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 12, 14, 0),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.ContentWidth));

            _heading = Theme.Label(string.Empty);
            layout.Controls.Add(_heading);
            _status = Theme.WarningLabel(string.Empty, Theme.ContentWidth);
            _status.Name = "status";
            layout.Controls.Add(_status);

            layout.Controls.Add(Theme.Label("Summary for the supervisor"));
            _summary = Theme.TextBox(multiline: true, readOnly: true);
            _summary.Name = "summary";
            _summary.Width = Theme.ContentWidth;
            _summary.Height = 96;
            layout.Controls.Add(_summary);

            layout.Controls.Add(Theme.Label("Updates"));
            _updates = Theme.Field(new ListView
            {
                Name = "updates",
                View = View.Details,
                FullRowSelect = true,
                HeaderStyle = ColumnHeaderStyle.Nonclickable,
                Width = Theme.ContentWidth,
                Height = 110,
                Margin = new Padding(0, 2, 0, 4),
            });
            _updates.Columns.Add("Time", 70);
            _updates.Columns.Add("Update", Theme.ContentWidth - 90);
            layout.Controls.Add(_updates);

            layout.Controls.Add(Theme.Label("Add an update (the supervisor gets it in the next summary)"));
            var quick = new FlowLayoutPanel { Name = "quickUpdates", AutoSize = true, Margin = new Padding(0), WrapContents = true, MaximumSize = new Size(Theme.ContentWidth, 0) };
            foreach (string text in new[] { "Pilot now complies", "Pilot did it again", "Pilot left my airspace", "Pilot disconnected" })
            {
                var b = Theme.Button(text);
                b.Margin = new Padding(0, 2, 6, 2);
                b.MinimumSize = new Size(0, 28);
                b.Click += (s, e) => AddUpdate(text);
                quick.Controls.Add(b);
            }

            layout.Controls.Add(quick);

            var addRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            _newUpdate = Theme.TextBox();
            _newUpdate.Name = "newUpdate";
            _newUpdate.Width = Theme.ContentWidth - 140;
            _newUpdate.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    AddUpdate(_newUpdate.Text);
                    e.SuppressKeyPress = true;
                }
            };
            var add = Theme.Button("Add update");
            add.Click += (s, e) => AddUpdate(_newUpdate.Text);
            addRow.Controls.Add(_newUpdate);
            addRow.Controls.Add(add);
            layout.Controls.Add(addRow);

            var buttons = Theme.ButtonRow();
            var close = Theme.Button("Close window");
            close.Click += (s, e) => Close();
            var brief = Theme.Button("Brief supervisor");
            brief.Name = "brief";
            brief.Click += (s, e) => _controller.ShowBriefSupervisor(null, null, _id);
            _wallopAgain = Theme.Button("Wallop");
            _wallopAgain.Name = "wallopAgain";
            _wallopAgain.Click += (s, e) => _controller.StartWallop(_id);
            _closeRecord = Theme.Button("Close record");
            _closeRecord.Name = "closeRecord";
            _closeRecord.Click += (s, e) =>
            {
                _controller.CloseRecord(_id);
                Close();
            };
            var feedback = Theme.Button("Pilot feedback");
            feedback.Name = "pilotFeedback";
            feedback.Click += (s, e) => _controller.StartPilotFeedback(_id);
            buttons.Controls.Add(close);
            buttons.Controls.Add(brief);
            buttons.Controls.Add(feedback);
            buttons.Controls.Add(_wallopAgain);
            buttons.Controls.Add(_closeRecord);

            Controls.Add(layout);
            Controls.Add(buttons);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;

            _controller.Store.Changed += Store_Changed;
            FormClosed += (s, e) => _controller.Store.Changed -= Store_Changed;
            RefreshView();
        }

        public string RecordId => _id;

        private void Store_Changed(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)RefreshView);
            }
            else
            {
                RefreshView();
            }
        }

        private void AddUpdate(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            _controller.AddUpdate(_id, text);
            _newUpdate.Clear();
            _newUpdate.Focus();
        }

        private void RefreshView()
        {
            var r = _controller.Store.Get(_id);
            if (r == null)
            {
                Close();
                return;
            }

            _heading.Text = "Wallop " + r.Callsign + " - " + r.Reason.Label;
            string status = WallopStatusText.Describe(r.Status);
            if (r.Status == WallopStatus.SupervisorBriefed && !string.IsNullOrEmpty(r.SupervisorCallsign))
            {
                status += " (" + r.SupervisorCallsign + " at " + MessageComposer.FormatTime(r.BriefedUtc ?? r.CreatedUtc) + ")";
            }

            if (r.NeedsBriefing && r.Status == WallopStatus.SupervisorBriefed)
            {
                status += ". New updates are not briefed yet.";
            }

            _status.Text = "Status: " + status;
            _status.BackColor = r.NeedsBriefing ? Theme.Colours.WindowWarning : Theme.Colours.WindowBackground;
            _summary.Text = MessageComposer.BuildRecordSummary(r);

            _updates.BeginUpdate();
            _updates.Items.Clear();
            foreach (var u in r.Updates.OrderBy(x => x.TimeUtc))
            {
                var item = new ListViewItem(MessageComposer.FormatTime(u.TimeUtc));
                item.SubItems.Add(u.Automatic ? u.Text + " (automatic)" : u.Text);
                _updates.Items.Add(item);
            }

            _updates.EndUpdate();
            _wallopAgain.Text = r.Status == WallopStatus.Draft ? "Wallop" : "Wallop again";
            _wallopAgain.Enabled = r.IsOpen;
            _closeRecord.Enabled = r.IsOpen;
        }
    }
}
