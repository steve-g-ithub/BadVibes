# Installation

## Before you start

- Close vatSys.
- Make sure that you have vatSys 0.4. BadVibes was built against vatSys 0.4.9305.35667.
- Download the latest release zip file from the [BadVibes releases page](https://github.com/steve-g-ithub/BadVibes/releases). Under **Assets**, select `BadVibes-<version>.zip`. It contains the files `BadVibes.dll` and `BadVibes.Core.dll`. To build the files yourself, refer to the [developer guide](developer.md).

## Unblock the zip file

Windows marks files from the internet as blocked. vatSys cannot load a blocked plugin.

1. Right-click the zip file.
2. Select **Properties**.
3. On the **General** tab, select **Unblock**.
4. Click **OK**.
5. Extract the zip file.

## Install for one profile

Use this procedure if you want BadVibes in one vatSys profile only.

1. Open the folder of the profile. The default folder is `Documents\vatSys Files\Profiles\<profile name>`.
2. Open the `Plugins` folder. If the folder does not exist, make it.
3. Make a folder with the name `BadVibes` in the `Plugins` folder.
4. Copy `BadVibes.dll` and `BadVibes.Core.dll` into the `BadVibes` folder.
5. Start vatSys and select the profile.

Do steps 1 to 4 again for each profile that you use. For example, `Australia`, `Pacific`, `Mexico` and `New Zealand`.

## Install for all profiles

Use this procedure if you want BadVibes in all profiles. You must have administrator permission.

1. Open `C:\Program Files (x86)\vatSys\bin\Plugins`.
2. Make a folder with the name `BadVibes`.
3. Copy `BadVibes.dll` and `BadVibes.Core.dll` into the `BadVibes` folder.
4. Start vatSys.

Do not install BadVibes in a profile folder and in the program folder at the same time.

## Make sure that BadVibes is installed

1. Start vatSys and select a profile.
2. In the main vatSys window, open the **Windows** menu.
3. Make sure that it has a **BadVibes** item with **Wallop...** and **Log...**.
4. If the item is not there, open the vatSys error window. Look for an error from "BadVibes" or "Plugins".

## Optional: add the label and strip marker

BadVibes can show "WLP" on the aircraft label and on the vatSys strip while a wallop is open. A click on the label item also opens BadVibes. You must add the item to your profile. Refer to [Label and strip setup](label-and-strip-setup.md).

## Where BadVibes keeps its data

BadVibes keeps its files in `%LOCALAPPDATA%\BadVibes`:

| File | Contents |
|---|---|
| `settings.json` | Your settings. BadVibes makes this file with the default settings when it starts the first time. Refer to [Settings](settings.md). |
| `wallops.json` | The wallop log. It holds callsigns, VATSIM CIDs and contact me times. |
| `profile-items.json` | The BadVibes label and strip items that each profile had at the last start. Refer to [Compatibility](compatibility.md). |

BadVibes does not keep its data in `Documents`, because many computers copy `Documents` to cloud storage. The log contains the CIDs of other VATSIM members.

## Update

1. Close vatSys.
2. Replace `BadVibes.dll` and `BadVibes.Core.dll` with the new files.
3. Start vatSys.

The update keeps your settings and your log.

## Remove

1. Close vatSys.
2. Delete the `BadVibes` folder from the `Plugins` folder.
3. If you also want to remove your settings and your log, delete `%LOCALAPPDATA%\BadVibes`.
4. If you added the label or strip item, remove it from `Labels.xml` and `Strips.xml`. If you do not remove it, vatSys shows nothing for that item.
