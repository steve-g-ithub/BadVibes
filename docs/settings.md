# Settings

BadVibes reads its settings from `%LOCALAPPDATA%\BadVibes\settings.json` when vatSys starts. When BadVibes starts the first time, it makes this file with the default settings.

To change a setting:

1. Close vatSys.
2. Open `settings.json` in a text editor.
3. Change the value.
4. Save the file.
5. Start vatSys.

If the file has an error, BadVibes uses the default settings and shows an error in the vatSys error window. If you remove a setting from the file, BadVibes uses the default value for that setting.

## All settings

| Setting | Default | Description |
|---|---|---|
| `Hotkey` | `"Control+Shift+W"` | The key that opens the wallop form for the selected aircraft. Use `Control`, `Shift` and `Alt` with one key, for example `"Control+Alt+F8"` or `"F11"`. Use `"None"` to turn off the hotkey. |
| `LabelAlwaysVisible` | `false` | `false`: the label item shows only when the aircraft has an open wallop. `true`: every label shows `LabelIdleText`, so that every label has a click target. |
| `LabelMarkerText` | `"WLP"` | The text of the label and strip item when the aircraft has an open wallop. |
| `LabelIdleText` | `"w"` | The text of the label item when `LabelAlwaysVisible` is `true` and the aircraft has no open wallop. |
| `PromptOnSupervisorContact` | `true` | `true`: BadVibes opens the brief form when a supervisor sends you a private message and you have a wallop that the supervisor did not get. |
| `NoteWhenPilotDisconnects` | `true` | `true`: BadVibes adds an update when the pilot of an open wallop disconnects. |
| `KeepClosedDays` | `7` | The number of days that BadVibes keeps closed records in the log. BadVibes removes older closed records when vatSys starts. Open records stay until you close them. |
| `PilotFeedbackUrl` | `"https://pilot-feedback.vatsim.net/"` | The page that **Pilot feedback** opens. Change it only if VATSIM moves the Pilot Feedback System. |
| `LookUpCid` | `true` | `true`: BadVibes reads the CID of the pilot from the public VATSIM data feed (`https://data.vatsim.net/v3/vatsim-data.json`), because vatSys does not have it. This is one web request about every 30 seconds while the wallop form is open. The request has no callsign, CID or other data of yours in it. `false`: BadVibes makes no web request and the CID stays empty. |
| `SupervisorCallsignSuffixes` | `["_SUP"]` | BadVibes knows that a callsign that ends with one of these is a supervisor. BadVibes also knows a callsign with the SUP or ADM rating as a supervisor. |

## Choose a hotkey

The default hotkey, Ctrl+Shift+W, is not a default vatSys key. Other plugins can use the same key. If the hotkey does not open BadVibes, set a different key.

BadVibes uses the hotkey in all vatSys windows. When BadVibes uses the key, vatSys and other plugins do not get it.

## Example

An example file is in [samples/settings.json](../samples/settings.json).
