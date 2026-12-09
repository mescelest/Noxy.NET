const listenerMap = new Map();

// Ctrl+S and Ctrl+E, wherever the focus is. The page of a web view would otherwise answer Ctrl+S itself.
const actionByKey = {s: "save", e: "export"};

export function Watch(key, dotNetReference, methodName) {
    const onKeyDown = event => {
        if (!event.ctrlKey || event.altKey || event.shiftKey || event.metaKey) return;

        const action = actionByKey[event.key.toLowerCase()];
        if (!action) return;

        event.preventDefault();
        dotNetReference.invokeMethodAsync(methodName, action).catch(() => {
        });
    };

    window.addEventListener("keydown", onKeyDown);
    listenerMap.set(key, onKeyDown);
}

export function Unwatch(key) {
    const onKeyDown = listenerMap.get(key);
    if (!onKeyDown) return;

    window.removeEventListener("keydown", onKeyDown);
    listenerMap.delete(key);
}
