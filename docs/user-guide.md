# User guide

This guide tells you how to wallop a pilot with BadVibes, how to add updates, and how to brief a supervisor.

A wallop sends a request for help to the VATSIM supervisors. Use a wallop only for a real problem that you cannot solve on the frequency. Before you wallop, try to solve the problem: repeat the instruction, send a contact me, or send a text message.

## Summary of the procedure

| Step | Action | Keys |
|---|---|---|
| 1 | Select the aircraft on the radar screen, on the ground screen, on a vatSys strip, or in OzStrips. | Click |
| 2 | Open the wallop form. | Ctrl+Shift+W |
| 3 | Select the reason. | 1 to 9, or 0 for Other |
| 4 | Start the wallop. | Ctrl+Enter |
| 5 | In the vatSys **Supervisor Help** window, check the text and click **Send**. | Click |

## Open the wallop form

You can open the form in four ways. All four use the aircraft that you selected.

| From | How |
|---|---|
| Hotkey | Press **Ctrl+Shift+W** in any vatSys window, OzStrips included. You can change the hotkey. Refer to [Settings](settings.md). |
| Main window | Select **Windows** > **BadVibes** > **Wallop...**. |
| Radar or ground window | Select **Tools** > **BadVibes Wallop...**. |
| Aircraft label | Left-click the BadVibes label item. You must add this item first. Refer to [Label and strip setup](label-and-strip-setup.md). |

The wallop form in vatSys uses the colours of your profile:

![The wallop form in vatSys](images/vatsys-wallop-form.png)

If the wallop form opens but the number keys do nothing, click the form once. Then press the number key. Refer to [Known issues](known-issues.md).

If no aircraft is selected, the form opens with an empty callsign. Type the callsign, then press **Enter**. Enter moves the cursor out of the callsign box, so that the number keys select a reason.

If the aircraft already has an open wallop, BadVibes opens that wallop record. It does not make a second wallop. Refer to [Add an update](#add-an-update).

## Complete the wallop form

![The wallop form when it opens](images/wallop-form-new.png)

| No. | Item | Description |
|---|---|---|
| 1 | Callsign | The callsign of the selected aircraft. You can change it. |
| 2 | Flight data | The aircraft type, the departure and destination airports, the pilot's VATSIM CID and name. vatSys gives the type, airports and name. vatSys does not have the CID, so BadVibes reads it from the public VATSIM data feed, which can take a few seconds to show it. The CID goes into the wallop text. The name does not. If you type or change the callsign, BadVibes looks up the data for that pilot. A pilot who is not online, or who connected in the last 15 seconds or so, has no CID yet. If you set `LookUpCid` to `false` in [settings](settings.md), the CID stays empty. |
| 3 | Reasons | Ten reasons. Nine reasons have a section of the VATSIM Code of Conduct. Press a number key to select a reason. |
| 4 | Detail | Optional text, for example the instruction that the pilot did not obey. It is necessary for **Other**. |
| 5 | Actions taken | What you did before the wallop. The supervisor sees these actions. If you used the vatSys **Contact Me** menu in the last 2 hours, BadVibes ticks **Contact me sent** and adds the time. The wallop text has the last three times. You cannot clear the box when it has a time. Refer to [Contact me times](#contact-me-times). |
| 6 | Wallop text | The text that BadVibes puts in the vatSys Request Supervisor window. It updates while you type. |
| 7 | Wallop | Saves the wallop and opens the vatSys Request Supervisor window. Ctrl+Enter does the same. |
| 8 | Pilot feedback | For a pilot who needs education, not a supervisor. Refer to [Send pilot feedback](#send-pilot-feedback). |
| 9 | Save as draft | Saves the record, but does not open the Request Supervisor window. |

### Contact me times

BadVibes records the time when you send a **Contact Me** from vatSys to a pilot. It uses the times as follows:

- A new wallop includes each contact me that you sent to that pilot in the last 2 hours.
- A contact me that you send after the wallop goes into the open record. The record then needs a new briefing.
- The wallop text, the supervisor summary and the pilot feedback text show the last three times, for example "contact me sent 0405Z 0409Z".

BadVibes does not see:

- a contact me that you typed yourself (tick **Contact me sent**; the text then has no time);
- a contact me that you sent before you last started vatSys;
- a contact me that another controller sent.

When you close a record, BadVibes forgets the contact me times of that pilot.

### Reasons
The reasons use the VATSIM Code of Conduct, revision 2026.2 (22 September 2026). Refer to <https://vatsim.net/docs/policy/code-of-conduct>.

| Key | Code of Conduct | Reason |
|---|---|---|
| 1 | B3 | Not responding to ATC or unattended |
| 2 | B8(a) | Not complying with ATC instruction |
| 3 | B8(c) | Unable to fly as directed |
| 4 | B14 | Unable to fly IFR per current charts |
| 5 | B8(b) | Airspace infringement |
| 6 | B1 | Connected on a runway or taxiway |
| 7 | B2/B9 | Paused or sim rate, not approved |
| 8 | B6 | Simulated hijack or unlawful act |
| 9 | A1/A16 | Abusive conduct, frequency misuse |
| 0 | None | Other. You must type a detail. |

The Code of Conduct has no section for slewing or teleporting. For these, use **Other** and type a detail.

The number keys work when the cursor is not in a text box. When the form opens, the cursor is not in a text box, so you can press a number at once.

![Key 3 selects B8(c)](images/wallop-form-key-select.png)

| No. | Item | Description |
|---|---|---|
| 1 | Selected reason | Key 3 selected B8(c). |
| 2 | Wallop text | The text now has the Code of Conduct section and the reason. |

### Other

When you press **0**, BadVibes selects **Other** and puts the cursor in **Detail**. If you click **Wallop** with no detail, BadVibes shows an error. The form stays open.

![Other with no detail](images/wallop-form-other-error.png)

| No. | Item | Description |
|---|---|---|
| 1 | Other | The selected reason. |
| 2 | Detail | Type the reason here. |
| 3 | Error | Tells you what to correct. |

### Send the wallop

![A complete wallop form](images/wallop-form-complete.png)

| No. | Item | Description |
|---|---|---|
| 1 | Reason | B8(a), not complying with an ATC instruction. |
| 2 | Detail | What the pilot did. |
| 3 | Actions taken | What you did before the wallop. **Contact me sent** shows the time of the last contact me. |
| 4 | Wallop text | The text for the supervisor. The maximum is 240 characters. vatSys changes a colon to a space in a wallop, so BadVibes does not use colons. |
| 5 | Wallop | Starts the wallop. |

1. Click **Wallop**, or press **Ctrl+Enter**.
2. BadVibes saves the record. The status is "Wallop not sent yet".
3. BadVibes selects the aircraft in vatSys and opens the vatSys **Supervisor Help** window. The wallop text is in **Message To SUP**. The text is also on the clipboard.
4. Check the text.
5. Click **Send** in the vatSys window.
6. When vatSys sends the wallop, BadVibes changes the status to "Wallop sent" and records the time.

BadVibes never clicks **Send** for you.

If BadVibes cannot put the text in the vatSys window, it tells you. Then click in **Message To SUP**, press **Ctrl+V** and click **Send**.

If vatSys is not connected to the network, vatSys cannot open the **Supervisor Help** window. BadVibes tells you this. The wallop text stays on the clipboard.

## Send pilot feedback

The VATSIM Pilot Feedback System (PFS) is for a pilot who "may benefit from further education, guidance, or follow-up following an issue". It is not a replacement for a wallop. If you need a supervisor now, wallop.

Use pilot feedback for a knowledge problem that does not need a supervisor now. For example, a pilot who cannot fly the current STAR (B14), or who connected on a runway (B1).

![Pilot feedback for an education case](images/wallop-form-pilot-feedback.png)

| No. | Item | Description |
|---|---|---|
| 1 | Reason | B14, unable to fly IFR per current charts. |
| 2 | Detail | The facts. |
| 3 | Pilot feedback | Starts the feedback. |

1. Complete the wallop form.
2. Click **Pilot feedback**.
3. BadVibes puts the facts on the clipboard and opens <https://pilot-feedback.vatsim.net/> in your browser. It does not open the Request Supervisor window.
4. BadVibes closes the record. The record stays in the log.
5. In the Pilot Feedback System, start a new report and paste the text with **Ctrl+V**.
6. Check the text, then submit it.

You can also click **Pilot feedback** on an open wallop record, for example after the supervisor has dealt with the matter. BadVibes adds an update to the record.

The feedback text has one fact on each line: the pilot, the date and time, your callsign, the Code of Conduct section and detail, your actions with the contact me times, each update, and the time of the wallop. It does not have opinions. The PFS policy asks for descriptions "limited to facts and devoid of opinions".

Notes:

- The PFS has no public interface to fill its form. Thus, you must paste the text.
- In January 2026, the PFS policy (VATSIM-POL-PTD-25F, version 1.0) limited new reports "primarily to Network Supervisors". If the system does not let you submit, give the text to a supervisor.
- Send the feedback soon. The Pilot Training Department can suspend a pilot until training is complete only if the incident is "less than 96 hours old".

## Add an update

After the wallop, the situation can change. Add each change to the record, so that the supervisor gets it.

![The wallop record](images/record-form.png)

| No. | Item | Description |
|---|---|---|
| 1 | Status | Draft, Wallop not sent yet, Wallop sent, Supervisor briefed, or Closed. "New updates are not briefed yet" shows if you added an update or sent a contact me after the briefing. |
| 2 | Summary | The text that the supervisor gets for this wallop. |
| 3 | Updates | Each update, with the time in UTC. BadVibes adds "(automatic)" to updates that it adds. |
| 4 | Quick updates | One click adds the text of the button. |
| 5 | New update | Type an update and press Enter. |
| 6 | Brief supervisor | Opens the brief form for this wallop. |
| 7 | Wallop again | Opens the Request Supervisor window again with the wallop text. |
| 8 | Close record | Closes the record. The label and strip markers go away. The record stays in the log. |

To open the record:

- Wallop the same aircraft again (hotkey, menu or label), or
- Left-click the "WLP" label item, or
- Open the log and double-click the record.

When the pilot disconnects, BadVibes adds the update "Pilot disconnected from the network".

## Brief a supervisor

When a supervisor sends you a private message, BadVibes opens the brief form. It does this only when you have a wallop that the supervisor did not get. BadVibes opens the form one time for each supervisor in two minutes.

BadVibes knows that a callsign is a supervisor if:

- the callsign ends with `_SUP`, or
- vatSys shows the callsign with the SUP or ADM rating.

![A supervisor contacted you](images/brief-supervisor-contact.png)

| No. | Item | Description |
|---|---|---|
| 1 | Contact message | The supervisor and the time of the message, and the number of wallops that the supervisor did not get. |
| 2 | Supervisor callsign | The supervisor that sent the message. You can select another online supervisor or type a callsign. |
| 3 | Wallops to include | BadVibes selects each wallop that the supervisor did not get. Select or clear wallops as necessary. |
| 4 | Summary | The text for the supervisor, in time order. You can change it. |
| 5 | Open chat with summary | Opens the vatSys private chat with the supervisor. The summary is in the text box and on the clipboard. |

1. Check the summary.
2. Click **Open chat with summary**.
3. In the vatSys chat window, press **Enter** to send the summary.
4. When vatSys sends the summary, BadVibes changes the status of each included wallop to "Supervisor briefed".

If you add an update or send a contact me after the briefing, the record needs a new briefing. The next brief includes that record again.

To brief a supervisor at a different time, click **Brief supervisor** in the record or in the log.

**Copy summary** puts the summary on the clipboard only. Use it if you want to send the summary in a different way.

## Use the log

Select **Windows** > **BadVibes** > **Log...**, or right-click the "WLP" label item.

![The wallop log](images/wallop-log.png)

| No. | Item | Description |
|---|---|---|
| 1 | Show closed records | Shows the closed records too. BadVibes keeps closed records for 7 days. |
| 2 | Records | Each wallop. Amber text: the supervisor did not get this wallop or its new updates. Grey text: closed. |
| 3 | Brief supervisor | Opens the brief form with each wallop that needs a briefing. |

Double-click a record, or select it and press **Enter**, to open it.

## Times

BadVibes shows all times in UTC, for example `0415Z`.
