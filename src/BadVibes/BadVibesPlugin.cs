using System;
using System.ComponentModel.Composition;
using System.IO;
using System.Windows.Forms;
using BadVibes.Core;
using BadVibes.Core.UI;
using vatsys;
using vatsys.Plugin;

namespace BadVibes
{
    /// <summary>
    /// vatSys loads this class through MEF from the Plugins folder, on the user interface thread.
    /// </summary>
    [Export(typeof(IPlugin))]
    public sealed class BadVibesPlugin : IPlugin, ILabelPlugin, IStripPlugin
    {
        public const string DisplayName = "BadVibes";

        /// <summary>Item type for Labels.xml. See docs/label-and-strip-setup.md.</summary>
        public const string LabelItemType = "LABEL_ITEM_BADVIBES";

        /// <summary>Item type for Strips.xml. See docs/label-and-strip-setup.md.</summary>
        public const string StripItemType = "STRIP_BADVIBES";

        private readonly BadVibesController _controller;
        private readonly BadVibesSettings _settings;
        private readonly WallopStore _store;

        public BadVibesPlugin()
        {
            string folder = BadVibesSettings.DefaultFolder;
            _settings = BadVibesSettings.LoadOrCreate(Path.Combine(folder, "settings.json"), ReportError);
            _store = new WallopStore(Path.Combine(folder, "wallops.json"), TimeSpan.FromDays(_settings.KeepClosedDays));
            _store.StorageError += (s, ex) => ReportError(new Exception($"Cannot read or write {_store.FilePath}. {ex.Message}", ex));
            _store.Changed += (s, e) => MMI.RequestRedraw(); // Show or hide the label and strip markers.
            _store.Load();

            UseProfileLook();
            _controller = new BadVibesController(_store, _settings, new VatsysBridge(), cids: _settings.LookUpCid ? new CidDirectory() : null);
            AddMenuItems();
            AddHotkey();
            CheckProfileItems(folder);

            Network.PrivateMessagesChanged += (s, e) =>
            {
                var m = e.Message;
                if (!m.History) OnGui(() => _controller.OnPrivateMessage(m.Address, m.Message, m.Sent));
            };
            Network.SystemMessagesChanged += (s, e) =>
            {
                var m = e.Message;
                if (m.Sent) OnGui(() => _controller.OnSystemMessage(m.Message, true));
            };
            Network.OnlinePilotsChanged += (s, e) =>
            {
                if (e.Removed && e.UpdatedPilot != null)
                {
                    string callsign = e.UpdatedPilot.Callsign;
                    OnGui(() => _controller.OnPilotDisconnected(callsign));
                }
            };
        }

        public string Name => DisplayName;

        public void OnFDRUpdate(FDP2.FDR updated)
        {
        }

        public void OnRadarTrackUpdate(RDP.RadarTrack updated)
        {
        }

        /// <summary>
        /// Draws the label marker. vatSys calls this on its draw thread for every label each frame,
        /// so it only does a lock-free set lookup. Left click opens the wallop; right click opens the log.
        /// </summary>
        public CustomLabelItem GetCustomLabelItem(string itemType, Track track, FDP2.FDR flightDataRecord, RDP.RadarTrack radarTrack)
        {
            if (itemType != LabelItemType) return null;

            bool open = _store.HasOpen(CallsignOf(flightDataRecord, radarTrack));
            if (!open && !_settings.LabelAlwaysVisible) return null;

            return new CustomLabelItem
            {
                Type = itemType,
                Text = open ? _settings.LabelMarkerText : _settings.LabelIdleText,
                ForeColourIdentity = open ? Colours.Identities.Warning : Colours.Identities.NonJurisdiction,
                OnMouseClick = e =>
                {
                    if (e.Button == CustomLabelItemMouseButton.Left) OnGui(() => _controller.ShowNewWallop(PilotFrom(e.Track)));
                    else if (e.Button == CustomLabelItemMouseButton.Right) OnGui(_controller.ShowLog);
                    else return;
                    e.Handled = true;
                },
            };
        }

        /// <summary>
        /// Draws the strip marker for an open wallop. vatSys 0.4 does not pass strip item clicks to plugins,
        /// so this item has no click action.
        /// </summary>
        public CustomStripItem GetCustomStripItem(string itemType, Track track, FDP2.FDR flightDataRecord, RDP.RadarTrack radarTrack)
        {
            if (itemType != StripItemType || !_store.HasOpen(CallsignOf(flightDataRecord, radarTrack))) return null;

            return new CustomStripItem
            {
                Type = itemType,
                Text = _settings.LabelMarkerText,
                ForeColourIdentity = Colours.Identities.Warning,
                BorderColourIdentity = Colours.Identities.Warning,
                Border = BorderFlags.All,
            };
        }

        public CustomColour SelectASDTrackColour(Track track) => null;

        public CustomColour SelectGroundTrackColour(Track track) => null;

        /// <summary>Uses the window colours of the active profile and the vatSys window font, so BadVibes looks like vatSys.</summary>
        private static void UseProfileLook()
        {
            Theme.Font = MMI.eurofont_winsml;
            if (!Colours.Loaded) return; // Keep the default (Australia profile) colours.

            Theme.Colours = new Palette
            {
                WindowBackground = Colours.GetColour(Colours.Identities.WindowBackground),
                GenericText = Colours.GetColour(Colours.Identities.GenericText),
                InteractiveText = Colours.GetColour(Colours.Identities.InteractiveText),
                NonInteractiveText = Colours.GetColour(Colours.Identities.NonInteractiveText),
                WindowButtonDepressed = Colours.GetColour(Colours.Identities.WindowButtonDepressed),
                WindowButtonSelected = Colours.GetColour(Colours.Identities.WindowButtonSelected),
                WindowWarning = Colours.GetColour(Colours.Identities.WindowWarning),
                WindowEmergency = Colours.GetColour(Colours.Identities.WindowEmergency),
            };
        }

        private void AddMenuItems()
        {
            // A menu item can have only one parent, so each window type gets its own instance.
            // Main window: Windows > BadVibes, like OzStrips and the VATPAC plugin. (vatSys 0.4 drops plugin items
            // in the Messages category.) Radar and ground windows ignore the Windows category, so they use Tools.
            var main = new ToolStripMenuItem(DisplayName);
            main.DropDownItems.Add(Item("Wallop...", WallopSelected, _settings.Hotkey));
            main.DropDownItems.Add(Item("Log...", _controller.ShowLog, null));
            AddMenuItem(new CustomToolStripMenuItem(CustomToolStripMenuItemWindowType.Main, CustomToolStripMenuItemCategory.Windows, main));
            AddMenuItem(new CustomToolStripMenuItem(CustomToolStripMenuItemWindowType.ASD, CustomToolStripMenuItemCategory.Tools, Item("BadVibes Wallop...", WallopSelected, _settings.Hotkey)));
            AddMenuItem(new CustomToolStripMenuItem(CustomToolStripMenuItemWindowType.ASMGCS, CustomToolStripMenuItemCategory.Tools, Item("BadVibes Wallop...", WallopSelected, _settings.Hotkey)));
        }

        private static void AddMenuItem(CustomToolStripMenuItem item) => MMI.AddCustomMenuItem(item);

        private static ToolStripMenuItem Item(string text, Action action, string shortcut)
        {
            var item = new ToolStripMenuItem(text) { ShortcutKeyDisplayString = shortcut };
            item.Click += (s, e) => action();
            return item;
        }

        /// <summary>
        /// The hotkey works in every vatSys window, OzStrips included, because they share one message loop.
        /// OzStrips selects the vatSys track when the controller selects a strip, so the hotkey wallops that aircraft.
        /// </summary>
        private void AddHotkey()
        {
            Keys hotkey = _settings.GetHotkey();
            if (hotkey != Keys.None)
            {
                Application.AddMessageFilter(new HotkeyFilter(hotkey, () => OnGui(WallopSelected)));
            }
            else if (!string.Equals(_settings.Hotkey, "None", StringComparison.OrdinalIgnoreCase))
            {
                ReportError(new Exception($"The hotkey \"{_settings.Hotkey}\" in settings.json is not valid, so the hotkey is off."));
            }
        }

        /// <summary>Reports in the vatSys error window if a BadVibes item that was in the profile has gone.</summary>
        private static void CheckProfileItems(string dataFolder)
        {
            string profileDirectory = FindProfileDirectory();
            if (profileDirectory == null) return;

            try
            {
                var missing = ProfileItemMonitor.Check(Profile.Name, profileDirectory, Path.Combine(dataFolder, "profile-items.json"),
                    ("Labels.xml", LabelItemType), ("Strips.xml", StripItemType));
                foreach (string message in missing) ReportError(new Exception(message));
            }
            catch (Exception ex)
            {
                ReportError(new Exception("Could not check the profile for the BadVibes items. " + ex.Message, ex));
            }
        }

        /// <summary>
        /// vatSys gives plugins the profile name, not its folder. Installed in a profile, BadVibes finds the folder
        /// above its own; installed for all profiles, it uses the default profiles folder.
        /// </summary>
        private static string FindProfileDirectory()
        {
            if (!Profile.Loaded) return null;

            for (var dir = new FileInfo(typeof(BadVibesPlugin).Assembly.Location).Directory; dir != null; dir = dir.Parent)
            {
                if (File.Exists(Path.Combine(dir.FullName, "Profile.xml"))) return dir.FullName;
            }

            string candidate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "vatSys Files", "Profiles", Profile.Name);
            return File.Exists(Path.Combine(candidate, "Profile.xml")) ? candidate : null;
        }

        private void WallopSelected() => _controller.ShowNewWallop(PilotFrom(MMI.SelectedTrack ?? MMI.SelectedGroundTrack));

        private static PilotInfo PilotFrom(Track track)
        {
            if (track == null) return null;

            var fdr = track.GetFDR(includeASMGCS: true);
            var pilot = PilotOf(track);
            string callsign = fdr?.Callsign ?? pilot?.Callsign;
            if (string.IsNullOrEmpty(callsign)) return null;

            return new PilotInfo
            {
                Callsign = callsign,
                Cid = pilot?.ID,
                Name = pilot?.RealName,
                AircraftType = fdr?.AircraftType ?? pilot?.AircraftType,
                Departure = fdr?.DepAirport,
                Destination = fdr?.DesAirport,
            };
        }

        // Track.GetPilot reads Network.Instance, which is null when vatSys is offline.
        private static NetworkPilot PilotOf(Track track)
        {
            try
            {
                return track.GetPilot();
            }
            catch (NullReferenceException)
            {
                return null;
            }
        }

        private static string CallsignOf(FDP2.FDR fdr, RDP.RadarTrack radarTrack) => fdr?.Callsign ?? radarTrack?.ActualAircraft?.Callsign;

        /// <summary>Runs the action on the vatSys user interface thread and reports any exception in the vatSys error window.</summary>
        private static void OnGui(Action action)
        {
            MMI.InvokeOnGUI(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    ReportError(ex);
                }
            });
        }

        private static void ReportError(Exception ex) => Errors.Add(ex, DisplayName);
    }
}
