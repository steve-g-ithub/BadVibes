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

## Testing on the live network

BadVibes has two kinds of test result. A function is either tested on the live VATSIM network, or tested offline only (unit tests, offline windows and a partial vatSys offline test).

The live tests were on 13 and 16 December 2026, connected as ATC. A connection as an observer is not tested. vatSys sends a **Contact Me** only for a valid ATC connection, so BadVibes is not expected to record contact me times for an observer.

### Tested on the live network

- The vatSys Supervisor Help window opens with the wallop text in it (0.1.0).
- BadVibes detects a **Contact Me** that you sent, and shows its time in the form (0.2.0).
- BadVibes reads the CID from the VATSIM data feed (0.2.0). The CID in the form matched the feed for the pilot that was tested. A pilot who has just connected has no CID until the feed lists them.

### Tested offline only

These functions need the network, and a live test is not done yet:

- the detection of a sent wallop and of a sent summary;
- the flight data for a callsign that you type;
- the brief form when a supervisor sends a message;
- the label and strip markers, and the label item clicks;
- the hotkey with an OzStrips strip selected.
