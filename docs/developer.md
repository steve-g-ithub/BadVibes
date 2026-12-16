# Developer guide

## Structure

| Project | Depends on vatSys | Contents |
|---|---|---|
| `src/BadVibes.Core` | No | Data model, wallop text, log storage, settings, all windows, and the controller that connects them. |
| `src/BadVibes` | Yes | The vatSys plugin: MEF export, menu items, hotkey, label and strip items, network events, and `VatsysBridge`. |
| `tests/BadVibes.Core.Tests` | No | xUnit tests for the core. |
| `tools/ScreenshotRenderer` | No | Offline UI tests. It drives the real windows with a fake vatSys, saves marked-up screenshots to `docs/images`, and writes `docs/testing/offline-test-results.md`. |

`BadVibes.Core` does not reference vatSys. This lets the tests, the screenshot tool and CI run without vatSys. The core gets all vatSys functions through `IVatsysBridge`.

## Build

You need the .NET SDK (version 8 or later). The projects target .NET Framework 4.7.2 through the `Microsoft.NETFramework.ReferenceAssemblies` package, so Visual Studio is not necessary.

```
dotnet build BadVibes.sln -c Release
dotnet test tests/BadVibes.Core.Tests -c Release
```

The plugin project references `vatSys.exe` and `RossCarlson.Vatsim.Network.dll` from the vatSys folder. The default folder is `C:\Program Files (x86)\vatSys`. For a different folder:

```
dotnet build src/BadVibes -c Release -p:VatSysDir="D:\vatSys"
```

The output is in `src/BadVibes/bin/Release/net472`. Copy `BadVibes.dll` and `BadVibes.Core.dll` to the vatSys `Plugins` folder. Do not copy `vatSys.exe` or the other vatSys files.

CI (`.github/workflows/ci.yml`) builds and tests the core and the tests only, because CI has no vatSys.

## Offline UI tests and screenshots

```
dotnet build tools/ScreenshotRenderer -c Release
tools\ScreenshotRenderer\bin\Release\net472\ScreenshotRenderer.exe
```

The tool shows windows on the screen for about 20 seconds. It posts key messages directly to its own windows, so a key press cannot go to another program, and it does not need the foreground window. Screenshots capture the BadVibes windows only.

## How BadVibes connects to vatSys

| Function | vatSys interface | Plugin interface? |
|---|---|---|
| Load the plugin | MEF `[Export(typeof(IPlugin))]` | Yes |
| Menu items | `MMI.AddCustomMenuItem` (Windows category in the main window, Tools in the radar and ground windows; the Messages category does not work in vatSys 0.4) | Yes |
| Selected aircraft | `MMI.SelectedTrack`, `MMI.SelectedGroundTrack` | Yes |
| Flight data | `Track.GetFDR`, `Track.GetPilot` | Yes |
| Label item and click | `ILabelPlugin.GetCustomLabelItem`, `CustomLabelItem.OnMouseClick` | Yes |
| Strip item | `IStripPlugin.GetCustomStripItem` | Yes. vatSys does not call `OnMouseClick` for strip items. |
| Private messages in and out | `Network.PrivateMessagesChanged` | Yes |
| Contact me times | A sent private message that starts with "Please contact me on " (the vatSys 0.4 **Contact Me** text) | The text is not a public API |
| Pilot data for a typed callsign | `Network.GetOnlinePilots`, `FDP2.GetFDRs` | Yes |
| Pilot CID | Not from vatSys. `CidDirectory` in `BadVibes.Core` reads `https://data.vatsim.net/v3/vatsim-data.json` | Not applicable |
| Sent wallop | `Network.SystemMessagesChanged` (message "(WALLOP) ...") | Yes |
| Pilot disconnect | `Network.OnlinePilotsChanged` (`Removed`) | Yes |
| Online supervisors | `Network.GetOnlineATCs`, `NetworkATC.Rating` | Yes |
| Open a private chat | `MMI.OpenPMWindow` | Yes |
| Window colours and font | `Colours.GetColour`, `MMI.eurofont_winsml` | Yes |
| Errors | `Errors.Add` | Yes |
| Open Supervisor Help | Click the main menu item `requestSupervisorToolStripMenuItem` | **No** |
| Put text in Supervisor Help | Text box `textField` in `vatsys.RequestHelpWindow` | **No** |
| Put text in a private chat | Text box `messageBox` in `vatsys.ChatWindow` | **No** |

The three items that are not in the plugin interface are in `VatsysBridge`. If one of them fails, BadVibes falls back to the clipboard and tells the controller. BadVibes never clicks **Send** and never sends a network message. The only web request is the CID read from the public VATSIM data feed, and the `LookUpCid` setting turns it off. Refer to the [Future roadmap](future-roadmap.md).

## Threads

vatSys calls `GetCustomLabelItem` and `GetCustomStripItem` on its draw path for each label and strip. These methods only read `WallopStore.HasOpen`, which reads an immutable set without a lock.

vatSys raises network events on network threads. The plugin sends each event to the user interface thread with `MMI.InvokeOnGUI`. All controller and window code runs on the user interface thread.

`WallopStore` is thread safe. It gives copies of records, and it writes the log file through a temporary file after each change.

## Look

The windows use the vatSys colour identities (`WindowBackground`, `GenericText`, `InteractiveText`, `NonInteractiveText`, `WindowButtonDepressed`, `WindowButtonSelected`, `WindowWarning`, `WindowEmergency`) and the vatSys window font (Terminus bold, 16 px). Buttons are raised 3D and sunken when pressed, the same as the vatSys `GenericButton`. The plugin reads the colours from the active profile. Outside vatSys, the core uses the values of the VATPAC Australia profile.

## Code of Conduct reasons

`WallopReason.All` holds the reasons and their VATSIM Code of Conduct sections (revision 2026.2). If VATSIM changes the Code of Conduct, update the sections and labels, but do not change the `Code` values. The log file stores the codes.

## Release

1. Update `Version` in `Directory.Build.props` and add an entry to `CHANGELOG.md`.
2. Build in Release.
3. Run the unit tests and the offline UI tests.
4. Make a zip file with `BadVibes.dll`, `BadVibes.Core.dll`, `LICENSE` and `README.md`.
5. Make a GitHub release and attach the zip file.
