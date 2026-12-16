using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using BadVibes.Core.UI;

namespace BadVibes.Core
{
    /// <summary>
    /// Connects the windows, the store and vatSys. All methods must run on the user interface thread.
    /// </summary>
    public sealed class BadVibesController
    {
        /// <summary>Every summary starts with this text. BadVibes uses it to see that a summary was sent.</summary>
        public const string SummaryPrefix = "BadVibes summary";

        /// <summary>One supervisor prompt per supervisor in this time, so a chat does not open a prompt per message.</summary>
        private static readonly TimeSpan PromptQuietTime = TimeSpan.FromMinutes(2);

        /// <summary>The start of the text that the vatSys "Contact Me" menu sends.</summary>
        private const string ContactMePrefix = "Please contact me on ";

        /// <summary>An older "contact me" is from an earlier event, so a new wallop does not include it.</summary>
        private static readonly TimeSpan ContactMeMemory = TimeSpan.FromHours(2);

        private readonly IVatsysBridge _bridge;
        private readonly CidDirectory _cids;
        private readonly Func<DateTime> _clock;
        private readonly Dictionary<string, RecordForm> _recordForms = new Dictionary<string, RecordForm>();
        private readonly Dictionary<string, DateTime> _lastPrompt = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, List<DateTime>> _contactMes = new Dictionary<string, List<DateTime>>(StringComparer.OrdinalIgnoreCase);
        private LogForm _logForm;
        private WallopForm _newForm;
        private BriefSupervisorForm _briefForm;

        // The summary the controller is about to send, and the records it covers.
        private string _pendingBriefSupervisor;
        private IReadOnlyList<string> _pendingBriefIds;

        public BadVibesController(WallopStore store, BadVibesSettings settings, IVatsysBridge bridge, Func<DateTime> clock = null, CidDirectory cids = null)
        {
            Store = store;
            Settings = settings;
            _bridge = bridge;
            _cids = cids;
            _clock = clock ?? (() => DateTime.UtcNow);
        }

        public WallopStore Store { get; }

        public BadVibesSettings Settings { get; }

        /// <summary>
        /// Opens a new wallop for the pilot. If the pilot already has an open wallop, opens that record instead,
        /// so the controller adds an update rather than a duplicate wallop.
        /// </summary>
        public void ShowNewWallop(PilotInfo pilot)
        {
            var existing = Store.FindOpen(pilot?.Callsign);
            if (existing != null)
            {
                ShowRecord(existing.Id);
                return;
            }

            if (Reactivate(_newForm)) return;

            var draft = new WallopRecord
            {
                Callsign = pilot?.Callsign,
                PilotCid = pilot?.Cid,
                PilotName = pilot?.Name,
                AircraftType = pilot?.AircraftType,
                Departure = pilot?.Departure,
                Destination = pilot?.Destination,
                ControllerCallsign = _bridge.MyCallsign,
            };
            AddContactMes(draft);
            _newForm = new WallopForm(draft, LookUpPilot, RecentContactMes, _cids);
            _newForm.FormClosed += (s, e) =>
            {
                var form = (WallopForm)s;
                if (form.Choice == WallopFormChoice.Cancel) return;

                var record = form.Result;
                record.CreatedUtc = _clock();
                AddContactMes(record); // A "contact me" can go out while the form is open.
                Store.Save(record);

                switch (form.Choice)
                {
                    case WallopFormChoice.Wallop:
                        StartWallop(record.Id);
                        break;
                    case WallopFormChoice.PilotFeedback:
                        // Education only: no supervisor and nothing to track, so close the record. It stays in the log.
                        StartPilotFeedback(record.Id);
                        CloseRecord(record.Id);
                        break;
                    default:
                        ShowRecord(record.Id);
                        break;
                }
            };
            Show(_newForm);
        }

        /// <summary>Copies the wallop text and opens the vatSys Request Supervisor window with it.</summary>
        public void StartWallop(string id)
        {
            var record = Store.Get(id);
            if (record == null) return;

            Store.Update(id, r =>
            {
                // After a briefing, a second wallop is an update, so the supervisor sees it in the next summary.
                if (r.Status == WallopStatus.SupervisorBriefed) r.AddUpdate("Controller walloped again", automatic: true, timeUtc: _clock());
                else r.Status = WallopStatus.WallopPending;
            });

            string text = MessageComposer.BuildWallopText(record);
            CopyToClipboard(text);
            switch (CallBridge(() => _bridge.OpenRequestSupervisor(record.Callsign, text)))
            {
                case BridgeResult.OpenedOnly:
                    Notify("The wallop text is on the clipboard.\n\nIn Supervisor Help, click \"Message To SUP\", press Ctrl+V, then click Send.");
                    break;
                case BridgeResult.Failed:
                    Notify("BadVibes could not open the Request Supervisor window. vatSys must be connected to the network.\n\nThe wallop text is on the clipboard. Select Messages > Request Supervisor..., press Ctrl+V, then click Send.");
                    break;
            }
        }

        /// <summary>
        /// Copies the facts of the record and opens the VATSIM Pilot Feedback System. The system has no public API
        /// or prefill, so the controller pastes the text into its form.
        /// </summary>
        public void StartPilotFeedback(string id)
        {
            var record = Store.Get(id);
            if (record == null) return;

            CopyToClipboard(MessageComposer.BuildFeedbackText(record));
            try
            {
                _bridge.OpenUrl(Settings.PilotFeedbackUrl);
            }
            catch (Exception ex)
            {
                _bridge.ReportError(ex);
            }

            Store.Update(id, r => r.AddUpdate("Pilot feedback text copied and the feedback system opened", automatic: true, timeUtc: _clock()));
            Notify("The pilot feedback text is on the clipboard.\n\nIn the Pilot Feedback System, paste it with Ctrl+V. Check it before you submit.");
        }

        public void ShowRecord(string id)
        {
            if (_recordForms.TryGetValue(id, out var open) && Reactivate(open)) return;

            var form = new RecordForm(this, id);
            _recordForms[id] = form;
            form.FormClosed += (s, e) => _recordForms.Remove(id);
            Show(form);
        }

        public void ShowLog()
        {
            if (Reactivate(_logForm)) return;
            _logForm = new LogForm(this);
            Show(_logForm);
        }

        /// <param name="supervisorCallsign">Supervisor to brief, or null to let the controller choose.</param>
        /// <param name="contactMessage">Why the form opened by itself, or null if the controller opened it.</param>
        /// <param name="onlyRecordId">Preselect only this record, or null to preselect every record that needs a briefing.</param>
        public void ShowBriefSupervisor(string supervisorCallsign, string contactMessage, string onlyRecordId)
        {
            var records = Store.GetOpen().Where(r => r.Status != WallopStatus.Draft || r.Id == onlyRecordId).ToList();
            if (records.Count == 0)
            {
                Notify("You have no open wallops to brief.");
                return;
            }

            if (Reactivate(_briefForm)) return;

            IReadOnlyList<string> supervisors;
            try
            {
                supervisors = _bridge.GetOnlineSupervisors();
            }
            catch (Exception ex)
            {
                _bridge.ReportError(ex);
                supervisors = new string[0];
            }

            _briefForm = new BriefSupervisorForm(records, supervisors, supervisorCallsign, contactMessage, onlyRecordId, _clock);
            _briefForm.FormClosed += (s, e) =>
            {
                var form = (BriefSupervisorForm)s;
                if (form.Choice == BriefChoice.NotNow) return;

                CopyToClipboard(form.SummaryText);
                _pendingBriefSupervisor = form.SupervisorCallsign;
                _pendingBriefIds = form.SelectedRecordIds;
                if (form.Choice != BriefChoice.OpenChat) return;

                switch (CallBridge(() => _bridge.OpenPrivateChat(form.SupervisorCallsign, form.SummaryText)))
                {
                    case BridgeResult.OpenedOnly:
                        Notify("The summary is on the clipboard.\n\nIn the chat with " + form.SupervisorCallsign + ", press Ctrl+V, then press Enter.");
                        break;
                    case BridgeResult.Failed:
                        Notify("BadVibes could not open the chat. The summary is on the clipboard.\n\nOpen a private chat with " + form.SupervisorCallsign + ", press Ctrl+V, then press Enter.");
                        break;
                }
            };
            Show(_briefForm);
        }

        public void AddUpdate(string id, string text) =>
            Store.Update(id, r => r.AddUpdate(MessageComposer.Clean(text), timeUtc: _clock()));

        public void CloseRecord(string id) =>
            Store.Update(id, r =>
            {
                r.Status = WallopStatus.Closed;
                r.ClosedUtc = _clock();
                _contactMes.Remove(r.Callsign ?? string.Empty); // Do not carry them into a later wallop.
            });

        /// <summary>The "contact me" times for the callsign that are still recent, oldest first.</summary>
        private IReadOnlyList<DateTime> RecentContactMes(string callsign)
        {
            DateTime cutoff = _clock() - ContactMeMemory;
            return _contactMes.TryGetValue((callsign ?? string.Empty).Trim(), out var times)
                ? times.Where(t => t >= cutoff).ToList()
                : new List<DateTime>();
        }

        private void AddContactMes(WallopRecord record)
        {
            var times = RecentContactMes(record.Callsign);
            if (times.Count == 0) return;
            record.ContactMeUtc = times.ToList();
            record.Actions |= ActionsTaken.ContactMeSent;
        }

        private void NoteContactMe(string callsign)
        {
            DateTime now = _clock();
            if (!_contactMes.TryGetValue(callsign, out var times)) _contactMes[callsign] = times = new List<DateTime>();
            times.Add(now);

            var open = Store.FindOpen(callsign);
            if (open == null) return;
            Store.Update(open.Id, r =>
            {
                r.ContactMeUtc.Add(now);
                r.Actions |= ActionsTaken.ContactMeSent;
            });
        }

        private PilotInfo LookUpPilot(string callsign)
        {
            try
            {
                return _bridge.FindPilot(callsign);
            }
            catch (Exception ex)
            {
                _bridge.ReportError(ex);
                return null;
            }
        }

        /// <summary>
        /// Called for each private message. A message from a supervisor opens the brief form if there is something to brief.
        /// A sent summary marks its records as briefed.
        /// </summary>
        public void OnPrivateMessage(string otherCallsign, string text, bool sentByMe)
        {
            if (string.IsNullOrWhiteSpace(otherCallsign)) return;

            if (sentByMe)
            {
                if (text != null && text.StartsWith(ContactMePrefix, StringComparison.OrdinalIgnoreCase)) NoteContactMe(otherCallsign.Trim());
                MarkBriefed(otherCallsign, text ?? string.Empty);
                return;
            }

            if (!Settings.PromptOnSupervisorContact || !IsSupervisor(otherCallsign)) return;

            int count = Store.GetOpen().Count(r => r.NeedsBriefing);
            DateTime now = _clock();
            bool promptedRecently = _lastPrompt.TryGetValue(otherCallsign, out var last) && now - last < PromptQuietTime;
            if (count == 0 || promptedRecently || (_briefForm != null && !_briefForm.IsDisposed)) return;

            _lastPrompt[otherCallsign] = now;
            string supervisor = otherCallsign.ToUpperInvariant();
            ShowBriefSupervisor(supervisor,
                $"{supervisor} sent you a private message at {MessageComposer.FormatTime(now)}. "
                + (count == 1 ? "1 wallop is not briefed yet." : $"{count} wallops are not briefed yet.")
                + " Check the summary, then click \"Open chat with summary\".",
                null);
        }

        /// <summary>Called for each system message. vatSys shows a sent wallop as "(WALLOP) text".</summary>
        public void OnSystemMessage(string text, bool sentByMe)
        {
            if (!sentByMe || text == null || text.IndexOf("WALLOP", StringComparison.OrdinalIgnoreCase) < 0) return;

            // The wallop text starts with the callsign, so the callsign identifies the record.
            foreach (var r in Store.GetOpen().Where(r => r.Status == WallopStatus.WallopPending
                                                         && text.IndexOf(r.Callsign, StringComparison.OrdinalIgnoreCase) >= 0))
            {
                Store.Update(r.Id, x =>
                {
                    x.Status = WallopStatus.WallopSent;
                    x.WallopSentUtc = _clock();
                });
            }
        }

        public void OnPilotDisconnected(string callsign)
        {
            if (Settings.NoteWhenPilotDisconnects && Store.HasOpen(callsign))
            {
                Store.AddAutomaticUpdate(callsign, "Pilot disconnected from the network");
            }
        }

        /// <summary>True if the callsign ends with a supervisor suffix, or vatSys lists it with a supervisor rating.</summary>
        public bool IsSupervisor(string callsign)
        {
            if (Settings.SupervisorCallsignSuffixes.Any(s => s.Length > 0 && callsign.EndsWith(s, StringComparison.OrdinalIgnoreCase)))
            {
                return true;
            }

            try
            {
                return _bridge.GetOnlineSupervisors().Contains(callsign, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                _bridge.ReportError(ex);
                return false;
            }
        }

        private void MarkBriefed(string to, string text)
        {
            if (_pendingBriefIds == null || !text.TrimStart().StartsWith(SummaryPrefix, StringComparison.OrdinalIgnoreCase)) return;

            // An empty supervisor means "Copy summary" was used, so accept the first summary sent to anyone.
            if (_pendingBriefSupervisor.Length > 0 && !string.Equals(_pendingBriefSupervisor, to, StringComparison.OrdinalIgnoreCase)) return;

            foreach (string id in _pendingBriefIds)
            {
                Store.Update(id, r =>
                {
                    if (!r.IsOpen) return;
                    r.Status = WallopStatus.SupervisorBriefed;
                    r.SupervisorCallsign = to.ToUpperInvariant();
                    r.BriefedUtc = _clock();
                });
            }

            _pendingBriefIds = null;
        }

        private BridgeResult CallBridge(Func<BridgeResult> call)
        {
            try
            {
                return call();
            }
            catch (Exception ex)
            {
                _bridge.ReportError(ex);
                return BridgeResult.Failed;
            }
        }

        private static bool Reactivate(Form form)
        {
            if (form == null || form.IsDisposed) return false;
            form.Activate();
            return true;
        }

        private void Show(Form form)
        {
            if (_bridge.OwnerWindow != null) form.Show(_bridge.OwnerWindow);
            else form.Show();

            // Activate again after the vatSys menu has closed, so the number keys work at once. The offline vatSys test
            // could not prove that this works (docs/known-issues.md).
            var timer = new Timer { Interval = 200 };
            timer.Tick += (s, e) =>
            {
                timer.Dispose();
                if (!form.IsDisposed) form.Activate();
            };
            timer.Start();
        }

        private void Notify(string text) => _bridge.ShowMessage(text);

        private void CopyToClipboard(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            try
            {
                Clipboard.SetText(text);
            }
            catch (Exception ex)
            {
                // Another program can hold the clipboard open for a moment.
                _bridge.ReportError(new Exception("BadVibes could not copy to the clipboard. " + ex.Message, ex));
            }
        }
    }
}
