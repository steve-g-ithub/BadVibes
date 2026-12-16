using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace BadVibes.Core.UI
{
    /// <summary>What the controller chose to do on the wallop form.</summary>
    public enum WallopFormChoice
    {
        Cancel,
        Wallop,
        SaveDraft,

        /// <summary>Education case: no supervisor, send the facts to the VATSIM Pilot Feedback System.</summary>
        PilotFeedback,
    }

    /// <summary>The form that records a new wallop: callsign, reason, detail and actions taken.</summary>
    public sealed class WallopForm : Form
    {

        private readonly TextBox _callsign;
        private readonly List<RadioButton> _reasonButtons = new List<RadioButton>();
        private readonly TextBox _detail;
        private readonly Label _detailLabel;
        private readonly Dictionary<ActionsTaken, CheckBox> _actions = new Dictionary<ActionsTaken, CheckBox>();
        private readonly TextBox _preview;
        private readonly Label _count;
        private readonly Label _error;
        private readonly WallopRecord _record;
        private readonly Func<string, PilotInfo> _findPilot;
        private readonly Func<string, IReadOnlyList<DateTime>> _contactMes;
        private readonly CidDirectory _cids;
        private readonly Label _flightInfo;
        private WallopRecord _pilot; // _record with the pilot data for the callsign in the box.

        public WallopForm(WallopRecord record, Func<string, PilotInfo> findPilot = null, Func<string, IReadOnlyList<DateTime>> contactMes = null, CidDirectory cids = null)
        {
            _record = record?.Clone() ?? new WallopRecord();
            _findPilot = findPilot;
            _contactMes = contactMes;
            _cids = cids;
            _pilot = _record;
            Theme.ApplyForm(this, "BadVibes - Wallop");

            var layout = new TableLayoutPanel
            {
                ColumnCount = 1,
                Dock = DockStyle.Fill,
                Padding = new Padding(14, 12, 14, 0),
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Theme.ContentWidth));

           // Callsign and flight data.
            layout.Controls.Add(Theme.Label("Callsign"));
            var callsignRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            _callsign = Theme.TextBox();
            _callsign.Name = "callsign";
            _callsign.Width = 140;
            _callsign.CharacterCasing = CharacterCasing.Upper;
            _callsign.Text = _record.Callsign ?? string.Empty;
            _callsign.TextChanged += (s, e) => OnCallsignChanged();
            _callsign.KeyDown += (s, e) =>
            {
                // Enter leaves the callsign box, so the next number key selects a reason.
                if (e.KeyCode != Keys.Enter) return;
                ActiveControl = _actions[ActionsTaken.InstructionRepeated];
                e.SuppressKeyPress = true;
            };
            var flightInfo = _flightInfo = Theme.Label(FlightInfoText(_record, _record.Callsign), Theme.Text.Info);
            flightInfo.Margin = new Padding(10, 6, 0, 0);
            flightInfo.Name = "flightInfo";
            callsignRow.Controls.Add(_callsign);
            callsignRow.Controls.Add(flightInfo);
            layout.Controls.Add(callsignRow);

            // Reasons.
            layout.Controls.Add(Theme.Label("Reason and Code of Conduct section: press 1 to 9, or 0 for Other"));
            var grid = new TableLayoutPanel { Name = "reasons", ColumnCount = 2, AutoSize = true, Margin = new Padding(0), Width = Theme.ContentWidth };
            foreach (var reason in WallopReason.All)
            {
                string coc = reason.CocSection == null ? string.Empty : reason.CocSection + "  ";
                var b = Theme.ReasonButton(reason.Shortcut + "   " + coc + reason.Label);
                b.Name = "reason_" + reason.Code;
                b.Tag = reason;
                b.Width = Theme.ContentWidth / 2 - 6;
                b.Checked = string.Equals(_record.ReasonCode, reason.Code, StringComparison.OrdinalIgnoreCase);
                b.CheckedChanged += (s, e) => { if (((RadioButton)s).Checked) OnReasonChanged(); };
                _reasonButtons.Add(b);
                grid.Controls.Add(b);
            }

            layout.Controls.Add(grid);

            // Detail.
            _detailLabel = Theme.Label("Detail (optional)");
            layout.Controls.Add(_detailLabel);
            _detail = Theme.TextBox();
            _detail.Name = "detail";
            _detail.Width = Theme.ContentWidth;
            _detail.Text = _record.Detail ?? string.Empty;
            _detail.TextChanged += (s, e) => UpdatePreview();
            layout.Controls.Add(_detail);

            // Actions taken.
            layout.Controls.Add(Theme.Label("Actions taken before the wallop"));
            var actions = new FlowLayoutPanel { Name = "actions", AutoSize = true, Width = Theme.ContentWidth, MaximumSize = new Size(Theme.ContentWidth, 0), Margin = new Padding(0) };
            AddAction(actions, ActionsTaken.InstructionRepeated, "Instruction repeated");
            AddAction(actions, ActionsTaken.ContactMeSent, "Contact me sent");
            AddAction(actions, ActionsTaken.TextMessageSent, "Text message sent");
            AddAction(actions, ActionsTaken.TrafficInformationGiven, "Traffic information given");
            AddAction(actions, ActionsTaken.PilotAcknowledgedThenIgnored, "Pilot acknowledged, then did not comply");
            layout.Controls.Add(actions);

            // Preview.
            var previewHeader = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
            previewHeader.Controls.Add(Theme.Label("Wallop text (BadVibes puts this in the vatSys Request Supervisor window)"));
            _count = Theme.Label(string.Empty, Theme.Text.Info);
            previewHeader.Controls.Add(_count);
            layout.Controls.Add(previewHeader);
            _preview = Theme.TextBox(multiline: true, readOnly: true);
            _preview.Name = "preview";
            _preview.Width = Theme.ContentWidth;
            _preview.Height = 58;
            layout.Controls.Add(_preview);

            _error = Theme.Label(string.Empty, Theme.Text.Error);
            _error.Name = "error";
            layout.Controls.Add(_error);

            var buttons = Theme.ButtonRow();
            var cancel = Theme.Button("Cancel");
            cancel.Click += (s, e) => Close();
            var draft = Theme.Button("Save as draft");
            draft.Name = "saveDraft";
            draft.Click += (s, e) => Finish(WallopFormChoice.SaveDraft);
            var wallop = Theme.Button("Wallop");
            wallop.Name = "wallop";
            wallop.Click += (s, e) => Finish(WallopFormChoice.Wallop);
            var feedback = Theme.Button("Pilot feedback");
            feedback.Name = "pilotFeedback";
            feedback.Click += (s, e) => Finish(WallopFormChoice.PilotFeedback);
            buttons.Controls.Add(wallop);
            buttons.Controls.Add(feedback);
            buttons.Controls.Add(draft);
            buttons.Controls.Add(cancel);

            Controls.Add(layout);
            Controls.Add(buttons);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            AcceptButton = null; // Enter must not send by accident. Ctrl+Enter sends.
            CancelButton = cancel;

            foreach (ActionsTaken flag in _actions.Keys)
            {
                _actions[flag].Checked = _record.Actions.HasFlag(flag);
            }

            ShowContactMes();
            OnReasonChanged();
            if (_cids != null)
            {
                FillCid();
                _cids.Refreshed += OnCidsRefreshed;
                FormClosed += (s, e) => _cids.Refreshed -= OnCidsRefreshed;
            }

            Shown += (s, e) =>
            {
                FillCid(); // A feed read that finished before the window existed has no one to tell.
                FocusFirstEmptyField();
            };
        }

        public WallopFormChoice Choice { get; private set; } = WallopFormChoice.Cancel;

        /// <summary>The record with the values from the form. Valid when Choice is not Cancel.</summary>
        public WallopRecord Result { get; private set; }

        /// <summary>Selects the reason with the code. Used by the number keys, the tests and the screenshot tool.</summary>
        public void SelectReason(string code)
        {
            var b = _reasonButtons.FirstOrDefault(r => ((WallopReason)r.Tag).Code == code);
            if (b != null) b.Checked = true;
        }

        public void SetDetail(string text) => _detail.Text = text;

        public void SetAction(ActionsTaken action, bool value)
        {
            if (_actions.TryGetValue(action, out var cb)) cb.Checked = value;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.Enter))
            {
                Finish(WallopFormChoice.Wallop);
                return true;
            }

            // Outside the text boxes, the number keys select a reason.
            var reason = ActiveControl is TextBox ? null : ReasonForKey(keyData);
            if (reason == null) return base.ProcessCmdKey(ref msg, keyData);

            SelectReason(reason.Code);
            if (reason.RequiresDetail) ActiveControl = _detail; // Other needs a detail, so go straight to it.
            return true;
        }

        private static WallopReason ReasonForKey(Keys keyData)
        {
            if ((keyData & Keys.Modifiers) != Keys.None) return null;
            Keys key = keyData & Keys.KeyCode;
            string digit = key >= Keys.D0 && key <= Keys.D9 ? ((int)(key - Keys.D0)).ToString()
                : key >= Keys.NumPad0 && key <= Keys.NumPad9 ? ((int)(key - Keys.NumPad0)).ToString()
                : null;
            return digit == null ? null : WallopReason.All.FirstOrDefault(r => r.Shortcut == digit);
        }

        // With a callsign from vatSys, focus goes out of the text boxes so the number keys select a reason at once.
        // It goes to a check box, not a reason: focusing a radio button in code also checks it.
        private void FocusFirstEmptyField()
        {
            ActiveControl = _callsign.TextLength == 0 ? (Control)_callsign : _actions[ActionsTaken.InstructionRepeated];
        }

        private void AddAction(FlowLayoutPanel panel, ActionsTaken flag, string text)
        {
            var cb = Theme.CheckBox(text);
            cb.Name = "action_" + flag;
            cb.CheckedChanged += (s, e) => UpdatePreview();
            _actions[flag] = cb;
            panel.Controls.Add(cb);
        }

        private WallopReason SelectedReason =>
            (WallopReason)_reasonButtons.FirstOrDefault(r => r.Checked)?.Tag;

        private void OnReasonChanged()
        {
            var reason = SelectedReason;
            _detailLabel.Text = reason != null && reason.RequiresDetail
                ? "Detail (required for Other)"
                : "Detail (optional, for example the instruction that the pilot did not follow)";
            UpdatePreview();
        }

        // The CID and flight data must belong to the callsign in the box, so look them up again when it changes.
        private void OnCallsignChanged()
        {
            string callsign = MessageComposer.Clean(_callsign.Text).ToUpperInvariant();
            bool hadTimes = _pilot.ContactMeUtc.Count > 0;

            if (string.Equals(callsign, _record.Callsign ?? string.Empty, StringComparison.OrdinalIgnoreCase))
            {
                _pilot = _record;
            }
            else
            {
                var found = callsign.Length == 0 ? null : _findPilot?.Invoke(callsign);
                _pilot = _record.Clone();
                _pilot.PilotCid = found?.Cid;
                _pilot.PilotName = found?.Name;
                _pilot.AircraftType = found?.AircraftType;
                _pilot.Departure = found?.Departure;
                _pilot.Destination = found?.Destination;
                _pilot.ContactMeUtc = _contactMes?.Invoke(callsign).ToList() ?? new List<DateTime>();
            }

            _flightInfo.Text = FlightInfoText(_pilot, callsign);
            if (hadTimes || _pilot.ContactMeUtc.Count > 0) _actions[ActionsTaken.ContactMeSent].Checked = _pilot.ContactMeUtc.Count > 0;
            ShowContactMes();
            UpdatePreview();
            FillCid();
        }

        // vatSys does not know the CID, so it comes from the VATSIM data feed, which can arrive after the form opens.
        private void FillCid()
        {
            if (_cids == null || !string.IsNullOrEmpty(_pilot.PilotCid)) return;
            string callsign = MessageComposer.Clean(_callsign.Text).ToUpperInvariant();
            string cid = _cids.Find(callsign);
            if (cid == null) return;

            _pilot.PilotCid = cid;
            _flightInfo.Text = FlightInfoText(_pilot, callsign);
            UpdatePreview();
        }

        private void OnCidsRefreshed()
        {
            if (IsDisposed || !IsHandleCreated) return;
            try { BeginInvoke((Action)FillCid); } catch (InvalidOperationException) { /* The form closed. */ }
        }

        // Times that vatSys sent are facts, so the box shows them and cannot be cleared.
        private void ShowContactMes()
        {
            var box = _actions[ActionsTaken.ContactMeSent];
            var times = _pilot.ContactMeUtc;
            box.AutoCheck = times.Count == 0;
            if (times.Count > 0) box.Checked = true;
            box.Text = times.Count == 0 ? "Contact me sent"
                : "Contact me sent " + MessageComposer.FormatTime(times[times.Count - 1]) + (times.Count > 1 ? " (x" + times.Count + ")" : string.Empty);
        }

        private WallopRecord BuildRecord()
        {
            var r = _pilot.Clone();
            r.Callsign = MessageComposer.Clean(_callsign.Text).ToUpperInvariant();
            r.ReasonCode = SelectedReason?.Code;
            r.Detail = MessageComposer.Clean(_detail.Text);
            r.Actions = _actions.Where(a => a.Value.Checked).Aggregate(ActionsTaken.None, (acc, a) => acc | a.Key);
            return r;
        }

        private void UpdatePreview()
        {
            var r = BuildRecord();
            if (string.IsNullOrEmpty(r.ReasonCode))
            {
                _preview.Text = "Select a reason.";
                _count.Text = string.Empty;
                return;
            }

            string text = MessageComposer.BuildWallopText(r);
            _preview.Text = text;
            _count.Text = text.Length + " / " + MessageComposer.MaxWallopLength;
            _error.Text = string.Empty;
        }

        private void Finish(WallopFormChoice choice)
        {
            var r = BuildRecord();
            string problem = Validate(r);
            if (problem != null)
            {
                _error.Text = problem;
                return;
            }

            Result = r;
            Choice = choice;
            Close(); // The forms are modeless, so DialogResult would not close them.
        }

        /// <summary>Returns a message if the record is not complete, or null.</summary>
        public static string Validate(WallopRecord r)
        {
            if (string.IsNullOrWhiteSpace(r.Callsign)) return "Type the callsign of the pilot.";
            if (string.IsNullOrWhiteSpace(r.ReasonCode)) return "Select a reason.";
            if (r.Reason.RequiresDetail && string.IsNullOrWhiteSpace(r.Detail)) return "Type a detail. The reason \"Other\" needs a detail.";
            return null;
        }

        private static string FlightInfoText(WallopRecord r, string callsign)
        {
            string flight = MessageComposer.FlightDescription(r);
            string name = MessageComposer.Clean(r.PilotName);
            if (flight.Length == 0 && name.Length == 0)
            {
                return string.IsNullOrWhiteSpace(callsign) ? "No flight data. Type the callsign." : "No flight data for this callsign.";
            }

            return name.Length > 0 ? flight + (flight.Length > 0 ? "  |  " : string.Empty) + name : flight;
        }
    }
}
