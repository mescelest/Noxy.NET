# Hotkey input: design

## Intent

The media player lets the user choose the key combination that opens the search box (see `docs/specs/mediaplayer/2026-12-01-global-search-design.md`). The user should not have to type `Ctrl+KeyK` as text: they click the field and press the combination. The
control that does this knows nothing about the media player, so it lives in `Noxy.NET.UI.Shared` and can be used by any app that lets a user choose a hotkey.

## Goals

- A form control, `InputControlHotkey`, that **shows a combination** and **records a new one** when it is clicked.
- It takes `Value` / `ValueChanged` and an `Error` like the other form controls, so a page uses it the way it uses `InputControlText`.
- The recorded combination is raised as one text in a fixed shape, so the app can store it and compare it: the set modifiers in the order `Ctrl`, `Alt`, `Shift`, `Meta`, then `KeyboardEvent.code`, joined by `+` (for example `Ctrl+Shift+KeyF`).
- While recording, the field says so on screen and to a screen reader (`aria-live`).
- Keyboard and mouse: the field is a button, so it is reached with Tab and started with Enter, Space or a click.

## Non-goals

- Any rule about which combinations are allowed (a modifier is required, a clash with another binding is refused). The control **validates nothing**; the app checks the value it gets and passes a refusal message back in as `Error`.
- Showing a friendly name for a key (`KeyK` as `K`). The control shows the value it is given; an app that wants a friendlier text formats it before it passes it in *(my call: the control would otherwise have to know every key name and language)*.
- Recording a modifier on its own (pressing only Ctrl). A combination is raised when a key that is not a modifier goes down.
- Chords of several keys in a row.

## Anti-goals

- A combination that is recorded and also acted on: while recording, the key press must not reach the rest of the page (for example the hotkey that opens the search box, or the browser's own shortcuts).
- A field that stays in the recording state after the user has gone elsewhere.

## Contract

`InputControlHotkey` (in `Noxy.NET.UI.Shared/Components/InputControls`):

| Parameter       | Type                     | Meaning                                                                                                   |
|-----------------|--------------------------|-----------------------------------------------------------------------------------------------------------|
| `Value`         | `string?`                | The combination shown, in the shape above. Empty or null shows the placeholder.                           |
| `ValueChanged`  | `EventCallback<string?>` | Raised with the recorded combination.                                                                     |
| `Error`         | `string?`                | A refusal message shown under the field; the field is marked invalid for a screen reader while it is set. |
| `Placeholder`   | `string?`                | Shown when there is no value and the field is not recording.                                              |
| `RecordingText` | `string?`                | Shown while recording. Default: "Press a key combination".                                                |
| `Disabled`      | `bool?`                  | The field cannot be clicked.                                                                              |

Behaviour:

- A click starts recording. The next keydown with a key that is not a modifier is raised as the combination and ends recording.
- **Escape** (with no modifier) cancels, and so does **blur**. Neither raises `ValueChanged`.
- While recording, the key press is stopped from going further (default action and propagation).
- The control never changes `Value` itself: the app sets it from `ValueChanged`, or refuses it and sets `Error`.

## Approaches

- **A. A button and a small script (chosen).** The button shows the value; the script listens for the next key while recording and calls back once. No state outside the control.
- **B. A text field that parses what the user types.** Rejected: the user would have to know the key codes, and a combination such as Ctrl+Shift+F cannot be typed into a text field without also acting.

## Tests

The control is a Razor component with a script, so the unit tests cannot drive it. By hand: click the field, press Ctrl+Shift+F (the value becomes `Ctrl+Shift+KeyF`); click, press Escape (nothing changes); click, then click elsewhere (recording ends, nothing
changes); click and press the combination that opens the search box (the box does not open); an `Error` shows under the field.
