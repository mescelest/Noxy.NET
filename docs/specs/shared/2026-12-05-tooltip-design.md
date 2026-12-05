# Tooltip (Noxy.NET.UI.Shared)

## Intent

The app shows hints with the native `title` attribute (64 uses in 43 files). A native tooltip does not meet WCAG 2.2 1.4.13 (Content on Hover or Focus): it does not show on keyboard focus, it cannot be dismissed with Esc, and it disappears when the pointer
moves onto it. It also cannot be styled to match the app.

A `Tooltip` component in the shared library replaces it: it looks like the rest of the app and meets 1.4.13.

## Goals

- Shows when the pointer rests on the trigger, and when the trigger takes keyboard focus.
- **Dismissable:** Esc hides it without moving focus or the pointer.
- **Hoverable:** it stays open while the pointer is over the tooltip itself.
- **Persistent:** it stays until the pointer and the focus have left both the trigger and the tooltip, or Esc is pressed.
- Gives the trigger `aria-describedby` and the panel `role="tooltip"`, so a screen reader reads the text as the description.
- Placed by the existing `Popover` (flips and clamps at the window edges), styled with the existing `PopoverSurface`.

## Non-goals

- Touch: only the Windows client is in use, so there is no long-press behaviour.
- Rich content, links or buttons in a tooltip: it is text only. Anything interactive is a popover, not a tooltip.
- Replacing the other 63 `title` uses: a later step, once this one has been seen in the app.

## Approaches

1. **A `Tooltip` component that wraps the trigger, on top of `Popover` in manual mode (chosen).** Reuses the placement and the surface; `Popover` already has a manual mode for things that follow the pointer or the focus.
2. A global script that upgrades every `title` attribute. Touches nothing in the markup, but hides the behaviour, cannot be tested in the component's own terms, and gives no control over placement per use.
3. A CSS-only tooltip (`::after` with `attr(data-tip)`). No script, but it cannot flip at the window edge, cannot be dismissed with Esc, and cannot be hovered reliably.

## Design

- `Tooltip` has `Text` (required) and `ChildContent` (the trigger). It renders no box of its own that changes layout: the wrapper is `display: contents`, so the trigger keeps its place in the parent's layout.
- A small script module watches the trigger (`pointerenter`, `pointerleave`, `focusin`, `focusout`) and the panel (`pointerenter`, `pointerleave`), plus `keydown` for Esc. It opens after a short delay and closes after a short delay, so the pointer can cross
  the gap to the panel.
- While open, the first focusable element of the trigger (or the trigger itself) has `aria-describedby` set to the panel's ID; it is removed when closed.
- Unit-testable logic (the open/close decision from the pointer and focus state) lives in a small class in `Noxy.NET.UI.Shared/Models`, not in the script.
- First use: the connection status in the MediaPlayer header, which replaces its `title` with `<Tooltip Text="@ConnectionTitle">`.

## Left to the builder

- The delays (open and close). They are tunable behaviour; per the project's habit they should not be a hidden constant: settle in the plan whether they are parameters with defaults or a user setting.
- Whether a new CSS variable is needed for the tooltip surface (ask first; reuse `PopoverSurface` if it fits).
- The exact names of the script functions and the model class.

## Checks by hand

Only a compile check and unit tests of the model are possible from the command line. By hand: hover, keyboard focus (Tab), Esc, moving onto the tooltip, the window edge, and a screen reader reading the description.
