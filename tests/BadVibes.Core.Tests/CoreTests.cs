using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using BadVibes.Core;
using BadVibes.Core.UI;
using Xunit;

namespace BadVibes.Core.Tests
{
    public class MessageComposerTests
    {
        private static WallopRecord Sample() => new WallopRecord
        {
            Callsign = "qfa123",
            PilotCid = "1234567",
            AircraftType = "B738",
            Departure = "YSSY",
            Destination = "YMML",
            ReasonCode = "B8A_NOT_COMPLYING",
            Detail = "Climbed to FL200 after instruction to maintain FL160",
            Actions = ActionsTaken.InstructionRepeated | ActionsTaken.ContactMeSent,
            CreatedUtc = new DateTime(2026, 12, 9, 4, 5, 0, DateTimeKind.Utc),
        };

        [Fact]
        public void WallopText_HasCallsignFlightReasonAndActions()
        {
            string text = MessageComposer.BuildWallopText(Sample());
            Assert.Equal(
                "QFA123 (B738, YSSY-YMML, CID 1234567) CoC B8(a) Not complying with ATC instruction - Climbed to FL200 after instruction to maintain FL160. Done - instruction repeated, contact me sent",
                text);
        }

        [Fact]
        public void WallopText_HasNoColons()
        {
            var r = Sample();
            r.Detail = "Told: maintain 160";
            Assert.DoesNotContain(":", MessageComposer.BuildWallopText(r));
        }

        [Fact]
        public void WallopText_IsTruncated()
        {
            var r = Sample();
            r.Detail = new string('x', 500);
            string text = MessageComposer.BuildWallopText(r);
            Assert.Equal(MessageComposer.MaxWallopLength, text.Length);
            Assert.EndsWith("...", text);
        }

        [Fact]
        public void WallopText_OtherUsesDetailOnly()
        {
            var r = Sample();
            r.ReasonCode = WallopReason.OtherCode;
            r.Detail = "Wrong squawk on purpose";
            r.Actions = ActionsTaken.None;
            Assert.Equal("QFA123 (B738, YSSY-YMML, CID 1234567) Wrong squawk on purpose", MessageComposer.BuildWallopText(r));
        }

        [Fact]
        public void WallopText_RemovesLineBreaks()
        {
            var r = Sample();
            r.Detail = "line one\r\nline two";
            Assert.DoesNotContain("\n", MessageComposer.BuildWallopText(r));
        }

        [Fact]
        public void Summary_HasUpdatesInTimeOrder()
        {
            var r = Sample();
            r.WallopSentUtc = new DateTime(2026, 12, 9, 4, 6, 0, DateTimeKind.Utc);
            r.AddUpdate("Pilot did it again", timeUtc: new DateTime(2026, 12, 9, 4, 12, 0, DateTimeKind.Utc));
            r.AddUpdate("Pilot now complies", timeUtc: new DateTime(2026, 12, 9, 4, 9, 0, DateTimeKind.Utc));

            string text = MessageComposer.BuildSupervisorSummary(new[] { r }, new DateTime(2026, 12, 9, 4, 15, 0, DateTimeKind.Utc));

            Assert.StartsWith(BadVibesController.SummaryPrefix + " 0415Z - QFA123", text);
            Assert.Contains("First report 0405Z, wallop 0406Z.", text);
            Assert.True(text.IndexOf("0409Z Pilot now complies", StringComparison.Ordinal) < text.IndexOf("0412Z Pilot did it again", StringComparison.Ordinal));
        }

        [Fact]
        public void Summary_ForTwoRecords_SaysTwoReports()
        {
            var a = Sample();
            var b = Sample();
            b.Callsign = "VOZ456";
            string text = MessageComposer.BuildSupervisorSummary(new[] { a, b }, DateTime.UtcNow);
            Assert.Contains("(2 reports)", text);
            Assert.Contains(" || VOZ456", text);
        }

        [Fact]
        public void FeedbackText_HasFactsOnePerLine()
        {
            var r = Sample();
            r.ControllerCallsign = "ML-TBD_CTR";
            r.AddUpdate("Pilot now complies", timeUtc: new DateTime(2026, 12, 9, 4, 9, 0, DateTimeKind.Utc));

            string[] lines = MessageComposer.BuildFeedbackText(r).Split(new[] { Environment.NewLine }, StringSplitOptions.None);

            Assert.Equal(new[]
            {
                "Pilot: QFA123 (B738, YSSY-YMML, CID 1234567)",
                "Date and time: 2026-12-09 0405Z",
                "Reported by: ML-TBD_CTR",
                "Code of Conduct: CoC B8(a) Not complying with ATC instruction - Climbed to FL200 after instruction to maintain FL160",
                "ATC actions: instruction repeated, contact me sent",
                "0409Z: Pilot now complies",
            }, lines);
        }

        [Fact]
        public void Summary_ForNoRecords_IsEmpty()
        {
            Assert.Equal(string.Empty, MessageComposer.BuildSupervisorSummary(new WallopRecord[0], DateTime.UtcNow));
        }
    }

    public class ValidationTests
    {
        [Fact]
        public void Validate_NeedsCallsignReasonAndDetailForOther()
        {
            Assert.NotNull(WallopForm.Validate(new WallopRecord { ReasonCode = "B8A_NOT_COMPLYING" }));
            Assert.NotNull(WallopForm.Validate(new WallopRecord { Callsign = "QFA1" }));
            Assert.NotNull(WallopForm.Validate(new WallopRecord { Callsign = "QFA1", ReasonCode = WallopReason.OtherCode }));
            Assert.Null(WallopForm.Validate(new WallopRecord { Callsign = "QFA1", ReasonCode = WallopReason.OtherCode, Detail = "x" }));
            Assert.Null(WallopForm.Validate(new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE" }));
        }

        [Fact]
        public void Reasons_OtherIsLastAndCodesAreUnique()
        {
            Assert.Equal(WallopReason.OtherCode, WallopReason.All.Last().Code);
            Assert.Equal(WallopReason.All.Count, WallopReason.All.Select(r => r.Code).Distinct().Count());
            Assert.Equal(new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" }, WallopReason.All.Select(r => r.Shortcut).ToArray());
        }
    }

    public class RecordTests
    {
        [Fact]
        public void NeedsBriefing_FollowsStatusAndUpdates()
        {
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE" };
            Assert.False(r.NeedsBriefing); // Draft.
            r.Status = WallopStatus.WallopSent;
            Assert.True(r.NeedsBriefing);
            r.Status = WallopStatus.SupervisorBriefed;
            r.BriefedUtc = DateTime.UtcNow.AddMinutes(-1);
            Assert.False(r.NeedsBriefing);
            r.AddUpdate("Pilot did it again");
            Assert.True(r.NeedsBriefing);
            r.Status = WallopStatus.Closed;
            Assert.False(r.NeedsBriefing);
        }
    }

    public class StoreTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "BadVibesTests_" + Guid.NewGuid().ToString("N"));

        public void Dispose()
        {
            if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
        }

        [Fact]
        public void SaveAndLoad_RoundTrip()
        {
            string file = Path.Combine(_folder, "wallops.json");
            var store = new WallopStore(file, TimeSpan.FromDays(7));
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.WallopSent };
            r.AddUpdate("Pilot disconnected", automatic: true);
            store.Save(r);
            store.Save(new WallopRecord { Callsign = "QFA2", ReasonCode = "OTHER", Detail = "x" });

            var again = new WallopStore(file, TimeSpan.FromDays(7));
            again.Load();
            var loaded = again.Get(r.Id);

            Assert.NotNull(loaded);
            Assert.Equal("QFA1", loaded.Callsign);
            Assert.Equal(WallopStatus.WallopSent, loaded.Status);
            Assert.Single(loaded.Updates);
            Assert.True(loaded.Updates[0].Automatic);
            Assert.Equal(2, again.GetAll().Count);
        }

        [Fact]
        public void Load_DropsOldClosedRecords()
        {
            string file = Path.Combine(_folder, "wallops.json");
            var store = new WallopStore(file, TimeSpan.FromDays(7));
            store.Save(new WallopRecord { Callsign = "OLD", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.Closed, ClosedUtc = DateTime.UtcNow.AddDays(-30) });
            store.Save(new WallopRecord { Callsign = "OPEN", ReasonCode = "B3_NO_RESPONSE", CreatedUtc = DateTime.UtcNow.AddDays(-30) });

            var again = new WallopStore(file, TimeSpan.FromDays(7));
            again.Load();

            Assert.Equal(new[] { "OPEN" }, again.GetAll().Select(x => x.Callsign).ToArray());
        }

        [Fact]
        public void HasOpen_IsCaseInsensitiveAndIgnoresClosed()
        {
            var store = new WallopStore(null, TimeSpan.FromDays(7));
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE" };
            store.Save(r);
            Assert.True(store.HasOpen("qfa1"));
            store.Update(r.Id, x => x.Status = WallopStatus.Closed);
            Assert.False(store.HasOpen("QFA1"));
        }

        [Fact]
        public void ReturnedRecordsAreCopies()
        {
            var store = new WallopStore(null, TimeSpan.FromDays(7));
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE" };
            store.Save(r);
            var copy = store.Get(r.Id);
            copy.Callsign = "CHANGED";
            copy.AddUpdate("not saved");
            Assert.Equal("QFA1", store.Get(r.Id).Callsign);
            Assert.Empty(store.Get(r.Id).Updates);
        }
    }

    public class ProfileItemMonitorTests : IDisposable
    {
        private readonly string _folder = Path.Combine(Path.GetTempPath(), "BadVibesProfile_" + Guid.NewGuid().ToString("N"));

        public ProfileItemMonitorTests() => Directory.CreateDirectory(_folder);

        public void Dispose() => Directory.Delete(_folder, true);

        private IReadOnlyList<string> Check() => ProfileItemMonitor.Check("Australia", _folder, Path.Combine(_folder, "state.json"),
            ("Labels.xml", "LABEL_ITEM_BADVIBES"), ("Strips.xml", "STRIP_BADVIBES"));

        [Fact]
        public void NoWarningWhenItemsWereNeverAdded()
        {
            File.WriteAllText(Path.Combine(_folder, "Labels.xml"), "<Labels/>");
            Assert.Empty(Check());
            Assert.Empty(Check());
        }

        [Fact]
        public void WarnsOnceWhenAnItemDisappears()
        {
            string labels = Path.Combine(_folder, "Labels.xml");
            File.WriteAllText(labels, "<Item Type=\"LABEL_ITEM_BADVIBES\" />");
            Assert.Empty(Check());

            File.WriteAllText(labels, "<Labels/>"); // A profile update replaced the file.
            var missing = Check();
            Assert.Single(missing);
            Assert.Contains("LABEL_ITEM_BADVIBES", missing[0]);

            Assert.Empty(Check()); // Reported once, not at every start.
        }

        [Fact]
        public void ProfilesAreTrackedSeparately()
        {
            File.WriteAllText(Path.Combine(_folder, "Labels.xml"), "<Item Type=\"LABEL_ITEM_BADVIBES\" />");
            Check();
            var other = ProfileItemMonitor.Check("Pacific", _folder + "_none", Path.Combine(_folder, "state.json"), ("Labels.xml", "LABEL_ITEM_BADVIBES"));
            Assert.Empty(other);
        }
    }

    public class SettingsTests
    {
        [Theory]
        [InlineData("Control+Shift+W", Keys.Control | Keys.Shift | Keys.W)]
        [InlineData("ctrl + alt + F8", Keys.Control | Keys.Alt | Keys.F8)]
        [InlineData("F11", Keys.F11)]
        [InlineData("None", Keys.None)]
        [InlineData("Control+Shift", Keys.None)]
        [InlineData("Banana", Keys.None)]
        [InlineData("", Keys.None)]
        public void ParseKeys(string text, Keys expected)
        {
            Assert.Equal(expected, BadVibesSettings.ParseKeys(text));
        }

        [Fact]
        public void LoadOrCreate_WritesDefaultsAndReadsPartialFile()
        {
            string folder = Path.Combine(Path.GetTempPath(), "BadVibesSettings_" + Guid.NewGuid().ToString("N"));
            try
            {
                string path = Path.Combine(folder, "settings.json");
                var created = BadVibesSettings.LoadOrCreate(path);
                Assert.True(File.Exists(path));
                Assert.Equal("Control+Shift+W", created.Hotkey);

                File.WriteAllText(path, "{\"Hotkey\":\"F11\"}");
                var partial = BadVibesSettings.LoadOrCreate(path);
                Assert.Equal("F11", partial.Hotkey);
                Assert.True(partial.PromptOnSupervisorContact);
                Assert.Equal(new[] { "_SUP" }, partial.SupervisorCallsignSuffixes);
            }
            finally
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
            }
        }
    }

    public class ControllerTests
    {
        private sealed class FakeBridge : IVatsysBridge
        {
            public IWin32Window OwnerWindow => null;
            public string MyCallsign => "ML-TBD_CTR";
            public List<string> Supervisors { get; } = new List<string>();
            public IReadOnlyList<string> GetOnlineSupervisors() => Supervisors;
            public PilotInfo Pilot { get; set; }
            public PilotInfo FindPilot(string callsign) => Pilot?.Callsign == callsign ? Pilot : null;
            public BridgeResult OpenRequestSupervisor(string pilotCallsign, string wallopText) => BridgeResult.Prefilled;
            public BridgeResult OpenPrivateChat(string callsign, string text) => BridgeResult.Prefilled;
            public List<string> Messages { get; } = new List<string>();
            public List<string> Urls { get; } = new List<string>();
            public void ShowMessage(string text) => Messages.Add(text);
            public void OpenUrl(string url) => Urls.Add(url);
            public void ReportError(Exception ex) => throw ex;
        }

        [Fact]
        public void ContactMe_IsTimedOnTheOpenRecordAndNeedsBriefing()
        {
            var now = new DateTime(2026, 12, 9, 4, 5, 0, DateTimeKind.Utc);
            var store = new WallopStore(null, TimeSpan.FromDays(7));
            var c = new BadVibesController(store, new BadVibesSettings(), new FakeBridge(), () => now);
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.SupervisorBriefed, BriefedUtc = now.AddMinutes(-1) };
            store.Save(r);

            c.OnPrivateMessage("QFA1", "Please contact me on 124.400", sentByMe: true);
            c.OnPrivateMessage("QFA1", "Please contact me on 124.400", sentByMe: false);
            c.OnPrivateMessage("QFA1", "Check your altitude", sentByMe: true);

            var saved = store.Get(r.Id);
            Assert.Equal(new[] { now }, saved.ContactMeUtc);
            Assert.True(saved.NeedsBriefing);
            Assert.Contains("contact me sent 0405Z", MessageComposer.BuildWallopText(saved));
        }

        [Fact]
        public void WallopForm_CidFollowsTheCallsign()
        {
            var bridge = new FakeBridge { Pilot = new PilotInfo { Callsign = "VOZ2", Cid = "7654321" } };
            using (var form = new WallopForm(new WallopRecord { Callsign = "QFA1", PilotCid = "1234567" }, bridge.FindPilot))
            {
                var box = (TextBox)form.Controls.Find("callsign", true)[0];
                var info = form.Controls.Find("flightInfo", true)[0];

                box.Text = "VOZ2";
                Assert.Contains("CID 7654321", info.Text);
                box.Text = "JST3";
                Assert.Equal("No flight data for this callsign.", info.Text);
                box.Text = string.Empty;
                Assert.Equal("No flight data. Type the callsign.", info.Text);
                box.Text = "QFA1";
                Assert.Contains("CID 1234567", info.Text);
            }
        }

        private const string FeedJson = "{\"general\":{},\"pilots\":[{\"cid\":1873553,\"name\":\"1873553 RKSI\",\"callsign\":\"KAL228\",\"flight_plan\":null},{\"cid\":0,\"callsign\":\"BAD1\"},{\"cid\":2222222,\"callsign\":\"qfa1\"}],\"controllers\":[]}";

        private static Stream Feed(string json) => new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json));

        [Fact]
        public void CidDirectory_ReadsTheFeedInTheBackground()
        {
            var done = new System.Threading.ManualResetEventSlim();
            var dir = new CidDirectory(() => Feed(FeedJson));
            dir.Refreshed += () => done.Set();

            Assert.Null(dir.Find("KAL228")); // Does not wait for the network.
            Assert.True(done.Wait(5000));

            Assert.Equal("1873553", dir.Find("kal228"));
            Assert.Equal("2222222", dir.Find("QFA1"));
            Assert.Null(dir.Find("BAD1")); // A CID of 0 is not a CID.
            Assert.Null(dir.Find("NONE1"));
            Assert.Null(dir.Find(" "));
        }

        [Fact]
        public void CidDirectory_FailureLeavesTheCidEmptyAndKeepsTheOldList()
        {
            var now = new DateTime(2026, 12, 16, 7, 0, 0, DateTimeKind.Utc);
            int calls = 0;
            var dir = new CidDirectory(() => { if (++calls == 1) return Feed(FeedJson); throw new IOException("offline"); }, () => now);
            var done = new System.Threading.AutoResetEvent(false);
            dir.Refreshed += () => done.Set();

            dir.Find("KAL228");
            Assert.True(done.WaitOne(5000));
            dir.Find("KAL228");                 // Fresh list: no new read.
            Assert.Equal(1, calls);

            now = now.AddSeconds(31);
            dir.Find("KAL228");                 // Old list: reads again, and the read fails.
            Assert.True(done.WaitOne(5000));
            Assert.Equal(2, calls);
            Assert.Equal("1873553", dir.Find("KAL228"));
        }

        [Fact]
        public void CidDirectory_BadJsonDoesNotThrow()
        {
            var done = new System.Threading.ManualResetEventSlim();
            var dir = new CidDirectory(() => Feed("<html>not json</html>"));
            dir.Refreshed += () => done.Set();
            Assert.Null(dir.Find("KAL228"));
            Assert.True(done.Wait(5000));
            Assert.Null(dir.Find("KAL228"));
        }

        [Fact]
        public void WallopForm_ShowsACidThatArrivesAfterTheFormOpens()
        {
            var release = new System.Threading.ManualResetEventSlim();
            var dir = new CidDirectory(() => { release.Wait(5000); return Feed(FeedJson); });
            var refreshed = new System.Threading.ManualResetEventSlim();
            dir.Refreshed += () => refreshed.Set();

            using (var form = new WallopForm(new WallopRecord { Callsign = "KAL228" }, null, null, dir))
            {
                var info = form.Controls.Find("flightInfo", true)[0];
                Assert.DoesNotContain("CID", info.Text);

                var handle = form.Handle; // The window exists, so the feed result can reach it.
                release.Set();
                Assert.True(refreshed.Wait(5000));
                for (int i = 0; i < 50 && !info.Text.Contains("CID"); i++)
                {
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(20);
                }

                Assert.Contains("CID 1873553", info.Text);
                form.SelectReason("B3_NO_RESPONSE");
                Assert.Contains("CID 1873553", form.Controls.Find("preview", true).Length > 0 ? form.Controls.Find("preview", true)[0].Text : string.Empty);
            }
        }

        [Fact]
        public void SentWallop_MarksPendingRecordAsSent()
        {
            var store = new WallopStore(null, TimeSpan.FromDays(7));
            var c = new BadVibesController(store, new BadVibesSettings(), new FakeBridge());
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.WallopPending };
            var other = new WallopRecord { Callsign = "VOZ2", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.WallopPending };
            store.Save(r);
            store.Save(other);

            c.OnSystemMessage("(WALLOP) QFA1 (B738) CoC B3 Not responding to ATC or unattended", sentByMe: true);

            Assert.Equal(WallopStatus.WallopSent, store.Get(r.Id).Status);
            Assert.NotNull(store.Get(r.Id).WallopSentUtc);
            Assert.Equal(WallopStatus.WallopPending, store.Get(other.Id).Status);
        }

        [Fact]
        public void IsSupervisor_UsesSuffixAndOnlineList()
        {
            var bridge = new FakeBridge();
            bridge.Supervisors.Add("JOE_OBS");
            var c = new BadVibesController(new WallopStore(null, TimeSpan.FromDays(7)), new BadVibesSettings(), bridge);
            Assert.True(c.IsSupervisor("ABC_SUP"));
            Assert.True(c.IsSupervisor("joe_obs"));
            Assert.False(c.IsSupervisor("QFA1"));
        }

        [Fact]
        public void PilotDisconnect_AddsAutomaticUpdate()
        {
            var store = new WallopStore(null, TimeSpan.FromDays(7));
            var c = new BadVibesController(store, new BadVibesSettings(), new FakeBridge());
            var r = new WallopRecord { Callsign = "QFA1", ReasonCode = "B3_NO_RESPONSE", Status = WallopStatus.WallopSent };
            store.Save(r);

            c.OnPilotDisconnected("QFA1");
            c.OnPilotDisconnected("NOTME");

            var u = Assert.Single(store.Get(r.Id).Updates);
            Assert.True(u.Automatic);
        }
    }
}
