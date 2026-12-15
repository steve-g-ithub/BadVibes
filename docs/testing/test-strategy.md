# Test strategy

BadVibes has four levels of test. Levels 1 to 3 do not use the VATSIM network. Level 4 is user acceptance testing (UAT) on the live network.

| Level | What | Where | Status |
|---|---|---|---|
| 1 | Unit tests | `tests/BadVibes.Core.Tests` | Automatic. Refer to the results below. |
| 2 | Offline UI tests with screenshots | `tools/ScreenshotRenderer` | Automatic. The tool writes `docs/testing/offline-test-results.md` when you run it. |
| 3 | vatSys offline test | vatSys started with no network connection | Partly done. Refer to [Known issues](../known-issues.md). |
| 4 | Live network user acceptance tests | VATPAC, VATMEX and VATNZ, up to TMA | Not done yet. |

## Level 1: unit tests

The unit tests check:

- the wallop text: callsign, flight data, Code of Conduct section, detail, actions, no colons, maximum length, no line breaks;
- the supervisor summary: time order, updates, more than one record;
- form validation: callsign, reason, detail for Other;
- the reason list: unique codes, keys 1 to 9 and 0;
- the status rules: when a record needs a briefing;
- the log file: save and load, removal of old closed records, copies, callsign lookup;
- the settings file: defaults, a file with some settings only, hotkey text;
- the controller: sent wallop, supervisor callsigns, pilot disconnect, contact me times;
- the wallop form: the CID follows the callsign.

Run them with:

```
dotnet test tests/BadVibes.Core.Tests -c Release
```

## Level 2: offline UI tests

The screenshot tool opens the real BadVibes windows. A fake vatSys takes the place of the network. The tool sends key presses and clicks, checks the result, and saves a marked-up screenshot. The tests cover the full procedure: open, select a reason with a number key, Other with no detail, Ctrl+Enter, sent wallop, no duplicate, updates, supervisor contact, briefing, no repeat prompt, pilot disconnect, log, and close.

## Level 3: vatSys offline test

This test makes sure that vatSys loads BadVibes and that the menus and windows work in vatSys. It does not connect to the network.

1. Install BadVibes in one profile. Refer to [Installation](../installation.md).
2. Start vatSys and select the profile. Do not connect.
3. Open the vatSys error window. Make sure that it has no error from "BadVibes" or "Plugins".
4. Make sure that **Windows** in the main window has **BadVibes** with **Wallop...** and **Log...**.
5. Open **Tools** in the radar window and in the ground window. Make sure that each has **BadVibes Wallop...**.
6. Select **Windows** > **BadVibes** > **Wallop...**. Type a test callsign, for example `TEST1`, and press **Enter**. Press **2**. Press **Ctrl+Enter**.
7. Make sure that BadVibes tells you that it could not open the Request Supervisor window, because vatSys is not connected.
8. Select **Windows** > **BadVibes** > **Log...**. Make sure that the log has `TEST1`.
9. Close the record of `TEST1`.
10. Close vatSys. Start vatSys again. Make sure that the log still has the record of `TEST1` (show closed records).

## What these tests do not cover

| Item | Why | Covered by |
|---|---|---|
| The vatSys Supervisor Help window opens with the text in it | vatSys must be connected to open it | UAT |
| A wallop that vatSys sends | Needs the network, and a real reason | UAT |
| A private message from a real supervisor | Needs the network | UAT |
| A contact me that vatSys sends, and its time | Needs the network and a pilot | UAT |
| The CID of a typed callsign | Needs online pilots | UAT |
| The label item and its clicks | Needs traffic on the radar screen | UAT, or the Sweatbox |
| The strip marker | Needs traffic | UAT, or the Sweatbox |
| OzStrips strip selection with the hotkey | Needs traffic in OzStrips | UAT, or the Sweatbox |
| Other division colour schemes | The offline screenshots use the Australia profile colours | UAT |
| Performance with many labels | Needs traffic | UAT |
