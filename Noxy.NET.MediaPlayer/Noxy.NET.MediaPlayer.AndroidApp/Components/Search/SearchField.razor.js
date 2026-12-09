// Taking the focus off the field is what makes Android put the keyboard away.
export function CloseKeyboard(root) {
    root.querySelector("input")?.blur();
}
