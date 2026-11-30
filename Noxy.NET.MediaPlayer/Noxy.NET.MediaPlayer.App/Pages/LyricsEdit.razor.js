let handler = null;

// The stamp key: S, with no modifier, while no box, button or link has the focus (a letter in a box is a letter, and Enter or Space on a button is the button's). Calls the method once for each press.
export function Watch(dotNetReference, methodName) {
    Unwatch();

    handler = event => {
        if (event.code !== "KeyS" || event.ctrlKey || event.altKey || event.metaKey || event.shiftKey || event.repeat) return;

        const target = event.target;
        if (target instanceof HTMLElement && target.closest("input, textarea, select, button, a, [contenteditable], [role='button']")) return;

        event.preventDefault();
        dotNetReference.invokeMethodAsync(methodName).catch(() => {
        });
    };

    document.addEventListener("keydown", handler);
}

export function Unwatch() {
    if (handler) document.removeEventListener("keydown", handler);
    handler = null;
}
