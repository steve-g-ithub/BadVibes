# Label and strip setup

BadVibes has two optional items for your vatSys profile:

| Item | Where | What it does |
|---|---|---|
| `LABEL_ITEM_BADVIBES` | `Labels.xml` | Shows "WLP" on the aircraft label while the aircraft has an open wallop. Left-click opens the wallop. Right-click opens the log. |
| `STRIP_BADVIBES` | `Strips.xml` | Shows "WLP" on the vatSys strip while the aircraft has an open wallop. |

vatSys 0.4 does not send clicks on plugin strip items to the plugin. Thus, a click on the strip item does nothing. To wallop from a strip, select the strip, then press the hotkey. Refer to the [Future roadmap](future-roadmap.md).

BadVibes does not change your profile files. You must add the items yourself.

## Before you start

1. Close vatSys.
2. Make a copy of `Labels.xml` and `Strips.xml` in the profile folder. If you make an error, you can put the copy back.

Profile updates from your division can replace `Labels.xml` and `Strips.xml`. After a profile update, do this procedure again.

## Add the label item

1. Open `Documents\vatSys Files\Profiles\<profile name>\Labels.xml` in a text editor.
2. Find `<Label Type="Normal"`.
3. In that label, find the `DataLine` that has `LABEL_ITEM_WARNING`.
4. Add this line after the `LABEL_ITEM_WARNING` line:

   ```xml
   <Item Type="LABEL_ITEM_BADVIBES" LeftPadding="1" />
   ```

5. Do steps 2 to 4 again for `<Label Type="Extended"`.
6. Optional: do steps 2 to 4 again for the ground labels, for example `GroundDeparture` and `GroundArrival`.
7. Save the file.
8. Start vatSys.

Do not add `LeftClick`, `MiddleClick` or `RightClick` attributes to this item. BadVibes handles the clicks.

An example is in [samples/Labels-snippet.xml](../samples/Labels-snippet.xml).

## Make the label item always visible

By default, the label item shows only when the aircraft has an open wallop. If you want a click target on every label, set `LabelAlwaysVisible` to `true` in `settings.json`. Then each label shows a small "w". Refer to [Settings](settings.md).

## Add the strip item

1. Open `Documents\vatSys Files\Profiles\<profile name>\Strips.xml` in a text editor.
2. Find `<StripItem Type="FlightRules"/>`. It is near the `Callsign` item.
3. Add this line after it:

   ```xml
   <StripItem Type="STRIP_BADVIBES" MinLength="3"/>
   ```

4. If your profile has more than one strip layout, do steps 2 and 3 again for each layout.
5. Save the file.
6. Start vatSys.

An example is in [samples/Strips-snippet.xml](../samples/Strips-snippet.xml).

The `New Zealand` profile has no `Strips.xml` file. You cannot add the strip item to that profile.

## If vatSys does not start

1. Close vatSys.
2. Put back the copy of the file that you changed.
3. Start vatSys.
4. Do the procedure again. Make sure that each line is in the correct place and that each quotation mark is closed.
