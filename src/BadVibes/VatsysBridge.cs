using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using BadVibes.Core;
using RossCarlson.Vatsim.Network;
using vatsys;

namespace BadVibes
{
    /// <summary>
    /// The link between BadVibes and vatSys.
    ///
    /// vatSys has no plugin API to send a wallop or a private message, so BadVibes drives the vatSys windows
    /// instead: it clicks the Request Supervisor menu item and fills the text boxes, found by control name.
    /// These names are not a public API and can change in a vatSys update. If they do, the controller
    /// pastes the text from the clipboard instead (see docs/future-roadmap.md).
    /// </summary>
    internal sealed class VatsysBridge : IVatsysBridge
    {
        // Control names in vatSys 0.4.
        private const string RequestSupervisorMenuItemName = "requestSupervisorToolStripMenuItem";
        private const string RequestSupervisorMenuItemText = "Request Supervisor...";
        private const string HelpWindowType = "vatsys.RequestHelpWindow";
        private const string HelpWindowTextBox = "textField";
        private const string ChatWindowType = "vatsys.ChatWindow";
        private const string ChatWindowTextBox = "messageBox";

        public IWin32Window OwnerWindow => FindForm("vatsys.MainForm");

        public string MyCallsign => Network.Callsign;

        public IReadOnlyList<string> GetOnlineSupervisors()
        {
            return (Network.GetOnlineATCs ?? new List<NetworkATC>())
                .Where(a => !string.IsNullOrEmpty(a?.Callsign) && a.Rating >= NetworkRating.SUP)
                .Select(a => a.Callsign.ToUpperInvariant())
                .Distinct()
                .OrderBy(c => c)
                .ToList();
        }

        public PilotInfo FindPilot(string callsign)
        {
            var pilot = Network.GetOnlinePilots?.FirstOrDefault(p => string.Equals(p.Callsign, callsign, StringComparison.OrdinalIgnoreCase));
            if (pilot == null) return null;

            var fdr = FDP2.GetFDRs.FirstOrDefault(f => string.Equals(f.Callsign, callsign, StringComparison.OrdinalIgnoreCase));
            return new PilotInfo
            {
                Callsign = pilot.Callsign,
                Cid = pilot.ID,
                Name = pilot.RealName,
                AircraftType = fdr?.AircraftType ?? pilot.AircraftType,
                Departure = fdr?.DepAirport,
                Destination = fdr?.DesAirport,
            };
        }

        public BridgeResult OpenRequestSupervisor(string pilotCallsign, string wallopText)
        {
            // Supervisor Help shows the selected pilot, so select the pilot of this wallop first.
            SelectPilot(pilotCallsign);

            var main = FindForm("vatsys.MainForm");
            var menuItem = main == null ? null : FindMenuItem(main);
            if (menuItem == null || !menuItem.Enabled)
            {
                return BridgeResult.Failed; // vatSys disables the item when it is not connected.
            }

            menuItem.PerformClick();
            var help = FindForm(HelpWindowType);
            if (help == null) return BridgeResult.Failed;
            return SetText(help, HelpWindowTextBox, wallopText) ? BridgeResult.Prefilled : BridgeResult.OpenedOnly;
        }

        public BridgeResult OpenPrivateChat(string callsign, string text)
        {
            MMI.OpenPMWindow(callsign);
            var chat = Application.OpenForms.Cast<Form>().FirstOrDefault(f =>
                f.GetType().FullName == ChatWindowType && string.Equals(RecipientOf(f), callsign, StringComparison.OrdinalIgnoreCase));
            return SetText(chat, ChatWindowTextBox, text) ? BridgeResult.Prefilled : BridgeResult.OpenedOnly;
        }

        public void ShowMessage(string text) =>
            MessageBox.Show(OwnerWindow, text, BadVibesPlugin.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);

        public void OpenUrl(string url) => System.Diagnostics.Process.Start(url);

        public void ReportError(Exception ex) => Errors.Add(ex, BadVibesPlugin.DisplayName);

        private static void SelectPilot(string callsign)
        {
            if (string.Equals(MMI.SelectedTrack?.GetFDR()?.Callsign, callsign, StringComparison.OrdinalIgnoreCase)) return;

            var fdr = FDP2.GetFDRs.FirstOrDefault(f => string.Equals(f.Callsign, callsign, StringComparison.OrdinalIgnoreCase));
            var track = fdr == null ? null : MMI.FindTrack(fdr);
            if (track != null) MMI.SelectOrDeselectTrack(track);
        }

        // ChatWindow is internal to vatSys. Recipient is a public field on it.
        private static string RecipientOf(Form chat) => chat.GetType().GetField("Recipient")?.GetValue(chat) as string;

        private static Form FindForm(string typeName) =>
            Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.GetType().FullName == typeName && f.Visible && !f.IsDisposed);

        /// <summary>Finds the menu item by name, then by text in case a vatSys update renames it.</summary>
        private static ToolStripItem FindMenuItem(Form main)
        {
            var strips = Descendants(main).OfType<ToolStrip>().ToList();
            return strips.SelectMany(s => s.Items.Find(RequestSupervisorMenuItemName, true)).FirstOrDefault()
                ?? strips.SelectMany(s => Flatten(s.Items)).FirstOrDefault(i => i.Text?.Trim() == RequestSupervisorMenuItemText);
        }

        private static IEnumerable<ToolStripItem> Flatten(ToolStripItemCollection items) =>
            items.Cast<ToolStripItem>().SelectMany(i => new[] { i }.Concat(i is ToolStripDropDownItem d ? Flatten(d.DropDownItems) : Enumerable.Empty<ToolStripItem>()));

        private static IEnumerable<Control> Descendants(Control root) =>
            root.Controls.Cast<Control>().SelectMany(c => new[] { c }.Concat(Descendants(c)));

        private static bool SetText(Form form, string controlName, string text)
        {
            var box = form?.Controls.Find(controlName, true).FirstOrDefault();
            if (box == null) return false;
            box.Text = text;
            box.Focus();
            return box.Text == text;
        }
    }
}
