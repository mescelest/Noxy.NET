const unwatchMap = new WeakMap();

// A notch of a mouse wheel is about this many pixels; a trackpad sends many small amounts that add up to the same.
const NotchSize = 100;

// Calls the method for every notch the wheel turns over the element: with the number of notches, up is positive. The browser's own handling of the wheel (scrolling, zooming with the control key) is left alone while it is not ours, so the handler is not passive: a passive one cannot cancel the scroll.
export function Watch(element, dotNetReference, methodName) {
    Unwatch(element);

    let amount = 0;
    const onWheel = event => {
        if (event.ctrlKey) return;

        event.preventDefault();

        // A wheel that reports lines (some mice) and not pixels.
        amount += event.deltaMode === 1 ? event.deltaY * 33 : event.deltaY;
        const notches = Math.trunc(amount / NotchSize);
        if (notches === 0) return;

        amount -= notches * NotchSize;
        dotNetReference.invokeMethodAsync(methodName, -notches).catch(() => {
        });
    };

    element.addEventListener("wheel", onWheel, {passive: false});
    unwatchMap.set(element, () => element.removeEventListener("wheel", onWheel));
}

export function Unwatch(element) {
    unwatchMap.get(element)?.();
    unwatchMap.delete(element);
}
