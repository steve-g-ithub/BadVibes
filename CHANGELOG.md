# Changelog

## 0.2.0 (December 2026)

- Records the time of each vatSys "Contact Me" message sent to the pilot, and shows the times in the wallop text, the summary and the pilot feedback text. A contact me after a briefing means that the record needs a new briefing.
- The CID comes from the public VATSIM data feed, because vatSys does not have it. This is one web request about every 30 seconds while the wallop form is open, and the new `LookUpCid` setting turns it off.
- The CID and flight data now follow the callsign if you type or change it. Before, a changed callsign kept the CID of the first pilot.
- A callsign with no flight data now shows "No flight data for this callsign." instead of asking you to type the callsign.

## 0.1.0 (pre-release, December 2026)

First version. Tested offline only (unit tests, offline UI tests, and a partial vatSys offline test). Not yet tested on the live VATSIM network. Refer to [Known issues](docs/known-issues.md).

- Wallop form for the selected aircraft, from **Windows** > **BadVibes** in the main window, the Tools menu of the radar and ground windows, a hotkey, or the label item.
- Ten reasons. Nine reasons have a VATSIM Code of Conduct section (revision 2026.2). Keys 1 to 9 and 0 select a reason.
- Actions taken, detail, and a wallop text with no colons and a maximum of 240 characters.
- Opens the vatSys Supervisor Help window with the wallop text. Falls back to the clipboard.
- Wallop log with updates, status and times. Stored in `%LOCALAPPDATA%\BadVibes`.
- Brief form when a supervisor sends a private message. Opens the chat with the summary. Detects the sent summary and the sent wallop.
- Automatic update when the pilot disconnects.
- Pilot feedback: copies the facts and opens the VATSIM Pilot Feedback System.
- Optional label item (`LABEL_ITEM_BADVIBES`) and strip item (`STRIP_BADVIBES`).
- Profile item check: a message if a profile update or another plugin removes the BadVibes label or strip item.
- Compatibility analysis of the VATPAC, VATMEX and VATNZ plugins, and a read-only scan script (`tools/compat-scan.ps1`).
- Windows use the colours of the active vatSys profile and the vatSys window font.
