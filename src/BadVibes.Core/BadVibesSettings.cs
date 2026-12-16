using System;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Windows.Forms;

namespace BadVibes.Core
{
    /// <summary>User settings, read from settings.json. Missing values keep their defaults.</summary>
    [DataContract]
    public sealed class BadVibesSettings
    {
        public BadVibesSettings() => SetDefaults();

        [DataMember] public string Hotkey { get; set; }
        /// <summary>False: the label item shows only for an open wallop. True: every label shows LabelIdleText as a click target.</summary>
        [DataMember] public bool LabelAlwaysVisible { get; set; }
        [DataMember] public string LabelMarkerText { get; set; }
        [DataMember] public string LabelIdleText { get; set; }
        [DataMember] public bool PromptOnSupervisorContact { get; set; }
        [DataMember] public bool NoteWhenPilotDisconnects { get; set; }
        [DataMember] public int KeepClosedDays { get; set; }
        [DataMember] public string[] SupervisorCallsignSuffixes { get; set; }
        [DataMember] public string PilotFeedbackUrl { get; set; }
        /// <summary>True: read the pilot CID from the public VATSIM data feed. False: BadVibes makes no web request and the CID stays empty.</summary>
        [DataMember] public bool LookUpCid { get; set; }

        /// <summary>
        /// %LOCALAPPDATA%\BadVibes. Not Documents: the log holds pilot CIDs, and Documents is often synced to the cloud.
        /// </summary>
        public static string DefaultFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BadVibes");

        public Keys GetHotkey() => ParseKeys(Hotkey);

        /// <summary>Parses text such as "Control+Shift+W". Returns Keys.None if the text is not a valid hotkey.</summary>
        public static Keys ParseKeys(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return Keys.None;
            }

            Keys result = Keys.None;
            foreach (string raw in text.Split('+', ','))
            {
                string part = raw.Trim();
                if (part.Equals("Ctrl", StringComparison.OrdinalIgnoreCase)) part = "Control";
                if (!Enum.TryParse(part, true, out Keys key)) return Keys.None;
                result |= key;
            }

            // Modifiers alone are not a hotkey.
            return (result & Keys.KeyCode) == Keys.None ? Keys.None : result;
        }

        /// <summary>Reads the file, or writes a default file if there is none. On error, returns the defaults.</summary>
        public static BadVibesSettings LoadOrCreate(string path, Action<Exception> onError = null)
        {
            try
            {
                if (!File.Exists(path))
                {
                    var created = new BadVibesSettings();
                    created.Save(path);
                    return created;
                }

                using (var stream = File.OpenRead(path))
                {
                    return (BadVibesSettings)new DataContractJsonSerializer(typeof(BadVibesSettings)).ReadObject(stream);
                }
            }
            catch (Exception ex)
            {
                onError?.Invoke(ex);
                return new BadVibesSettings();
            }
        }

        public void Save(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = File.Create(path))
            using (var writer = JsonReaderWriterFactory.CreateJsonWriter(stream, Encoding.UTF8, false, true))
            {
                new DataContractJsonSerializer(typeof(BadVibesSettings)).WriteObject(writer, this);
            }
        }

        // The serialiser does not run the constructor, so set the defaults here as well.
        [OnDeserializing]
        private void OnDeserializing(StreamingContext context) => SetDefaults();

        [OnDeserialized]
        private void OnDeserialized(StreamingContext context)
        {
            KeepClosedDays = Math.Max(0, KeepClosedDays);
            SupervisorCallsignSuffixes = SupervisorCallsignSuffixes ?? new string[0];
            LabelIdleText = LabelIdleText ?? string.Empty;
            if (string.IsNullOrWhiteSpace(LabelMarkerText)) LabelMarkerText = "WLP";
        }

        private void SetDefaults()
        {
            Hotkey = "Control+Shift+W";
            LabelAlwaysVisible = false;
            LabelMarkerText = "WLP";
            LabelIdleText = "w";
            PromptOnSupervisorContact = true;
            NoteWhenPilotDisconnects = true;
            KeepClosedDays = 7;
            SupervisorCallsignSuffixes = new[] { "_SUP" };
            PilotFeedbackUrl = "https://pilot-feedback.vatsim.net/";
            LookUpCid = true;
        }
    }
}
