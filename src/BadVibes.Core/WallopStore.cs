using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization.Json;
using System.Text;

namespace BadVibes.Core
{
    /// <summary>
    /// Thread-safe store of wallop records, saved to a JSON file after each change.
    /// Reads return copies. vatSys asks for label and strip items on its draw thread,
    /// so <see cref="HasOpen"/> reads an immutable index without taking the lock.
    /// </summary>
    public sealed class WallopStore
    {
        private readonly object _lock = new object();
        private readonly List<WallopRecord> _records = new List<WallopRecord>();
        private readonly TimeSpan _keepClosedFor;
        private volatile HashSet<string> _openCallsigns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        /// <param name="filePath">The JSON file, or null to keep records in memory only.</param>
        /// <param name="keepClosedFor">Closed records older than this are dropped on load.</param>
        public WallopStore(string filePath, TimeSpan keepClosedFor)
        {
            FilePath = filePath;
            _keepClosedFor = keepClosedFor;
        }

        public event EventHandler Changed;

        /// <summary>The file could not be read or written. The store keeps working in memory.</summary>
        public event EventHandler<Exception> StorageError;

        public string FilePath { get; }

        public void Load()
        {
            if (FilePath == null || !File.Exists(FilePath)) return;

            try
            {
                List<WallopRecord> loaded;
                using (var stream = File.OpenRead(FilePath))
                {
                    loaded = (List<WallopRecord>)new DataContractJsonSerializer(typeof(List<WallopRecord>)).ReadObject(stream);
                }

                DateTime cutoff = DateTime.UtcNow - _keepClosedFor;
                lock (_lock)
                {
                    _records.Clear();
                    _records.AddRange(loaded.Where(r => r.IsOpen || (r.ClosedUtc ?? r.CreatedUtc) >= cutoff));
                    RebuildIndex();
                }
            }
            catch (Exception ex)
            {
                StorageError?.Invoke(this, ex);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>All records, newest first.</summary>
        public IReadOnlyList<WallopRecord> GetAll() => Query(r => true);

        /// <summary>Open records, newest first.</summary>
        public IReadOnlyList<WallopRecord> GetOpen() => Query(r => r.IsOpen);

        public WallopRecord Get(string id) => Query(r => r.Id == id).FirstOrDefault();

        /// <summary>The newest open record for the callsign, or null.</summary>
        public WallopRecord FindOpen(string callsign) =>
            Query(r => r.IsOpen && string.Equals(r.Callsign, callsign?.Trim(), StringComparison.OrdinalIgnoreCase)).FirstOrDefault();

        public bool HasOpen(string callsign) => callsign != null && _openCallsigns.Contains(callsign.Trim());

        /// <summary>Adds the record, or replaces the stored record with the same Id.</summary>
        public void Save(WallopRecord record)
        {
            Mutate(() =>
            {
                int i = _records.FindIndex(r => r.Id == record.Id);
                if (i >= 0) _records[i] = record.Clone();
                else _records.Add(record.Clone());
                return true;
            });
        }

        /// <summary>Changes the stored record (not a copy) under the lock. Returns false if there is no such record.</summary>
        public bool Update(string id, Action<WallopRecord> change)
        {
            return Mutate(() =>
            {
                var record = _records.FirstOrDefault(r => r.Id == id);
                if (record == null) return false;
                change(record);
                return true;
            });
        }

        /// <summary>Adds an automatic note to each open record for the callsign. Returns the number of records changed.</summary>
        public int AddAutomaticUpdate(string callsign, string text)
        {
            int count = 0;
            Mutate(() =>
            {
                foreach (var r in _records.Where(r => r.IsOpen && string.Equals(r.Callsign, callsign, StringComparison.OrdinalIgnoreCase)))
                {
                    r.AddUpdate(text, automatic: true);
                    count++;
                }

                return count > 0;
            });
            return count;
        }

        private IReadOnlyList<WallopRecord> Query(Func<WallopRecord, bool> filter)
        {
            lock (_lock)
            {
                return _records.Where(filter).OrderByDescending(r => r.CreatedUtc).Select(r => r.Clone()).ToList();
            }
        }

        /// <summary>Runs the change under the lock. If it reports a change, rebuilds the index, saves, and raises Changed.</summary>
        private bool Mutate(Func<bool> change)
        {
            lock (_lock)
            {
                if (!change()) return false;
                RebuildIndex();
                Persist();
            }

            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }

        private void RebuildIndex()
        {
            _openCallsigns = new HashSet<string>(
                _records.Where(r => r.IsOpen && !string.IsNullOrWhiteSpace(r.Callsign)).Select(r => r.Callsign.Trim()),
                StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>Writes to a temporary file first, so a crash cannot leave a half-written log.</summary>
        private void Persist()
        {
            if (FilePath == null) return;

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string temp = FilePath + ".tmp";
                using (var stream = File.Create(temp))
                using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true))
                {
                    new DataContractJsonSerializer(typeof(List<WallopRecord>)).WriteObject(writer, _records);
                }

                if (File.Exists(FilePath)) File.Replace(temp, FilePath, null);
                else File.Move(temp, FilePath);
            }
            catch (Exception ex)
            {
                StorageError?.Invoke(this, ex);
            }
        }
    }
}
