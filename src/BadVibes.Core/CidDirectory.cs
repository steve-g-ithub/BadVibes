using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading.Tasks;

namespace BadVibes.Core
{
    /// <summary>
    /// Finds the CID of an online pilot. vatSys does not keep the CID of a pilot, because the network
    /// protocol does not send it, so this reads the public VATSIM data feed.
    /// The feed is a plain GET with no user data in it. A failed request leaves the CID empty and never throws.
    /// </summary>
    public sealed class CidDirectory
    {
        public const string FeedUrl = "https://data.vatsim.net/v3/vatsim-data.json";

        private static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);

        private readonly Func<Stream> _open;
        private readonly Func<DateTime> _clock;
        private readonly object _lock = new object();
        private Dictionary<string, string> _cids = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private DateTime _lastAttempt = DateTime.MinValue;
        private bool _busy;

        /// <param name="open">Opens the feed. Null reads the VATSIM data feed. Tests pass their own.</param>
        public CidDirectory(Func<Stream> open = null, Func<DateTime> clock = null)
        {
            _open = open ?? OpenFeed;
            _clock = clock ?? (() => DateTime.UtcNow);
        }

        /// <summary>Raised on a background thread when the list has been read, successfully or not.</summary>
        public event Action Refreshed;

        /// <summary>
        /// The CID for the callsign, or null. Never waits for the network. If the list is old or empty,
        /// this starts a new read, and Refreshed is raised when it is done.
        /// </summary>
        public string Find(string callsign)
        {
            if (string.IsNullOrWhiteSpace(callsign)) return null;

            lock (_lock)
            {
                bool stale = !_busy && _clock() - _lastAttempt >= MaxAge;
                if (stale)
                {
                    _busy = true;
                    _lastAttempt = _clock();
                    Task.Run(() => Refresh());
                }

                _cids.TryGetValue(callsign.Trim(), out string cid);
                return cid;
            }
        }

        private void Refresh()
        {
            try
            {
                Dictionary<string, string> read;
                using (var stream = _open())
                {
                    read = Parse(stream);
                }

                lock (_lock) _cids = read;
            }
            catch
            {
                // Keep the old list. The CID stays empty if there never was one.
            }
            finally
            {
                lock (_lock) _busy = false;
                try { Refreshed?.Invoke(); } catch { /* A listener must not stop the directory. */ }
            }
        }

        internal static Dictionary<string, string> Parse(Stream stream)
        {
            var feed = (Feed)new DataContractJsonSerializer(typeof(Feed)).ReadObject(stream);
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (feed?.Pilots == null) return result;
            foreach (var p in feed.Pilots)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.Callsign) || p.Cid <= 0) continue;
                result[p.Callsign.Trim()] = p.Cid.ToString();
            }

            return result;
        }

        private static Stream OpenFeed()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(FeedUrl);
            request.Timeout = 10000;
            request.UserAgent = "BadVibes-vatSys-plugin";
            request.AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate;
            using (var response = request.GetResponse())
            using (var body = response.GetResponseStream())
            {
                var copy = new MemoryStream();
                body.CopyTo(copy);
                copy.Position = 0;
                return copy;
            }
        }

        // Only the two fields that BadVibes needs. The serialiser ignores everything else in the feed.
        [DataContract]
        private sealed class Feed
        {
            [DataMember(Name = "pilots")] public List<FeedPilot> Pilots { get; set; }
        }

        [DataContract]
        private sealed class FeedPilot
        {
            [DataMember(Name = "callsign")] public string Callsign { get; set; }
            [DataMember(Name = "cid")] public long Cid { get; set; }
        }
    }
}
