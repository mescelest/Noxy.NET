# Search box and Search page polish

Follow-up to `2026-12-01-global-search-design.md`, after the first hands-on use.

## Intent

The box should open where the user's eye is and not jump while typing, Enter should act on the row the user chose, and the Search page should read as a page: clear tabs, a field inside the search, and a results card that stands out.

## Goals

- Enter (and Shift/Ctrl+Enter) acts on the selected row, whatever it is (song, artist, album, playlist, "show in page").
- The box keeps its field at one fixed place, near the top of the window, while the results grow downwards.
- Search page: tabs that are easy to gauge, a "new search" button in the header, the field inside the selected search, the artists/albums/playlists in cards that adapt to the width.

## Non-goals

- No change to ranking, the service, tab state or the hotkey.
- No new setting.

## Constraints

- Reuse existing controls and tokens (`docs/UI-GUIDE.md`); small buttons. A new CSS variable needs the user's OK first.
- `Noxy.NET.UI.Shared` is shared with other apps: the tab look is built in the media player, not by changing `TabSet`.

## Approaches

- **Tabs**: (A) reuse `TabSet` as is; (B) a page-specific strip styled like the organiser's tabs (chosen). `TabSet` has no close button or add slot, and its panels would own the result view, which the page already manages through state.
- **Box position**: (A) the dialog reserves its full height at once and is anchored near the top (chosen); (B) keep the content-sized dialog and pin it with `margin-top`. A is what the user asked for: the bar never moves.
- **Cards**: (A) one card with three columns; (B) three cards with breakpoints (chosen by the user).

## Design

### Box

- **Enter bug** (cause to confirm by a test first): Enter makes the field commit its text, which calls `ChangeQuery` and resets `_selected` to 0 before the key-up is handled. `ChangeQuery` does nothing when the text equals the one already searched. If the
  committed text is new, the selection is reset as today.
- The dialog gets its full height from the start, with the field at the top and the list area reserved below it (empty until there is a query). Anchored near the top of the window, not centred. Done in the box's own CSS via the `data-search-box` attribute; the
  shared `Dialog` stays as it is unless it cannot be done there *(builder's call)*.

### Search page

- **Header**: the page name and a **New search** button on the end side. Its icon is the plain `search` icon (a composed badge with a small `add` was tried and dropped: it did not look good). Small button, Outline or Ghost with the icon plus a short label *(my
  call: icon with label "New search", the label hidden on a narrow window; the user may want icon only)*.
- **Tabs**: filled tabs in the organiser's style, each with a minimum width and a maximum width, the selected one visibly joined to the content below it. The close button is a small icon inside the tab, shown clearly on the selected tab and on hover. The strip
  does not stretch the tabs to the full row; it scrolls sideways when full. The `+` goes.
- **Field**: moves from the header into the body, above the results, inside the selected search. With no tab, the page shows the field and the empty text; typing makes the first tab as today.
- **Results card** (replaces the open band): the artists, albums and playlists are cards with a title, a fixed number of visible lines (about five rows, `--size-card-height` as today) and their own scroll. Layout by the width of the page (container query, as
  `SectionSettings` does):
    - wide: three cards side by side;
    - medium: artists and albums side by side, the playlists card full width below;
    - narrow: three cards stacked.
      A group with no result has no card, and the remaining cards share the row. The scrollbar of a card sits inside the card, so there is a clear gap between the cards and the tab bar. The breakpoints are two container widths in the page CSS *(builder picks
      the values from the card widths; no new variable unless the user agrees)*.
- Songs stay in the media table below.

### Tests

- Enter with a row below the first selected acts on that row (a test on the selection when the same query is committed again).
- By hand: the box's field stays put while typing; the three card layouts at three widths; tabs with many searches; close and new search buttons.

## Left to the builder

- How to anchor the box (CSS on `data-search-box` or a `Dialog` option).
- The exact breakpoints, tab widths and number of visible card rows.
- The split of the page into components (see Built below).

## Built

- `Pages/Search.razor` only composes components (pages have no CSS or JS of their own): `SearchNewButton` (header button), `SearchTabs` (the strip), `SearchPanel` (the field, and the results or the opening box).
- The selected tab is `data-selected` (a bool attribute, with `aria-selected` beside it for assistive technology); the tab and the panel are one piece because the strip leaves room for the tab to cover the panel's top edge.
- A tab with no query shows the opening box again, the same as no tab.
- In the result view the artist, album and playlist rows have the row menu first and the play button after it, both of the same size.
- The box's field has no tooltip. The new-search button has the plain `search` icon.
- `EmptyState` has no margin of its own; the callers decide.
