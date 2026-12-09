using System;
using System.Linq;
using System.Windows.Forms;

namespace BadVibes.Core.UI
{
    /// <summary>The wallop log: all records of this session and the recent closed records.</summary>
    public sealed class LogForm : Form
    {
        private readonly BadVibesController _controller;
        private readonly ListView _list;
        private readonly CheckBox _showClosed;

        public LogForm(BadVibesController controller)
        {
            _controller = controller;
            Theme.ApplyForm(this, "BadVibes - Wallop log");
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimumSize = new System.Drawing.Size(900, 360);
            Size = new System.Drawing.Size(960, 420);

            var top = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(12, 8, 12, 2), WrapContents = false };
            _showClosed = Theme.CheckBox("Show closed records");
            _showClosed.Name = "showClosed";
            _showClosed.CheckedChanged += (s, e) => RefreshView();
            top.Controls.Add(_showClosed);

            _list = Theme.Field(new ListView
            {
                Name = "list",
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false,
                HideSelection = false,
            });
            _list.Columns.Add("Time", 70);
            _list.Columns.Add("Callsign", 90);
            _list.Columns.Add("Reason", 330);
            _list.Columns.Add("Status", 260);
            _list.Columns.Add("Updates", 70);
            _list.Columns.Add("Supervisor", 100);
            _list.DoubleClick += (s, e) => OpenSelected();
            _list.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) OpenSelected(); };

            var listHost = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12, 4, 12, 0) };
            listHost.Controls.Add(_list);

            var buttons = Theme.ButtonRow();
            var close = Theme.Button("Close window");
            close.Click += (s, e) => Close();
            var brief = Theme.Button("Brief supervisor");
            brief.Name = "brief";
            brief.Click += (s, e) => _controller.ShowBriefSupervisor(null, null, null);
            var open = Theme.Button("Open record");
            open.Click += (s, e) => OpenSelected();
            var newWallop = Theme.Button("New wallop");
            newWallop.Click += (s, e) => _controller.ShowNewWallop(null);
            buttons.Controls.Add(close);
            buttons.Controls.Add(brief);
            buttons.Controls.Add(open);
            buttons.Controls.Add(newWallop);

            Controls.Add(listHost);
            Controls.Add(top);
            Controls.Add(buttons);

            _controller.Store.Changed += Store_Changed;
            FormClosed += (s, e) => _controller.Store.Changed -= Store_Changed;
            RefreshView();
        }

        public void SetShowClosed(bool value) => _showClosed.Checked = value;

        private void Store_Changed(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (InvokeRequired) BeginInvoke((MethodInvoker)RefreshView);
            else RefreshView();
        }

        private void OpenSelected()
        {
            if (_list.SelectedItems.Count == 1)
            {
                _controller.ShowRecord((string)_list.SelectedItems[0].Tag);
            }
        }

        private void RefreshView()
        {
            string selected = _list.SelectedItems.Count == 1 ? (string)_list.SelectedItems[0].Tag : null;
            var records = _showClosed.Checked ? _controller.Store.GetAll() : _controller.Store.GetOpen();

            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var r in records)
            {
                var item = new ListViewItem(MessageComposer.FormatTime(r.CreatedUtc)) { Tag = r.Id };
                item.SubItems.Add(r.Callsign);
                item.SubItems.Add(r.Reason.Label);
                string status = WallopStatusText.Describe(r.Status);
                if (r.NeedsBriefing && r.Status == WallopStatus.SupervisorBriefed) status += " (new updates)";
                item.SubItems.Add(status);
                item.SubItems.Add(r.Updates.Count.ToString());
                item.SubItems.Add(r.SupervisorCallsign ?? string.Empty);
                // vatSys style: warning background for what needs action, non-interactive grey for what is finished.
                if (!r.IsOpen) item.ForeColor = Theme.Colours.NonInteractiveText;
                else if (r.NeedsBriefing) item.BackColor = Theme.Colours.WindowWarning;
                _list.Items.Add(item);
                if (r.Id == selected) item.Selected = true;
            }

            _list.EndUpdate();
        }
    }
}
