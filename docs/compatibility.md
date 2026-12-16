# Compatibility with other plugins

Each division keeps its own vatSys profile with its own plugins. This page tells you where BadVibes and other plugins use the same parts of vatSys, and what the result is.

## Scope and method

| Item | Value |
|---|---|
| Date | 9 December 2026 |
| vatSys | 0.4.9305.35667 |
| Profiles | Australia and Pacific (VATPAC), Mexico (VATMEX), New Zealand (VATNZ) |
| Method | Static analysis. Each plugin build was decompiled and read for the parts of vatSys that BadVibes also uses. The plugins were not run together, except one offline start of the Australia profile. |
| Repeat the scan | `tools/compat-scan.ps1` (read-only) |

A static analysis shows what the code can do. It cannot show every effect at run time. The live tests must confirm the results.

## Results by plugin

| Plugin | Profiles | Where it meets BadVibes | Result |
|---|---|---|---|
| OzStrips | Australia, Pacific, Mexico | Selects the vatSys track when you select a strip. Has its own label items (`OZSTRIPS_BAY`, `OZSTRIPS_REMARKS`, `OZSTRIPS_CLX`). Has keys in its own window. Its key **W** (last transmit highlight) does not check Ctrl or Shift. | Compatible. BadVibes uses the track selection. Ctrl+Shift+W in the OzStrips window goes to BadVibes only. If you change the BadVibes hotkey to one key without Ctrl, do not use an OzStrips key. |
| HoldPlugin 1.0.0 | Australia | Changes vatSys code at run time (Harmony): strip route points and their text, strip mouse clicks on route points, radar display keys (hold key, default F8), and position report methods. | No direct conflict. It does not change plugin label or strip items, menus, messages or the Request Supervisor window. Because it changes vatSys code, the live tests must include this profile. |
| HoldPlugin | Mexico | Changes vatSys code at run time (Harmony): route times and RAM checks. | No conflict found. |
| HoldPlugin 0.1.6 | Pacific | Strip items `HoldPlugin_Indicator_*`. | Compatible. It answers only for its own items. |
| BARS | All (program folder) | Label item `BARS_PILOT`. Can add its item to `Labels.xml`. | Compatible. BARS edits `Labels.xml` as XML and keeps a backup, so the BadVibes item stays. |
| Events Plugin | Australia only (program folder) | Replaces all of `Labels.xml` or `Strips.xml` if the file does not contain `LABEL_EVENT` or `STRIP_EVENT`. | Compatible today: the Australia profile has both items. If a profile update removes them, the Events Plugin replaces the files and the BadVibes items go. BadVibes then reports this (refer to [Protection](#protection-in-badvibes)). |
| MMFR Custom Labels | Mexico | Label item `LABEL_ITEM_RNVCAP`, strip item `AssignedSSRMX`. | Compatible. It answers only for its own items. |
| dti-window | Australia, Pacific | A system-wide keyboard hook for its own key, which passes every key on. Changes the selected track for a short time and then restores it. | Compatible. If you press the BadVibes hotkey while dti-window has changed the selection, check the callsign on the wallop form. |
| RouteUtil, SRC-System | New Zealand | RouteUtil writes to the clipboard. | Compatible. BadVibes and RouteUtil each replace the clipboard only when you use them. |
| WindowManager | All (program folder) | Saves and restores the position of all open windows. Closes extra arrival list windows only. | Compatible. It can restore the position of BadVibes windows. |
| ATIS Plugin, Fullscreen Plugin, Maestro, MumbleReconnect, VATPAC Plugin, VATNZ Plugin, Discord Plugin, VATMEX WeatherLive, Plugin Manager | Various | Menu items only, or nothing that BadVibes uses. The ATIS Plugin deletes only `.wav` files in the profile `Temp` folder. | Compatible. |

No plugin uses the item types `LABEL_ITEM_BADVIBES` or `STRIP_BADVIBES`, the menu name **BadVibes**, or Ctrl+Shift+W as a hotkey with Ctrl and Shift.

## Shared parts of vatSys

| Part | How BadVibes uses it | Why it does not conflict |
|---|---|---|
| Menus | **Windows** > **BadVibes** in the main window. **Tools** > **BadVibes Wallop...** in the radar and ground windows. | The same method as OzStrips and the VATPAC plugin. The name is unique. |
| Label and strip items | `LABEL_ITEM_BADVIBES`, `STRIP_BADVIBES` | vatSys asks each plugin in turn. BadVibes answers only for its own two item types, and all the other plugins found answer only for their own. |
| Hotkey | Ctrl+Shift+W, in all vatSys windows | Not a vatSys key and not a key of the plugins found. You can change it or turn it off in `settings.json`. |
| Profile files | Reads `Labels.xml` and `Strips.xml` at start. Never writes them. | BadVibes cannot remove the items of other plugins. |
| Network messages | Listens to private, system and pilot events. | vatSys sends each event to all listeners. BadVibes does not stop or change messages, and never sends one. It makes one separate web request, the CID read from the public VATSIM data feed, which the `LookUpCid` setting turns off. |
| Clipboard | Writes the wallop text, the summary or the feedback text when you ask for it. | Only when you click. |
| vatSys code | No changes at run time. | BadVibes does not use Harmony or any other patch method. |
| Libraries | None. BadVibes has no third-party DLLs. | No version conflict with the libraries of other plugins. |
| Data | `%LOCALAPPDATA%\BadVibes` | Not in a profile or a plugin folder. |

## Protection in BadVibes

- **Profile item check.** At each start, BadVibes records whether `LABEL_ITEM_BADVIBES` and `STRIP_BADVIBES` are in the profile files. If an item was there at the last start and is not there now, BadVibes shows one message in the vatSys error window. This finds a profile update, or a plugin that replaced the file.
- **No profile edits.** BadVibes does not add its items to the profile files. You add them yourself, so you control the change.
- **Fallback.** If a vatSys update changes the Request Supervisor window, BadVibes puts the text on the clipboard and tells you to paste it.

## When a division updates its profile or plugins

1. Start vatSys offline with the profile.
2. Look at the vatSys error window for a message from BadVibes or from another plugin.
3. Make sure that **Windows** > **BadVibes** is there.
4. If you use the label or strip item, make sure that it is still in the profile files.
5. To check new plugin code, run `tools/compat-scan.ps1` and compare the result with this page.
