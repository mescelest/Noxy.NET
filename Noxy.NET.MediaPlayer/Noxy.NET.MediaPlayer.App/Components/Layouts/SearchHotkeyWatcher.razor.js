const selectorBox = "dialog[data-search-box]";
const selectorOtherDialog = "dialog[open]:not([data-search-box])";
const selectorField = "input";
const functionOpen = "Open";

let handler = null;

// The combo has to match exactly: the key and each of the four modifiers, held or not. A key that is held down does not open the box again.
function Matches(event, combo) {
    return event.code === combo.code
        && event.ctrlKey === combo.ctrl
        && event.altKey === combo.alt
        && event.shiftKey === combo.shift
        && event.metaKey === combo.meta
        && !event.repeat;
}

// With a combo that has a modifier the key works while a field is focused, and the box does not open over another dialog. Pressed with the box already open, it focuses the field of the box.
export function Watch(reference, combo) {
    Unwatch();

    handler = event => {
        if (!Matches(event, combo)) return;
        if (document.querySelector(selectorOtherDialog)) return;

        // Decided here, not after the round trip to the app: by then the browser has handled the key.
        event.preventDefault();

        const box = document.querySelector(selectorBox + "[open]");
        if (box) {
            box.querySelector(selectorField)?.focus();
            return;
        }

        reference.invokeMethodAsync(functionOpen);
    };
    window.addEventListener("keydown", handler);
}

export function Unwatch() {
    if (!handler) return;

    window.removeEventListener("keydown", handler);
    handler = null;
}
