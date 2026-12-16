# BadVibes

BadVibes is a vatSys plugin. It helps a controller to request a VATSIM supervisor (a "wallop") about a pilot, quickly and with the correct information. It also keeps a record, so that the controller does not have to tell the supervisor the same information two times.

![The BadVibes wallop form](docs/images/wallop-form-complete.png)

## What BadVibes does

- Opens a wallop form for the selected aircraft from the vatSys menus, from a hotkey (default Ctrl+Shift+W), or from a click on the aircraft label.
- Gives ten reasons. Nine reasons have a VATSIM Code of Conduct section, for example "B3 Not responding to ATC or unattended". You select a reason with one number key.
- Records what you did before the wallop. It adds the time of each vatSys **Contact Me** that you sent to the pilot, for example "contact me sent 0405Z".
- Adds the VATSIM CID of the pilot to the wallop text and the summary. vatSys does not have the CID, so BadVibes reads it from the public VATSIM data feed. You can turn this off in the settings.
- Makes the wallop text and opens the vatSys **Request Supervisor** window with that text in it. You check the text and click **Send**. BadVibes never sends a message.
- Keeps a log of each wallop, with your updates and the times.
- When a supervisor sends you a private message, BadVibes shows a summary of all open wallops. One click opens the chat with the summary in it. You press Enter to send.
- Adds a note when the pilot disconnects.
- For a pilot who needs education and not a supervisor, puts the facts on the clipboard and opens the VATSIM Pilot Feedback System.
- Shows a "WLP" marker on the aircraft label and on the vatSys strip while a wallop is open (after you add the item to your profile).
- Works with OzStrips. Select the strip in OzStrips, then press the hotkey.

The fastest wallop is four actions: select the aircraft, press **Ctrl+Shift+W**, press a number key, press **Ctrl+Enter**. Then click **Send** in vatSys.

## Documentation

| Document | Contents |
|---|---|
| [Installation](docs/installation.md) | Install, update and remove BadVibes |
| [User guide](docs/user-guide.md) | How to wallop a pilot, update the record and brief a supervisor |
| [Label and strip setup](docs/label-and-strip-setup.md) | How to add the BadVibes item to Labels.xml and Strips.xml |
| [OzStrips](docs/ozstrips.md) | How to use BadVibes with OzStrips for DEL, SMC and ADC |
| [Settings](docs/settings.md) | All settings in settings.json |
| [Compatibility](docs/compatibility.md) | How BadVibes works with the plugins of VATPAC, VATMEX and VATNZ |
| [Future roadmap](docs/future-roadmap.md) | Functions that vatSys or OzStrips must make possible first |
| [Test strategy](docs/testing/test-strategy.md) | How BadVibes was tested, and what was not tested |
| [Known issues](docs/known-issues.md) | Known issues and what is not tested yet |
| [Developer guide](docs/developer.md) | Structure, build, and how BadVibes connects to vatSys |

## Requirements

- vatSys 0.4 (BadVibes was built against vatSys 0.4.9305.35667).
- Windows with .NET Framework 4.7.2 or later. vatSys needs this too.

## Build

```
dotnet build BadVibes.sln -c Release
dotnet test tests/BadVibes.Core.Tests -c Release
```

The plugin project references `vatSys.exe`, so vatSys must be installed. If vatSys is not in `C:\Program Files (x86)\vatSys`, add `-p:VatSysDir="<folder>"`. Refer to the [developer guide](docs/developer.md).

## Disclaimer

BadVibes is not an official product of VATSIM, VATPAC, VATMEX, VATNZ or the vatSys developers. Use it in agreement with the VATSIM Code of Conduct and the policies of your division. A wallop is for a real problem that needs a supervisor. Do not send a test wallop on the live network.

## Licence

MIT. Refer to [LICENSE](LICENSE).
