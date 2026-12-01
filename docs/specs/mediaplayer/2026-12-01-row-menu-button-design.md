# Row menu button on hover — design

## Intent

A right-click menu is hard to discover. Every list row that has one also shows a ⋮ button when the pointer is on the row, so the menu is obvious. The button does exactly what a right click does (same handler, so a click on an unselected row acts on that row,
on a selected row on every selected row).

## Scope

- New: song tables (`MediaFileTable`: Library, playlists, artist/album/genre pages), `QueueList`, `LyricsList`.
- Changed: the lyrics editor line, from always visible to hover only (it already has its own slot at the end of the line).
- Unchanged: `MetadataItemList` and the sidebar playlists already have a hover-only ⋮ button.

## Design

- One component, `RowMenuButton` (`Components/Scaffolding`): a ghost `more_horiz` icon button with a label, `OnClick` carrying the `MouseEventArgs`. A click and a double click on it do not reach the row (no select, no play). The component is the last cell of
  the row.
- Each table gets one more track after its columns, `calc(var(--size-control-xs) + var(--size-gap-xxxs))` wide (the button and 4 px) (`TableLayout.TrackMenu`, `ToGridTemplateWithMenu()`), and an empty header cell above it. The space is always there, so nothing
  moves when the button shows.
- Visible while the row is hovered or has focus inside, hidden otherwise but never removed, so a keyboard reaches it. Always visible in the narrow and touch layouts, as the existing ⋮ buttons are.
- The menu opens at the pointer, as a right click does.

## Non-goals

No change to any menu's items.

## Approaches

A button floating over the end of the row was built first and rejected after seeing it: it sat on top of text. A reserved trailing track (chosen) costs a narrow always-empty gap and never covers anything.
