// Puts the cursor in the box where the text of the line is edited, with the text selected.
export function FocusText(root) {
    const input = root.querySelector(".text-slot input");
    if (!input) return;

    input.focus();
    input.select();
}
