using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace BadVibes.Core
{
    /// <summary>
    /// Detects when the BadVibes label or strip item disappears from a profile. A division profile update,
    /// or a plugin that replaces Labels.xml or Strips.xml, can remove the item without any message.
    /// BadVibes never edits the profile files. It only reports.
    /// </summary>
    public static class ProfileItemMonitor
    {
        [DataContract]
        private sealed class State
        {
            [DataMember] public Dictionary<string, string[]> ItemsByProfile { get; set; } = new Dictionary<string, string[]>();
        }

        /// <summary>
        /// Compares the items in the profile files with the items seen at the last start, and saves the new state.
        /// Returns one message for each item that was there at the last start and is not there now.
        /// </summary>
        public static IReadOnlyList<string> Check(string profileName, string profileDirectory, string stateFile, params (string File, string ItemType)[] items)
        {
            var state = Load(stateFile);
            state.ItemsByProfile ??= new Dictionary<string, string[]>(); // The serialiser does not run initialisers.
            state.ItemsByProfile.TryGetValue(profileName, out string[] before);
            var now = new List<string>();
            var missing = new List<string>();

            foreach (var (file, itemType) in items)
            {
                string path = Path.Combine(profileDirectory, file);
                bool present = File.Exists(path) && File.ReadAllText(path).IndexOf("\"" + itemType + "\"", StringComparison.Ordinal) >= 0;
                if (present)
                {
                    now.Add(itemType);
                }
                else if (before != null && Array.IndexOf(before, itemType) >= 0)
                {
                    missing.Add($"The {itemType} item is no longer in {file} of the profile \"{profileName}\". A profile update or another plugin probably replaced the file. Add the item again (docs/label-and-strip-setup.md).");
                }
            }

            state.ItemsByProfile[profileName] = now.ToArray();
            Save(stateFile, state);
            return missing;
        }

        private static State Load(string path)
        {
            if (!File.Exists(path)) return new State();
            using (var stream = File.OpenRead(path))
            {
                return (State)new DataContractJsonSerializer(typeof(State)).ReadObject(stream) ?? new State();
            }
        }

        private static void Save(string path, State state)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = File.Create(path))
            {
                new DataContractJsonSerializer(typeof(State)).WriteObject(stream, state);
            }
        }
    }
}
