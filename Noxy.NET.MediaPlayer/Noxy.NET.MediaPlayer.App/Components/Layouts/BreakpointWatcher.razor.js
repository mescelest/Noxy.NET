const listenerMap = new Map();

// A window is in a breakpoint when breakpoints.css says so: the condition is written there only, this reads the flag it sets (a custom property that is 1 while the breakpoint holds).
export function IsFlagSet(flag) {
    return getComputedStyle(document.documentElement).getPropertyValue(flag).trim() === "1";
}

export function Watch(key, dotNetReference, methodName, flag) {
    let isSet = IsFlagSet(flag);
    const onResize = () => {
        const now = IsFlagSet(flag);
        if (now === isSet) return;

        isSet = now;
        dotNetReference.invokeMethodAsync(methodName, now).catch(() => {
        });
    };

    window.addEventListener("resize", onResize);
    listenerMap.set(key, onResize);
}

export function Unwatch(key) {
    const onResize = listenerMap.get(key);
    if (!onResize) return;

    window.removeEventListener("resize", onResize);
    listenerMap.delete(key);
}
