using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using BadVibes.Core;
using BadVibes.Core.UI;

namespace ScreenshotRenderer
{
    /// <summary>
    /// Offline UI test run. Each test drives the real BadVibes windows through the controller with a fake vatSys,
    /// asserts the result, and saves a marked-up screenshot. Writes docs/testing/offline-test-results.md.
    /// Exit code 1 if any test fails.
    /// </summary>
    internal static class Program
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 9, 4, 15, 0, DateTimeKind.Utc);
        private static DateTime _now = Now; // The controller's clock.
        private static readonly Color Markup = Color.FromArgb(232, 0, 120);
        private static readonly List<(string Id, string Name, string Expected, bool Passed, string Detail, string Image)> Results = new List<(string, string, string, bool, string, string)>();

        private static string _imageDir;
        private static FakeBridge _bridge;
        private static WallopStore _store;
        private static BadVibesController _controller;

        [STAThread]
        private static int Main(string[] args)
        {
            SetProcessDPIAware();
            Application.EnableVisualStyles();

            string root = args.Length > 0 ? args[0] : FindRepoRoot();
            _imageDir = Path.Combine(root, "docs", "images");
            Directory.CreateDirectory(_imageDir);

            _bridge = new FakeBridge();
            _store = new WallopStore(null, TimeSpan.FromDays(7));
            _controller = new BadVibesController(_store, new BadVibesSettings(), _bridge, () => _now);

            // A harness fault is a test failure, not a crash: record it and still write the report.
            Application.ThreadException += (s, e) => Check("ERR", "Unhandled UI exception", "No exception", false, null, e.Exception.ToString().Replace("\r\n", " "));
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            try
            {
                RunAll();
            }
            catch (Exception ex)
            {
                Check("ERR", "Harness stopped", "All tests run", false, null, ex.ToString().Replace("\r\n", " "));
            }

            string report = WriteReport(root);
            Console.WriteLine(report);
            return Results.All(r => r.Passed) ? 0 : 1;
        }

        private static void RunAll()
        {
            // The controller sent a "contact me" from vatSys before the wallop.
            _now = Now.AddMinutes(-6);
            _controller.OnPrivateMessage("QFA123", "Please contact me on 124.400", sentByMe: true);
            _now = Now;

            // T01: a new wallop opens with the pilot data from vatSys.
            _controller.ShowNewWallop(Pilot("QFA123", "B738", "YSSY", "YMML", "1234567"));
            var form = Open<WallopForm>();
            Check("T01", "New wallop shows the selected pilot",
                "Callsign QFA123 and flight data B738, YSSY-YMML, CID 1234567 are shown. Contact me sent is ticked with the time 0409Z. No reason is selected.",
                Find<TextBox>(form, "callsign").Text == "QFA123"
                && Find<Label>(form, "flightInfo").Text.Contains("B738, YSSY-YMML, CID 1234567")
                && Find<CheckBox>(form, "action_ContactMeSent").Text == "Contact me sent 0409Z"
                && Find<TextBox>(form, "preview").Text == "Select a reason.",
                Capture(form, "wallop-form-new", ("callsign", 1), ("flightInfo", 2), ("reasons", 3), ("detail", 4), ("actions", 5), ("preview", 6), ("wallop", 7), ("pilotFeedback", 8), ("saveDraft", 9)));

            // T02: one number key selects a Code of Conduct reason.
            Press(form, Keys.D3);
            Pump(150);
            Check("T02", "Number key selects a Code of Conduct reason",
                "Key 3 selects B8(c). The wallop text starts with the callsign and has \"CoC B8(c)\".",
                Find<RadioButton>(form, "reason_B8C_UNABLE_AS_DIRECTED").Checked
                && Find<TextBox>(form, "preview").Text.StartsWith("QFA123 (B738, YSSY-YMML, CID 1234567) CoC B8(c) Unable to fly as directed"),
                Capture(form, "wallop-form-key-select", ("reason_B8C_UNABLE_AS_DIRECTED", 1), ("preview", 2)));

            // T03: Other needs a detail.
            Press(form, Keys.D0);
            Pump(150);
            bool detailFocused = form.ActiveControl?.Name == "detail";
            Click(form, "wallop");
            Check("T03", "Other needs a detail",
                "Key 0 selects Other and puts the cursor in Detail. Wallop with no detail shows an error and the form stays open.",
                detailFocused && !form.IsDisposed && form.Visible && Find<Label>(form, "error").Text.Length > 0,
                Capture(form, "wallop-form-other-error", ("reason_OTHER", 1), ("detail", 2), ("error", 3)));

            // T04: Ctrl+Enter starts the wallop.
            form.SelectReason("B8A_NOT_COMPLYING");
            form.SetDetail("Climbed to FL200, cleared FL160");
            form.SetAction(ActionsTaken.InstructionRepeated, true);
            form.SetAction(ActionsTaken.ContactMeSent, true);
            Pump(100);
            Capture(form, "wallop-form-complete", ("reason_B8A_NOT_COMPLYING", 1), ("detail", 2), ("actions", 3), ("preview", 4), ("wallop", 5));
            Press(form, Keys.Enter, ctrl: true);
            Pump(300);
            var record = _store.FindOpen("QFA123");
            string expectedText = "QFA123 (B738, YSSY-YMML, CID 1234567) CoC B8(a) Not complying with ATC instruction - Climbed to FL200, cleared FL160. Done - instruction repeated, contact me sent 0409Z";
            Check("T04", "Ctrl+Enter starts the wallop",
                "The record is saved as \"Wallop not sent yet\". BadVibes opens Request Supervisor for QFA123 with the wallop text, and the text is on the clipboard. Nothing is sent.",
                form.IsDisposed && record?.Status == WallopStatus.WallopPending
                && _bridge.LastHelpCallsign == "QFA123" && _bridge.LastHelpText == expectedText
                && Clipboard.GetText() == expectedText,
                null, "Wallop text: " + _bridge.LastHelpText);

            // T05: vatSys reports the wallop as sent.
            _controller.OnSystemMessage("(WALLOP) " + expectedText, sentByMe: true);
            Check("T05", "vatSys confirms the wallop",
                "When vatSys shows \"(WALLOP) QFA123 ...\" as sent, the status changes to \"Wallop sent\" with the time.",
                _store.Get(record.Id).Status == WallopStatus.WallopSent && _store.Get(record.Id).WallopSentUtc == Now);

            // T06: a second wallop on the same pilot opens the existing record.
            _controller.ShowNewWallop(Pilot("QFA123", "B738", "YSSY", "YMML", "1234567"));
            var recordForm = Open<RecordForm>();
            Check("T06", "No duplicate wallop for the same pilot",
                "Wallop on QFA123 again opens the open record, not a new form.",
                recordForm.RecordId == record.Id && !Application.OpenForms.OfType<WallopForm>().Any());

            // T07: add updates.
            Click(recordForm.Controls.Find("quickUpdates", true)[0].Controls[1], null); // "Pilot did it again"
            var box = Find<TextBox>(recordForm, "newUpdate");
            box.Text = "Descended below LSALT after a second instruction";
            recordForm.ActiveControl = box;
            Press(recordForm, Keys.Enter);
            Pump(200);
            Check("T07", "Updates go into the record and the summary",
                "Two updates show in the list and in the supervisor summary, with times.",
                Find<ListView>(recordForm, "updates").Items.Count == 2
                && Find<TextBox>(recordForm, "summary").Text.Contains("Updates: 0415Z Pilot did it again; 0415Z Descended below LSALT"),
                Capture(recordForm, "record-form", ("status", 1), ("summary", 2), ("updates", 3), ("quickUpdates", 4), ("newUpdate", 5), ("brief", 6), ("wallopAgain", 7), ("closeRecord", 8)));
            recordForm.Close();

            // A second pilot, walloped, for the log and the brief.
            var voz = new WallopRecord { Callsign = "VOZ456", AircraftType = "A320", Departure = "YBBN", Destination = "YSSY", PilotCid = "7654321", ReasonCode = "B3_NO_RESPONSE", Detail = "No reply on 124.4 for 5 min", Actions = ActionsTaken.ContactMeSent | ActionsTaken.TextMessageSent, CreatedUtc = Now.AddMinutes(-3), Status = WallopStatus.WallopSent, WallopSentUtc = Now.AddMinutes(-2) };
            _store.Save(voz);
            _store.Save(new WallopRecord { Callsign = "JST789", ReasonCode = "B1_CONNECT_RUNWAY", CreatedUtc = Now.AddMinutes(-40), Status = WallopStatus.Closed, ClosedUtc = Now.AddMinutes(-30) });

            // T08: a supervisor sends a private message.
            _controller.OnPrivateMessage("ABC_SUP", "Hi, I saw your wallop. What is happening?", sentByMe: false);
            Pump(200);
            var brief = Application.OpenForms.OfType<BriefSupervisorForm>().FirstOrDefault();
            Check("T08", "Supervisor contact opens the brief",
                "A message from ABC_SUP opens \"A supervisor contacted you\" with ABC_SUP filled in and both walloped records selected.",
                brief != null && brief.SupervisorCallsign == "ABC_SUP" && brief.SelectedRecordIds.Count == 2
                && brief.SummaryText.StartsWith(BadVibesController.SummaryPrefix + " 0415Z (2 reports) - VOZ456"),
                brief == null ? null : Capture(brief, "brief-supervisor-contact", ("contactMessage", 1), ("supervisor", 2), ("records", 3), ("summary", 4), ("openChat", 5)));

            // T09: open the chat, then the controller presses Enter in vatSys.
            string summary = brief.SummaryText;
            Click(brief, "openChat");
            Pump(200);
            bool chatOpened = _bridge.LastChatCallsign == "ABC_SUP" && _bridge.LastChatText == summary;
            _controller.OnPrivateMessage("ABC_SUP", summary, sentByMe: true); // vatSys echo of the sent message.
            Check("T09", "Sent summary marks the records as briefed",
                "BadVibes opens the chat with ABC_SUP with the summary. When the summary is sent, both records show \"Supervisor briefed\" by ABC_SUP.",
                chatOpened && _store.GetOpen().All(r => r.Status == WallopStatus.SupervisorBriefed && r.SupervisorCallsign == "ABC_SUP"),
                null, "Summary: " + summary);

            // T10: more messages from the same supervisor do not open the form again.
            _controller.OnPrivateMessage("ABC_SUP", "Thanks, watching now.", sentByMe: false);
            Pump(100);
            Check("T10", "No repeat prompt",
                "A second message from ABC_SUP does not open the brief again, because nothing new needs a briefing.",
                !Application.OpenForms.OfType<BriefSupervisorForm>().Any());

            // T11: the pilot disconnects; the update needs a new briefing.
            _controller.OnPilotDisconnected("VOZ456");
            var vozNow = _store.Get(voz.Id);
            Check("T11", "Pilot disconnect is noted",
                "BadVibes adds \"Pilot disconnected from the network\" (automatic) and the record needs a briefing again.",
                vozNow.Updates.Any(u => u.Automatic && u.Text == "Pilot disconnected from the network") && vozNow.NeedsBriefing);

            // T12: the log.
            _controller.ShowLog();
            var log = Open<LogForm>();
            log.SetShowClosed(true);
            Pump(150);
            Check("T12", "Log lists open and closed records",
                "With \"Show closed records\" on, the log lists QFA123, VOZ456 (new updates) and JST789 (closed).",
                Find<ListView>(log, "list").Items.Count == 3,
                Capture(log, "wallop-log", ("showClosed", 1), ("list", 2), ("brief", 3)));
            log.Close();

            // T13: close a record.
            _controller.CloseRecord(record.Id);
            Check("T13", "Close a record",
                "A closed record has no label or strip marker (HasOpen is false) and stays in the log.",
                !_store.HasOpen("QFA123") && _store.Get(record.Id).Status == WallopStatus.Closed);

            // T14: an education case goes to the Pilot Feedback System, not to a supervisor.
            _controller.ShowNewWallop(Pilot("RXA321", "SF34", "YSWG", "YSSY", "1112223"));
            var feedbackForm = Open<WallopForm>();
            feedbackForm.SelectReason("B14_CHARTS");
            feedbackForm.SetDetail("Flew the superseded RNAV STAR, not the current chart");
            Pump(100);
            Capture(feedbackForm, "wallop-form-pilot-feedback", ("reason_B14_CHARTS", 1), ("detail", 2), ("pilotFeedback", 3));
            Click(feedbackForm, "pilotFeedback");
            var fb = _store.GetAll().First(r => r.Callsign == "RXA321");
            string clip = Clipboard.GetText();
            Check("T14", "Pilot feedback without a wallop",
                "Pilot feedback opens https://pilot-feedback.vatsim.net/ and puts the facts on the clipboard. No supervisor window opens. The record is closed and stays in the log.",
                _bridge.Urls.LastOrDefault() == "https://pilot-feedback.vatsim.net/"
                && clip.StartsWith("Pilot: RXA321 (SF34, YSWG-YSSY, CID 1112223)") && clip.Contains("CoC B14")
                && _bridge.LastHelpCallsign == "QFA123" && fb.Status == WallopStatus.Closed,
                null, "Feedback text: " + clip.Replace(Environment.NewLine, " / "));
        }

        private static PilotInfo Pilot(string cs, string type, string dep, string dest, string cid) =>
            new PilotInfo { Callsign = cs, AircraftType = type, Departure = dep, Destination = dest, Cid = cid, Name = "Sample Pilot" };

        private static T Open<T>() where T : Form
        {
            Pump(200);
            var form = Application.OpenForms.OfType<T>().Last();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(80, 80);
            form.TopMost = true;
            form.Activate();
            Pump(200);
            return form;
        }

        /// <summary>
        /// Posts a key press straight to the focused control of a harness window. Posted messages go only to
        /// that window, so a key can never reach another program, and the window does not need the foreground.
        /// For Ctrl, the harness sets the Ctrl state of its own thread only.
        /// </summary>
        private static void Press(Form form, Keys key, bool ctrl = false)
        {
            Control target = form;
            while (target is ContainerControl c && c.ActiveControl != null) target = c.ActiveControl;

            if (ctrl) SetCtrl(true);
            PostMessage(target.Handle, 0x0100 /* WM_KEYDOWN */, (IntPtr)(int)key, IntPtr.Zero);
            Pump(100);
            if (!target.IsDisposed) PostMessage(target.Handle, 0x0101 /* WM_KEYUP */, (IntPtr)(int)key, IntPtr.Zero); // The key can close the window.
            Pump(100);
            if (ctrl) SetCtrl(false);
        }

        private static void SetCtrl(bool down)
        {
            var state = new byte[256];
            GetKeyboardState(state);
            state[0x11] = state[0xA2] = (byte)(down ? 0x80 : 0); // VK_CONTROL, VK_LCONTROL
            SetKeyboardState(state);
        }

        private static T Find<T>(Control root, string name) where T : Control => (T)root.Controls.Find(name, true).First();

        private static void Click(Control root, string name)
        {
            var c = name == null ? root : root.Controls.Find(name, true).First();
            ((IButtonControl)c).PerformClick();
            Pump(150);
        }

        private static void Pump(int ms)
        {
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                Application.DoEvents();
                System.Threading.Thread.Sleep(10);
            }
        }

        private static void Check(string id, string name, string expected, bool passed, string image = null, string detail = null)
        {
            Results.Add((id, name, expected, passed, detail, image));
        }

        /// <summary>Saves the form as it is on screen, with a numbered box round each named control.</summary>
        private static string Capture(Form form, string fileName, params (string Control, int Number)[] callouts)
        {
            form.Activate();
            Pump(250);
            Rectangle bounds = WindowBounds(form);
            using (var bmp = new Bitmap(bounds.Width, bounds.Height))
            using (var g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.Location, Point.Empty, bounds.Size);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(Markup, 3))
                using (var brush = new SolidBrush(Markup))
                using (var font = new Font("Segoe UI", 10f, FontStyle.Bold))
                {
                    foreach (var (name, number) in callouts)
                    {
                        var c = form.Controls.Find(name, true).FirstOrDefault();
                        if (c == null || !c.Visible || c.Width == 0) continue;
                        var r = c.RectangleToScreen(c.ClientRectangle);
                        r.Offset(-bounds.X, -bounds.Y);
                        r.Inflate(3, 3);
                        g.DrawRectangle(pen, r);
                        var badge = new Rectangle(r.Left - 12, r.Top - 12, 24, 24);
                        g.FillEllipse(brush, badge);
                        TextRenderer.DrawText(g, number.ToString(), font, badge, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }

                string path = Path.Combine(_imageDir, fileName + ".png");
                bmp.Save(path, ImageFormat.Png);
                return "../images/" + fileName + ".png";
            }
        }

        private static string WriteReport(string root)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Offline test results");
            sb.AppendLine();
            sb.AppendLine("The screenshot renderer (`tools/ScreenshotRenderer`) made this file. Do not edit it by hand.");
            sb.AppendLine();
            sb.AppendLine($"Run: {DateTime.Now:yyyy-MM-dd HH:mm} local time. Result: {Results.Count(r => r.Passed)} of {Results.Count} tests passed.");
            sb.AppendLine();
            sb.AppendLine("| ID | Test | Expected result | Result | Evidence |");
            sb.AppendLine("|---|---|---|---|---|");
            foreach (var r in Results)
            {
                string evidence = r.Image != null ? $"![{r.Id}]({r.Image})" : (r.Detail ?? "Assertion only");
                sb.AppendLine($"| {r.Id} | {r.Name} | {r.Expected} | {(r.Passed ? "Pass" : "**Fail**")} | {evidence.Replace("|", "\\|")} |");
            }

            string dir = Path.Combine(root, "docs", "testing");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "offline-test-results.md"), sb.ToString());
            return sb.ToString();
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "BadVibes.sln"))) dir = dir.Parent;
            return dir?.FullName ?? Directory.GetCurrentDirectory();
        }

        // The window rectangle without the invisible resize border that Windows 10 and 11 add.
        private static Rectangle WindowBounds(Form form)
        {
            if (DwmGetWindowAttribute(form.Handle, 9 /* DWMWA_EXTENDED_FRAME_BOUNDS */, out RECT r, Marshal.SizeOf<RECT>()) == 0)
            {
                return Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom);
            }

            return form.Bounds;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out RECT value, int size);

        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool GetKeyboardState(byte[] state);

        [DllImport("user32.dll")]
        private static extern bool SetKeyboardState(byte[] state);

        private sealed class FakeBridge : IVatsysBridge
        {
            public string LastHelpCallsign, LastHelpText, LastChatCallsign, LastChatText;
            public IWin32Window OwnerWindow => null;
            public string MyCallsign => "ML-TBD_CTR";
            public IReadOnlyList<string> GetOnlineSupervisors() => new[] { "ABC_SUP", "XYZ_SUP" };

            public PilotInfo FindPilot(string callsign) => null;

            public BridgeResult OpenRequestSupervisor(string pilotCallsign, string wallopText)
            {
                LastHelpCallsign = pilotCallsign;
                LastHelpText = wallopText;
                return BridgeResult.Prefilled;
            }

            public BridgeResult OpenPrivateChat(string callsign, string text)
            {
                LastChatCallsign = callsign;
                LastChatText = text;
                return BridgeResult.Prefilled;
            }

            public readonly List<string> Messages = new List<string>(), Urls = new List<string>();
            public void ShowMessage(string text) => Messages.Add(text);
            public void OpenUrl(string url) => Urls.Add(url);
            public void ReportError(Exception ex) => Console.Error.WriteLine(ex);
        }
    }
}
