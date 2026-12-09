using System;
using System.Collections.Generic;
using System.Linq;

namespace BadVibes.Core
{
    /// <summary>
    /// A wallop reason, keyed to a section of the VATSIM Code of Conduct so the supervisor can see the rule at once.
    /// Sections are from the Code of Conduct revision 2026.2 (22 September 2026): https://vatsim.net/docs/policy/code-of-conduct
    /// </summary>
    public sealed class WallopReason
    {
        public const string OtherCode = "OTHER";

        private WallopReason(string code, string coc, string label, bool requiresDetail = false)
        {
            Code = code;
            CocSection = coc;
            Label = label;
            RequiresDetail = requiresDetail;
        }

        /// <summary>Stable identifier saved in the log. Do not change existing codes.</summary>
        public string Code { get; }

        /// <summary>Code of Conduct section, for example "B8(c)". Null for Other.</summary>
        public string CocSection { get; }

        public string Label { get; }

        public bool RequiresDetail { get; }

        /// <summary>The reason as it appears in the wallop and the summary, for example "CoC B14 Unable to fly ...".</summary>
        public string MessageText => CocSection == null ? Label : "CoC " + CocSection + " " + Label;

        /// <summary>
        /// The reasons in button order. Keys 1 to 9 select the first nine; 0 selects Other, which is always last.
        /// The order puts the most common controller reports first.
        /// </summary>
        public static IReadOnlyList<WallopReason> All { get; } = new[]
        {
            new WallopReason("B3_NO_RESPONSE", "B3", "Not responding to ATC or unattended"),
            new WallopReason("B8A_NOT_COMPLYING", "B8(a)", "Not complying with ATC instruction"),
            new WallopReason("B8C_UNABLE_AS_DIRECTED", "B8(c)", "Unable to fly as directed"),
            new WallopReason("B14_CHARTS", "B14", "Unable to fly IFR per current charts"),
            new WallopReason("B8B_INFRINGEMENT", "B8(b)", "Airspace infringement"),
            new WallopReason("B1_CONNECT_RUNWAY", "B1", "Connected on a runway or taxiway"),
            new WallopReason("B2_B9_PAUSE_SIMRATE", "B2/B9", "Paused or sim rate, not approved"),
            new WallopReason("B6_UNLAWFUL", "B6", "Simulated hijack or unlawful act"),
            new WallopReason("A1_A16_CONDUCT", "A1/A16", "Abusive conduct, frequency misuse"),
            new WallopReason(OtherCode, null, "Other (type a reason)", requiresDetail: true),
        };

        public static WallopReason FromCode(string code) =>
            All.FirstOrDefault(r => string.Equals(r.Code, code, StringComparison.OrdinalIgnoreCase)) ?? All.Last();

        /// <summary>The key that selects this reason: "1" to "9", or "0" for Other.</summary>
        public string Shortcut
        {
            get
            {
                int index = ((IList<WallopReason>)All).IndexOf(this);
                return Code == OtherCode ? "0" : (index + 1).ToString();
            }
        }

        public override string ToString() => Label;
    }
}
