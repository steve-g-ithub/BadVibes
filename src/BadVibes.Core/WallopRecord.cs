using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace BadVibes.Core
{
    public enum WallopStatus
    {
        Draft = 0,

        /// <summary>BadVibes opened the vatSys Request Supervisor window. The controller has not clicked Send yet.</summary>
        WallopPending = 1,

        /// <summary>vatSys reported the wallop as sent.</summary>
        WallopSent = 2,

        /// <summary>The controller sent the summary to a supervisor.</summary>
        SupervisorBriefed = 3,

        Closed = 4,
    }

    /// <summary>What the controller did before the wallop. Included in the wallop text and the summary.</summary>
    [Flags]
    public enum ActionsTaken
    {
        None = 0,
        InstructionRepeated = 1,
        ContactMeSent = 2,
        TextMessageSent = 4,
        TrafficInformationGiven = 8,
        PilotAcknowledgedThenIgnored = 16,
    }

    public static class WallopStatusText
    {
        public static string Describe(WallopStatus status) => status switch
        {
            WallopStatus.WallopPending => "Wallop not sent yet",
            WallopStatus.WallopSent => "Wallop sent",
            WallopStatus.SupervisorBriefed => "Supervisor briefed",
            _ => status.ToString(),
        };
    }

    [DataContract]
    public sealed class WallopUpdate
    {
        [DataMember(Order = 1)] public DateTime TimeUtc { get; set; }
        [DataMember(Order = 2)] public string Text { get; set; }

        /// <summary>True if BadVibes added the note, for example when the pilot disconnects.</summary>
        [DataMember(Order = 3)] public bool Automatic { get; set; }
    }

    [DataContract]
    public sealed class WallopRecord
    {
        public WallopRecord()
        {
            Id = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
            CreatedUtc = DateTime.UtcNow;
            Updates = new List<WallopUpdate>();
            ContactMeUtc = new List<DateTime>();
        }

        [DataMember(Order = 1)] public string Id { get; set; }
        [DataMember(Order = 2)] public DateTime CreatedUtc { get; set; }
        [DataMember(Order = 3)] public string Callsign { get; set; }
        [DataMember(Order = 4)] public string PilotCid { get; set; }
        [DataMember(Order = 5)] public string PilotName { get; set; }
        [DataMember(Order = 6)] public string AircraftType { get; set; }
        [DataMember(Order = 7)] public string Departure { get; set; }
        [DataMember(Order = 8)] public string Destination { get; set; }
        [DataMember(Order = 9)] public string ReasonCode { get; set; }
        [DataMember(Order = 10)] public string Detail { get; set; }
        [DataMember(Order = 11)] public ActionsTaken Actions { get; set; }
        [DataMember(Order = 12)] public WallopStatus Status { get; set; }
        [DataMember(Order = 13)] public DateTime? WallopSentUtc { get; set; }
        [DataMember(Order = 14)] public string SupervisorCallsign { get; set; }
        [DataMember(Order = 15)] public DateTime? BriefedUtc { get; set; }
        [DataMember(Order = 16)] public DateTime? ClosedUtc { get; set; }
        [DataMember(Order = 17)] public string ControllerCallsign { get; set; }
        [DataMember(Order = 18)] public List<WallopUpdate> Updates { get; set; }

        /// <summary>When the controller sent "contact me" messages to the pilot, oldest first. Empty if none were seen.</summary>
        [DataMember(Order = 19)] public List<DateTime> ContactMeUtc { get; set; }

        public WallopReason Reason => WallopReason.FromCode(ReasonCode);

        public bool IsOpen => Status != WallopStatus.Closed;

        /// <summary>
        /// True if a supervisor should get this record: it was walloped and either nobody was briefed,
        /// or there are updates after the last briefing.
        /// </summary>
        public bool NeedsBriefing
        {
            get
            {
                if (!IsOpen || Status == WallopStatus.Draft) return false;
                if (Status != WallopStatus.SupervisorBriefed) return true;
                return BriefedUtc.HasValue
                    && (Updates.Any(u => u.TimeUtc > BriefedUtc.Value) || ContactMeUtc.Any(t => t > BriefedUtc.Value));
            }
        }

        public void AddUpdate(string text, bool automatic = false, DateTime? timeUtc = null)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            Updates.Add(new WallopUpdate { TimeUtc = timeUtc ?? DateTime.UtcNow, Text = text.Trim(), Automatic = automatic });
        }

        /// <summary>Deep copy. The store hands out copies so that callers cannot change its records without a lock.</summary>
        public WallopRecord Clone()
        {
            var copy = (WallopRecord)MemberwiseClone();
            copy.Updates = Updates.Select(u => new WallopUpdate { TimeUtc = u.TimeUtc, Text = u.Text, Automatic = u.Automatic }).ToList();
            copy.ContactMeUtc = ContactMeUtc.ToList();
            return copy;
        }

        // A file can have "Updates": null, and files from 0.1.0 have no ContactMeUtc.
        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            Updates = Updates ?? new List<WallopUpdate>();
            ContactMeUtc = ContactMeUtc ?? new List<DateTime>();
        }
    }
}
