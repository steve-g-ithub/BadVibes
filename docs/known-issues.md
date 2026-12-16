# Known issues

These issues were found in tests with vatSys 0.4.9305.35667, with no network connection.

## The wallop form can open without the keyboard focus

**Symptom:** You open the wallop form from **Windows** > **BadVibes**. The number keys do not select a reason.

**Workaround:** Click the wallop form once. Then press the number key.

**Status:** In the test, the vatSys main window stayed the active window after the form opened. BadVibes activates the form after the menu closes, but the test could not prove that this works. The test used scripted mouse clicks. A click by a person can give a different result. The live tests check this.

## vatSys does not show plugin items in the Messages menu

**Symptom:** A plugin that adds an item to the **Messages** category of the main vatSys window does not get a menu item. vatSys shows no error.

**Cause:** For the Messages category, vatSys 0.4 looks for the insert position in the **Settings** menu (`toolStripSeparatorMessagesFinal` in `setupToolStripMenuItem`). The Settings menu does not have that separator, so vatSys does not add the item.

![The Messages menu with no plugin items](images/vatsys-messages-menu-no-plugin-items.png)

**Effect on BadVibes:** BadVibes is in **Windows** > **BadVibes**, the same as OzStrips and the VATPAC plugin. Refer to the [Future roadmap](future-roadmap.md).

## Not tested on the live network

Tested on the live network, 13 and 16 December 2026, connected as ATC. A connection as an observer is not tested. vatSys sends a **Contact Me** only for a valid ATC connection, so BadVibes is not expected to record contact me times for an observer.

The tested functions are:

- the vatSys Supervisor Help window with the wallop text in it (0.1.0);
- the detection of a sent contact me, and its time in the form (0.2.0);
- the CID from the VATSIM data feed (0.2.0). The CID in the form matched the feed for the pilot that was tested. A pilot who has just connected has no CID until the feed lists them.

These functions need the network, and are tested offline only:

- the detection of a sent wallop and of a sent summary;
- the flight data for a callsign that you type;
- the brief form when a supervisor sends a message;
- the label and strip markers, and the label item clicks;
- the hotkey with an OzStrips strip selected.
