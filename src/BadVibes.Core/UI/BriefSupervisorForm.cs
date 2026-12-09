using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BadVibes.Core.UI
{
    /// <summary>What the controller chose to do on the brief supervisor form.</summary>
    public enum BriefChoice
    {
        NotNow,
        OpenChat,
        CopyOnly,
    }

    /// <summary>
    /// Makes one summary of the selected wallop records for a supervisor.
    /// BadVibes shows this form when a supervisor sends a private message, or when the controller clicks "Brief supervisor".
    /// </summary>
    public sealed class BriefSupervisorForm : Form
    {
        private readonly ComboBox _supervisor;
        private readonly CheckedListBox _records;
        private readonly TextBox _summary;
        private readonly Label _error;
        private readonly List<WallopRecord> _all;
        private readonly Func<DateTime> _clock;

        public BriefSupervisorForm(IEnumerable<WallopRecord> openRecords, IEnumerable<string> onlineSupervisors,
            string supervisorCallsign, string contactMessage, string onlyRecordId, Func<DateTime> clock = null)
        {
            _clock = clock ?? (() => DateTime.UtcNow);
            _all = openRecords.OrderBy(r => r.CreatedUtc).ToList(); // Time order, the same as the summary.
            Theme.ApplyForm(this, "BadVibes - Brief supervisor");
            TopMost = contactMessage != null;

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 12, 14, 0),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.ContentWidth));

            if (contactMessage != null)
            {
                var info = Theme.WarningLabel(contactMessage, Theme.ContentWidth);
                info.Name = "contactMessage";
                layout.Controls.Add(info);
            }

            layout.Controls.Add(Theme.Label("Supervisor callsign"));
            _supervisor = Theme.Field(new ComboBox { Name = "supervisor", Width = 200, DropDownStyle = ComboBoxStyle.DropDown });
            foreach (string s in onlineSupervisors ?? Enumerable.Empty<string>()) _supervisor.Items.Add(s);
            _supervisor.Text = supervisorCallsign ?? (_supervisor.Items.Count > 0 ? (string)_supervisor.Items[0] : string.Empty);
            layout.Controls.Add(_supervisor);

            layout.Controls.Add(Theme.Label("Wallops to include"));
            _records = Theme.Field(new CheckedListBox
            {
                Name = "records",
                Width = Theme.ContentWidth,
                Height = Math.Min(6, Math.Max(2, _all.Count)) * 22 + 6,
                CheckOnClick = true,
                IntegralHeight = false,
            });
            foreach (var r in _all)
            {
                bool check = onlyRecordId != null ? r.Id == onlyRecordId : r.NeedsBriefing;
                string line = MessageComposer.FormatTime(r.CreatedUtc) + "  " + r.Callsign + "  " + r.Reason.Label + "  (" + WallopStatusText.Describe(r.Status) + ")";
                _records.Items.Add(new RecordItem(r, line), check);
            }

            _records.ItemCheck += (s, e) => BeginInvoke((MethodInvoker)UpdateSummary);
            layout.Controls.Add(_records);

            layout.Controls.Add(Theme.Label("Summary (BadVibes puts this in the private chat. Press Enter in the chat to send it.)"));
            _summary = Theme.TextBox(multiline: true);
            _summary.Name = "summary";
            _summary.Width = Theme.ContentWidth;
            _summary.Height = 120;
            layout.Controls.Add(_summary);

            _error = Theme.Label(string.Empty, Theme.Text.Error);
            layout.Controls.Add(_error);

            var buttons = Theme.ButtonRow();
            var notNow = Theme.Button("Not now");
            notNow.Click += (s, e) => Close();
            var copy = Theme.Button("Copy summary");
            copy.Click += (s, e) => Finish(BriefChoice.CopyOnly);
            var open = Theme.Button("Open chat with summary");
            open.Name = "openChat";
            open.Click += (s, e) => Finish(BriefChoice.OpenChat);
            buttons.Controls.Add(open);
            buttons.Controls.Add(copy);
            buttons.Controls.Add(notNow);

            Controls.Add(layout);
            Controls.Add(buttons);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            CancelButton = notNow;

            UpdateSummary();
        }

        public BriefChoice Choice { get; private set; } = BriefChoice.NotNow;

        public string SupervisorCallsign => MessageComposer.Clean(_supervisor.Text).ToUpperInvariant();

        public string SummaryText => _summary.Text.Trim();

        public IReadOnlyList<string> SelectedRecordIds =>
            _records.CheckedItems.Cast<RecordItem>().Select(i => i.Record.Id).ToList();

        private void UpdateSummary()
        {
            var chosen = _records.CheckedItems.Cast<RecordItem>().Select(i => i.Record).OrderBy(r => r.CreatedUtc);
            _summary.Text = MessageComposer.BuildSupervisorSummary(chosen, _clock());
        }

        private void Finish(BriefChoice choice)
        {
            if (_records.CheckedItems.Count == 0)
            {
                _error.Text = "Select one or more wallops.";
                return;
            }

            if (choice == BriefChoice.OpenChat && SupervisorCallsign.Length == 0)
            {
                _error.Text = "Type the callsign of the supervisor.";
                return;
            }

            Choice = choice;
            Close(); // The forms are modeless, so DialogResult would not close them.
        }

        private sealed class RecordItem
        {
            public RecordItem(WallopRecord record, string text)
            {
                Record = record;
                Text = text;
            }

            public WallopRecord Record { get; }
            public string Text { get; }
            public override string ToString() => Text;
        }
    }
}
