// Puts the cursor in the text of a line, which was just added.
export function FocusLine(root, key) {
    const input = root.querySelector(`li[data-item="${key}"] input.text-input`);
    input?.focus();
}
