# Choose which fields the online lyrics lookup searches by

Date: 2026-12-22. Status: approved.

## Intent

In the "Find lyrics online" dialog (Windows), leave a field out of the search without erasing its text.

## Behaviour

- Title, Artist and Album each have a checkbox. Only Title is ticked by default.
- An unticked field is greyed out, keeps its text and is not searched.
- The ticks are remembered as a setting on the device.
- Searching needs Title or Artist to be both ticked and filled in. Without that, Search is disabled, and on opening the dialog shows its hint instead of searching.
- Album is greyed out while Title is unticked, because the server ignores an album without a title. Its own tick is kept.
- Unticking affects the search only. All three texts are still used to name the saved lyrics, as now.

## Approaches

- **Checkboxes in the dialog; unticked terms are not sent (chosen).** The server already accepts missing terms, so only the app changes.
- **Clear a field to leave it out (today).** The text is lost and has to be typed again. Not chosen.

## Tests

Which terms are sent for each combination of ticks, and when Search is allowed.

## Left to the builder

Where the setting is stored among the device settings, and how the checkboxes are labelled for screen readers.

## Built

2026-12-22.

- `LyricsLookupFields` (Presentation) says which fields are on and gives the terms that are searched for. `LyricsLookupFieldStorage` keeps it in the device preferences under `lyricsLookupFields`, three characters of `0`/`1`; "Reset preferences" removes it.
- `LyricsLookupField` (WindowsApp) is one checkbox and one text box; the dialog uses three. The checkboxes are read out as "Search by title", "Search by artist" and "Search by album".
- The dialog reads the ticks on each opening, before it decides between the hint and a search.
- Unit tests cover the two Presentation types and the reset. There are no component tests; the dialog was compile-checked only.
