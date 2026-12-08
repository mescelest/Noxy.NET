# Phone settings

Bring the settings page of the phone app closer to the Windows app: more settings, closer rows, categories.

## Layout

- Short values (checkbox, number, theme, read-only values) stand beside the label in a column of one width, with the help button after them.
- Selects, text fields and sliders stand under the label; the help button is at the end of the label line.
- "Remove downloads" is an outlined confirm button. The theme is the sun and moon switch of the Windows app.
- Each category is a card, as in the Windows app. The four buttons of the device card are in a 2x2 grid.

## Categories

Account, Playback, Volume, Files, Search, This device.

Left out: volume wheel step and search hotkey (no wheel or keyboard), unmute volume and export patterns (nothing on the phone uses them),
the lyrics editor settings (for later; the text size stays under Playback).

## Built

`Components/Settings` of the Android app: `SettingRow` is the layout of every row, `SettingsGroup` is a category.
