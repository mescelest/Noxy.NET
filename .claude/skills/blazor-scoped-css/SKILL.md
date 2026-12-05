---
name: blazor-scoped-css
description: Use before writing or changing any *.razor.css, or any style that reaches a component tag (a class on <InputGroupSelect>, <EmptyState>, <WebForm>, <PageHeader> and so on) in this repo. Covers the ::deep rules of Blazor CSS isolation as this project uses them, which element a class lands on, and the project's other CSS rules.
---

# Scoped CSS in Noxy.NET

The mistake this skill exists for: styling something a child component renders with a selector that starts at the child's class, e.g. `.InviteForm .expiry ::deep > .TemplateInputGroup > ...`, so that nothing applies and the style silently does nothing. The
user has corrected this several times (2026-12-02, 2026-12-04). The exact cause of the 2026-12-04 case was not proven. What is established in this repo: a plain `.class` rule on a class given to a child component *reaches that child's root*
(`AdminUserRow.razor.css` styles `.cell` on `<Ellipsis class="cell">`), but anything *inside* the child needs `::deep`, and the form that has worked is a chain that starts at a plain element of your own markup. Do not guess; follow the steps.

## The rule

1. A scoped rule reaches **elements written in this component's own markup** (plain `<div>`, `<form>`, ...) and the **root element of a child component** you gave a class to. Anything else a child component renders is out of reach without `::deep`.
2. To style something a child component renders, **start from a plain element of this component** (or the root type-name class, e.g. `.InviteForm`) and write `::deep >` followed by **every level down to the target, each joined with `>`**:

   ```css
   .body ::deep > .WebForm > fieldset > .expiry > .TemplateInputGroup > .wrapper > .control { ... }
   ```

    - `::deep` is always followed by `>`; the chain keeps `>` all the way down (never a descendant space), so a class name used deeper in another component cannot match by accident.
    - Do not start the chain at the child's class (`.expiry ::deep > ...`): that form did not take effect on 2026-12-04. Start at an element you wrote, so the first step is certain.
3. **Find the element the class lands on and every element in between** by reading the child component's `.razor` (and its `.razor.css` for the rules you must beat). Do not assume the class is on the root. Known cases:
    - `InputControlText` puts the class on the inner `<input>`; the box around it is `.TemplateInputControlTextual`, so: `::deep > .TemplateInputControlTextual > .search` (see `PageHeader.razor.css`).
    - `InputGroupText/Select/...`: root `.InputGroupX` (carries the class you gave it) `> .TemplateInputGroup > .wrapper > .control > .InputElementX`. The field width comes from `--input-flex` (set `--input-flex: 1 1 auto` on an element of yours above the form
      to make fields fill the column); `InputGroupSelect.razor.css` sets `align-self: flex-start` on `.control`, so a full-width select needs `align-self: stretch; width: 100%` on `.control` and `flex: 1 1 auto; min-width: 0` on the select.
    - `WebForm`: root `<form class="WebForm">` `> fieldset >` your fields.
    - `PageHeader`: `.PageHeader > .start | .center | .end`, content you pass sits inside those.
4. The child's own rule must lose: your chain must be at least as specific as the child's (a longer `>` chain nearly always is). If the child sets a property with a longer chain, match its chain.
5. A class you pass in is **merged** into the child's root class list (`CssClass`), so `.expiry` is a class on the root, not a replacement.

## Check before saying it works

- Open the compiled file `Noxy.NET.MediaPlayer.WindowsApp/obj/Debug/<tfm>/scopedcss/Components/<Folder>/<Component>.razor.rz.scp.css` after a build and read the selector; the scope attribute (`[b-xxxx]`) must sit on the element you wrote in your own markup,
  followed
  by the `::deep` chain.
- Razor and CSS cannot be driven from the CLI. Compile-check the App, then **tell the user plainly that the look is unchecked** and list what to look at. Never claim a layout works from the CSS alone.

## The project's other CSS rules (all apply)

- Class names you add are lowercase kebab-case (`.header-counts`); the root type-name class (`.InviteRow`) is the framework's and stays.
- Use existing tokens (`--size-*`, `--color-*`, `--animation-length-*`); `StyleRuleTest` rejects size, duration and colour literals. A new CSS variable needs the user's yes first.
- Pages (`Pages/*.razor`) never get a `.razor.css`; make a component.
- A component's root has no outer margin; the caller sets spacing (row-gap of what holds it).
