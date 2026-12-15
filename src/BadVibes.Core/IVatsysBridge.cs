using System;
using System.Collections.Generic;
using System.Windows.Forms;

namespace BadVibes.Core
{
    public enum BridgeResult
    {
        /// <summary>The window is open and has the text in it.</summary>
        Prefilled,

        /// <summary>The window is open but empty. The controller must paste the text.</summary>
        OpenedOnly,

        /// <summary>The window did not open.</summary>
        Failed,
    }

    /// <summary>Pilot data copied into a new wallop.</summary>
    public sealed class PilotInfo
    {
        public string Callsign { get; set; }
        public string Cid { get; set; }
        public string Name { get; set; }
        public string AircraftType { get; set; }
        public string Departure { get; set; }
        public string Destination { get; set; }
    }

    /// <summary>
    /// What BadVibes needs from vatSys. Keeping this behind an interface lets the core,
    /// the tests and the screenshot renderer run without vatSys.
    /// Implementations must never send anything: the controller always clicks Send or presses Enter.
    /// </summary>
    public interface IVatsysBridge
    {
        /// <summary>Owner for BadVibes windows, so they stay in front of vatSys. May be null.</summary>
        IWin32Window OwnerWindow { get; }

        string MyCallsign { get; }

        IReadOnlyList<string> GetOnlineSupervisors();

        /// <summary>The data of the online pilot with this callsign, or null.</summary>
        PilotInfo FindPilot(string callsign);

        /// <summary>Selects the pilot and opens the vatSys Request Supervisor window with the text.</summary>
        BridgeResult OpenRequestSupervisor(string pilotCallsign, string wallopText);

        /// <summary>Opens the private chat with the callsign, with the text ready to send.</summary>
        BridgeResult OpenPrivateChat(string callsign, string text);

        /// <summary>Shows a notice to the controller.</summary>
        void ShowMessage(string text);

        /// <summary>Opens a web page in the default browser.</summary>
        void OpenUrl(string url);

        void ReportError(Exception ex);
    }
}
