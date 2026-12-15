using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace BadVibes.Core
{
    /// <summary>
    /// Makes the text for the wallop and for the supervisor summary.
    /// </summary>
    public static class MessageComposer
    {
        /// <summary>
        /// Maximum length of the wallop text. vatSys sends the wallop as one line.
        /// A short wallop is easier for a supervisor to read in their list.
        /// </summary>
        public const int MaxWallopLength = 240;

        public static string FormatTime(DateTime utc)
        {
            return utc.ToUniversalTime().ToString("HHmm", CultureInfo.InvariantCulture) + "Z";
        }

        /// <summary>
        /// Makes the wallop text. vatSys changes a colon to a space in a wallop, so this text has no colons.
        /// </summary>
        public static string BuildWallopText(WallopRecord record)
        {
            if (record == null)
            {
                throw new ArgumentNullException(nameof(record));
            }

            var sb = new StringBuilder();
            sb.Append(Clean(record.Callsign).ToUpperInvariant());

            string flight = FlightDescription(record);
            if (flight.Length > 0)
            {
                sb.Append(" (").Append(flight).Append(')');
            }

            sb.Append(' ').Append(ReasonText(record));

            string actions = ActionsText(record.Actions, record.ContactMeUtc);
            if (actions.Length > 0)
            {
                sb.Append(". Done - ").Append(actions);
            }

            return Truncate(NoColons(sb.ToString()), MaxWallopLength);
        }

        /// <summary>
        /// Makes one summary line for a supervisor, for all of the given records.
        /// The controller can paste this line into the private chat with the supervisor.
        /// </summary>
        public static string BuildSupervisorSummary(IEnumerable<WallopRecord> records, DateTime nowUtc)
        {
            var list = (records ?? Enumerable.Empty<WallopRecord>()).Where(r => r != null).ToList();
            if (list.Count == 0)
            {
                return string.Empty;
            }

            var parts = list.Select(BuildRecordSummary).ToList();
            string header = list.Count == 1
                ? "BadVibes summary " + FormatTime(nowUtc) + " - "
                : "BadVibes summary " + FormatTime(nowUtc) + " (" + list.Count + " reports) - ";

            return header + string.Join(" || ", parts);
        }

        /// <summary>Makes the summary text for one record.</summary>
        public static string BuildRecordSummary(WallopRecord record)
        {
            var sb = new StringBuilder();
            sb.Append(Clean(record.Callsign).ToUpperInvariant());

            string flight = FlightDescription(record);
            if (flight.Length > 0)
            {
                sb.Append(" (").Append(flight).Append(')');
            }

            sb.Append(". Reason: ").Append(ReasonText(record)).Append('.');

            string actions = ActionsText(record.Actions, record.ContactMeUtc);
            if (actions.Length > 0)
            {
                sb.Append(" Actions: ").Append(actions).Append('.');
            }

            sb.Append(" First report ").Append(FormatTime(record.CreatedUtc));
            if (record.WallopSentUtc.HasValue)
            {
                sb.Append(", wallop ").Append(FormatTime(record.WallopSentUtc.Value));
            }

            sb.Append('.');

            var updates = (record.Updates ?? new List<WallopUpdate>()).OrderBy(u => u.TimeUtc).ToList();
            if (updates.Count > 0)
            {
                sb.Append(" Updates: ");
                sb.Append(string.Join("; ", updates.Select(u => FormatTime(u.TimeUtc) + " " + Clean(u.Text))));
                sb.Append('.');
            }

            return sb.ToString();
        }

        /// <summary>
        /// Text for the VATSIM Pilot Feedback System. Facts only, one item per line, because the PFS policy
        /// asks for descriptions "limited to facts and devoid of opinions".
        /// </summary>
        public static string BuildFeedbackText(WallopRecord record)
        {
            string flight = FlightDescription(record);
            var lines = new List<string>
            {
                "Pilot: " + Clean(record.Callsign).ToUpperInvariant() + (flight.Length > 0 ? " (" + flight + ")" : string.Empty),
                "Date and time: " + record.CreatedUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " " + FormatTime(record.CreatedUtc),
            };

            if (!string.IsNullOrWhiteSpace(record.ControllerCallsign)) lines.Add("Reported by: " + Clean(record.ControllerCallsign));
            lines.Add("Code of Conduct: " + ReasonText(record));

            string actions = ActionsText(record.Actions, record.ContactMeUtc);
            if (actions.Length > 0) lines.Add("ATC actions: " + actions);

            foreach (var u in (record.Updates ?? new List<WallopUpdate>()).OrderBy(u => u.TimeUtc))
            {
                lines.Add(FormatTime(u.TimeUtc) + ": " + Clean(u.Text));
            }

            if (record.WallopSentUtc.HasValue) lines.Add("Supervisor requested (wallop) at " + FormatTime(record.WallopSentUtc.Value));
            return string.Join(Environment.NewLine, lines);
        }

        public static string FlightDescription(WallopRecord record)
        {
            var bits = new List<string>();
            if (!string.IsNullOrWhiteSpace(record.AircraftType))
            {
                bits.Add(Clean(record.AircraftType).ToUpperInvariant());
            }

            string dep = Clean(record.Departure).ToUpperInvariant();
            string dest = Clean(record.Destination).ToUpperInvariant();
            if (dep.Length > 0 || dest.Length > 0)
            {
                bits.Add((dep.Length > 0 ? dep : "????") + "-" + (dest.Length > 0 ? dest : "????"));
            }

            if (!string.IsNullOrWhiteSpace(record.PilotCid))
            {
                bits.Add("CID " + Clean(record.PilotCid));
            }

            return string.Join(", ", bits);
        }

        public static string ReasonText(WallopRecord record)
        {
            var reason = record.Reason;
            string detail = Clean(record.Detail);

            if (reason.Code == WallopReason.OtherCode)
            {
                return detail.Length > 0 ? detail : "Other";
            }

            return detail.Length > 0 ? reason.MessageText + " - " + detail : reason.MessageText;
        }

        /// <summary>The actions as words. Contact me times show the last three, to keep the wallop short.</summary>
        public static string ActionsText(ActionsTaken actions, IReadOnlyList<DateTime> contactMeUtc = null)
        {
            var bits = new List<string>();
            if (actions.HasFlag(ActionsTaken.InstructionRepeated)) bits.Add("instruction repeated");
            if (contactMeUtc != null && contactMeUtc.Count > 0)
            {
                var times = contactMeUtc.OrderBy(t => t).Skip(Math.Max(0, contactMeUtc.Count - 3)).Select(FormatTime);
                bits.Add("contact me sent " + string.Join(" ", times));
            }
            else if (actions.HasFlag(ActionsTaken.ContactMeSent)) bits.Add("contact me sent");
            if (actions.HasFlag(ActionsTaken.TextMessageSent)) bits.Add("text message sent");
            if (actions.HasFlag(ActionsTaken.TrafficInformationGiven)) bits.Add("traffic information given");
            if (actions.HasFlag(ActionsTaken.PilotAcknowledgedThenIgnored)) bits.Add("pilot acknowledged then did not comply");
            return string.Join(", ", bits);
        }

        /// <summary>Removes line breaks and control characters, and makes runs of spaces into one space.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return string.Empty;
            }

            string noControl = Regex.Replace(text, @"\p{C}+", " ");
            return Regex.Replace(noControl, @"\s+", " ").Trim();
        }

        private static string NoColons(string text) => text.Replace(':', '-');

        private static string Truncate(string text, int max)
        {
            if (text.Length <= max)
            {
                return text;
            }

            return text.Substring(0, max - 3).TrimEnd() + "...";
        }
    }
}
