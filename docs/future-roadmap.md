# Future roadmap

This document lists functions that BadVibes does not have. Most of them need a change in vatSys or in OzStrips first. Each item tells you why BadVibes cannot do it now and what change would make it possible.

The research for this document used vatSys 0.4.9305.35667 and the OzStrips source code on GitHub (December 2026).

## Needs a change in vatSys

### Send the wallop from BadVibes

**Now:** BadVibes opens the vatSys Supervisor Help window with the wallop text in it. You click **Send**.

**Why:** The vatSys plugin interface has no method to send a wallop. The method that sends a wallop is internal to vatSys.

**Necessary change:** a public vatSys method, for example `Network.SendWallop(string message)`.

**Note:** Even with this method, BadVibes must ask you before it sends. A wallop goes to all supervisors.

### Send the summary to the supervisor from BadVibes

**Now:** BadVibes opens the private chat with the summary in it. You press **Enter**.

**Why:** The vatSys plugin interface has no method to send a private message. vatSys gives plugins a public event for private messages that come in (`Network.PrivateMessagesChanged`), but not a method to send one.

**Necessary change:** a public vatSys method, for example `Network.SendPrivateMessage(string callsign, string message)`.

### Stable access to the vatSys windows

**Now:** To open the Supervisor Help window and to put text in it, BadVibes finds the vatSys menu item and the text boxes by their internal names (`requestSupervisorToolStripMenuItem`, `textField`, `messageBox`). These names are not part of the plugin interface. A vatSys update can change them.

**If a name changes:** BadVibes cannot put the text in the window. It tells you, and the text is on the clipboard. You paste it with **Ctrl+V**.

**Necessary change:** a public vatSys method to open the Supervisor Help window with a text, for example `MMI.OpenRequestSupervisorWindow(string text)`, and an optional text for `MMI.OpenPMWindow`.

### Plugin menu items in the Messages category

**Now:** BadVibes is in **Windows** > **BadVibes** in the main window.

**Why:** vatSys 0.4 does not show plugin items in the Messages category. It looks for the insert position in the Settings menu, not in the Messages menu. Refer to [Known issues](known-issues.md).

**Necessary change:** vatSys uses `messagesToolStripMenuItem` for the Messages category. Then BadVibes can move **Wallop...** next to **Request Supervisor...**.

### Click on the vatSys strip item

**Now:** The `STRIP_BADVIBES` item shows "WLP", but a click on it does nothing.

**Why:** vatSys 0.4 sends clicks on plugin label items to the plugin (`CustomLabelItem.OnMouseClick`). It does not do this for plugin strip items. The `CustomStripItem.OnMouseClick` field exists, but vatSys does not call it.

**Necessary change:** vatSys calls `CustomStripItem.OnMouseClick` when you click a plugin strip item.

### A BadVibes item in the aircraft menu

**Now:** You open BadVibes from the **BadVibes** and **Tools** menus, the hotkey or the label item.

**Why:** Plugins can add items to the window menus (`MMI.AddCustomMenuItem`). They cannot add items to the aircraft menu that opens from the callsign on a label or a strip.

**Necessary change:** a plugin interface to add items to the aircraft menu.

### Add the label and strip items without a profile change

**Now:** You must add `LABEL_ITEM_BADVIBES` and `STRIP_BADVIBES` to `Labels.xml` and `Strips.xml` yourself. A profile update can remove them.

**Why:** vatSys shows only the items in the profile files. Some plugins replace the profile files to add their items. BadVibes does not, because that removes the changes of other plugins and of the division.

**Necessary change:** a way for a plugin to add an item to the labels and strips of the profile without a change to the files. Another possible solution: divisions add `LABEL_ITEM_BADVIBES` to their profiles. vatSys shows nothing for the item if BadVibes is not installed.

## Needs a change in OzStrips

### A BadVibes button and marker on OzStrips strips

**Now:** You select the strip in OzStrips and press the hotkey. BadVibes cannot show "WLP" on an OzStrips strip.

**Why:** OzStrips has no interface for other plugins.

**Possible change:** a request to the OzStrips maintainers (<https://github.com/maxrumsey/OzStrips>) for one of these:

- a public event when a strip is clicked, with a modifier key, or
- a way for another plugin to add a short marker to a strip, or
- a small interface that BadVibes can call to get the selected strip.

## Needs a change in the VATSIM Pilot Feedback System

### Fill the feedback form from BadVibes

**Now:** BadVibes puts the facts on the clipboard and opens <https://pilot-feedback.vatsim.net/>. You paste the text.

**Why:** The Pilot Feedback System has no published API and no published way to fill its form from a link. In September 2026, a VATSIM Radar user asked for a link that starts a feedback report for a CID and wrote: "I can't see a clear way to start a feedback based on CID, eg with a direct link" (<https://github.com/VATSIM-Radar/vatsim-radar/issues/1850>).

**Necessary change:** a link format that fills the pilot CID, callsign, time and description, or an API for authorised controllers. The PFS policy (VATSIM-POL-PTD-25F, version 1.0) says that intake "could be integrated somehow into VATSIM ATC tools if desired and supported".

## Changes in BadVibes that need no vatSys change

| Item | Description |
|---|---|
| Plugin manager | Add BadVibes to the vatSys plugin manager, so that users can install and update it from vatSys. |
| Division reasons | Let a division add reasons in `settings.json`, for example for local procedures. |
| Language | Spanish text for VATMEX controllers. |
| Settings window | Change the settings in vatSys, not in a text file. |
