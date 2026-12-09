# OzStrips

OzStrips is a separate vatSys plugin for aerodrome controllers (DEL, SMC and ADC). BadVibes does not add items to the OzStrips window. But you can wallop from OzStrips with the hotkey.

## How it works

When you select a strip in OzStrips, OzStrips also selects that aircraft in vatSys. The BadVibes hotkey works in the OzStrips window too. Thus, the hotkey opens the wallop form for the aircraft of the selected strip.

## Wallop from OzStrips

1. In OzStrips, click the strip of the aircraft.
2. Press **Ctrl+Shift+W**.
3. Make sure that the callsign on the wallop form is correct.
4. Press the number key of the reason.
5. Press **Ctrl+Enter**.
6. In the vatSys **Supervisor Help** window, click **Send**.

If the callsign on the wallop form is not correct, change it before you continue.

## Limits

- BadVibes cannot show the "WLP" marker on OzStrips strips.
- BadVibes cannot add a button to OzStrips.

These changes need work in OzStrips. Refer to the [Future roadmap](future-roadmap.md).

## Profiles

When BadVibes was tested, OzStrips was installed in the `Australia`, `Pacific` and `Mexico` profiles, and not in the `New Zealand` profile. In a profile without OzStrips, use the vatSys strips or the ground window. Then use the hotkey or **Tools** > **BadVibes Wallop...**.
