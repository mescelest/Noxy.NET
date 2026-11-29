# The right side of the footer

## Intent

The footer (the player bar) cannot collapse or wrap, so it decides how small the app window can be on the desktop. Its right side is the overloaded part: the time text, a full volume slider, the queue button, and the device picker with the name of the device,
which is `nowrap` and so can grow. The centre (the transport controls) cannot shrink, and the left side (the track) can already cut its text with an ellipsis.

The right side becomes smaller in a small window, so the footer fits in a narrower window. A wide window keeps the full bar: the name of the device and the volume slider stay.

## Goals

- The right side is the timer, a volume icon, the queue button and a device icon: about half as wide as now.
- The timer can show the time left, and in a small window it always does.
- The volume slider appears when it is wanted and not before.

## Non-goals

- A minimum window size for the app. That is the next step: once the footer is this small, its real minimum width is measured and set. Not part of this.
- The left side and the transport controls. The seek bar above the footer. A way to open the volume slider by touch (the Android client is not started).

## Design

```
Now:    1:23 / 3:45   🔊 ━━━━◯━━━   ☰▶   Desktop-PC 🖥
After (small window): 1:23 / 3:45   🔊            ☰▶   🖥     (hover 🔊 → a vertical slider opens above it; press 🔊 → mute)
Wide window keeps the slider in the bar: 🔊 ━━━━◯━━━
```

### The timer

- **Wide window:** the timer is a button. Pressing it switches between the time played and the time left, `0:10 / 3:00` and `-2:50 / 3:00`. The total stays in both.
- **Small window (compact):** the timer is only the time left, `-2:50`, always: no total, and it is not pressable.
- **No duration known** (the duration is zero today, which reads `/ 0:00`): `--:--` while there is no position either (nothing is playing, or the song is loading), in both sizes. A song that plays with no known length shows the time played alone, `0:10`.
  Neither is pressable, as there is nothing to count down to.
- **Look:** the minus is the plain `-`. The digits have fixed widths, so the timer does not move as the seconds change. The button's label says which time it shows (a screen reader announces "time played" or "time left").
- **The choice is a device preference**, like the sidebar and the table columns: stored on this device, restored at start-up, and removed by the device reset. The first value is the time played. The preference holds the choice of the wide window; the compact
  timer ignores it.
- The text is made by a function in `Presentation` (the time played, the time left, the total, hours and minutes as `m:ss` as now), so it is unit tested there.

### Small window

- A new flag in `breakpoints.css`, `--layout-footer-compact: 1`, set by `@media (max-width: 1280px)`. It is a new CSS variable (the project only writes media conditions in that file). The footer was found by hand to start getting tight at about 1234px, with
  the gap between its three parts in place; 1280px leaves some room above that.
- The component has to know the flag (it changes what the timer shows and whether it can be pressed), so it is read the way `NarrowWatcher` reads `--layout-narrow`: the script reads the flag from the document and tells .NET when it changes. `NarrowWatcher` can
  be made to read either flag.

### The volume

- **Wide window:** the volume icon with the horizontal slider next to it, in the bar, as it was. **Small window** (the flag of this spec): only the volume icon shows, and a vertical slider opens in a `Popover` above it, which is where the popups of the footer
  already open.
- The popover (small window only) opens when the pointer is over the icon, and when the icon is focused with the keyboard (the keyboard needs a way in). It closes when the pointer leaves, on Escape and on a press outside. There is no hover on touch; opening it
  by touch is left for when the Android client is started.
- The slider is the same slider: the preview while dragging, the value kept when it is let go, and the handling of the repeated last input stay as they are.
- **Mute:** pressing the icon mutes and unmutes, in a wide and in a small window alike (the size changes where the slider is, not what the icon does). Muting sets the volume to 0 and remembers the level it had; pressing again puts that level back. While the
  volume is 0 the icon shows the muted icon. Dragging the slider up from 0 is unmuting, and a level of 0 reached by the slider is the same as muted: pressing the icon then restores the last level above 0, or the level of the user setting "Volume when unmuting"
  (1 to 100, 50 unless changed) when there was none. The remembered level is not stored across restarts (the volume itself already is). Muting a device that is controlled from here sends it volume 0, as dragging the slider to 0 would, and unmuting sends the
  level back.
- The rule (what muting and unmuting do to the volume and the remembered level) is a small class in `Presentation`, so it is unit tested there.

### The device picker

- **Wide window:** as it was: the name of the device beside the icon (the list it opens shows the equalizer beside the device that has the session). **Small window:** only the icon; the name of the device is the tooltip and the accessible name of the button.
  The list it opens shows the animated equalizer of the playing song (`PlayingIndicator`) beside the active device, where the static `graphic_eq` icon was.

## Constraints

- Sizes are variables, not literals, in component styles; the only literal is the new media condition in `breakpoints.css`.
- `::deep` goes down the whole tree with `>`.
- A control looks like the rest of the UI: the existing popover surface, buttons and icon sizes.
- Mediaplayer text says "song" where it names things.

## What is left to the builder

- The icons of the volume and the device (the icon of the device can show a muted dot or a badge if that helps, not needed now).
- How long the volume popover stays after the pointer leaves, so it does not close on the way from the icon to the slider.
- How the new flag is read (extending `NarrowWatcher` or a sibling).

## Testing

- Unit tests: the mute rule (muting remembers the level, unmuting restores it, a slider level of 0 and then a press, nothing to restore, a drag up from 0, a level that is changed while muted), the timer text (played, left, total, an hour or more, no duration,
  compact), and the preference as the sidebar's is tested (stored, restored, a missing or unreadable value, a failing store, removed by the device reset).
- By hand: pressing the timer in a wide window; the compact timer below 1280px; the preference after a restart; the volume popover with the pointer and with the keyboard, and pressing the icon to mute and unmute (the slider and the icon follow); the device
  icon's tooltip; and that the footer fits in a narrower window than before.

## The setting "Volume when unmuting"

The level used when unmuting and there is no earlier level to go back to is an account setting, like `PrefetchCount`: an integer from 1 to 100, 50 unless the user changes it. It is declared in `SettingKey` and `SettingCatalog` (no migration: the integer table
exists, and a default is not stored), listed by the Settings page with a label and a help text, and read by `ISettingService.GetUnmuteVolume()` when the mute button is pressed. It is the same on all the devices of the user and pushed when changed. It is only
the fallback: with a remembered level, unmuting restores that level.
