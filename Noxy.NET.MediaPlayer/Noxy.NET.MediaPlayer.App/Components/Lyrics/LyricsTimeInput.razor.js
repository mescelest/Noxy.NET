const unwatchMap = new WeakMap();

// A notch of a mouse wheel is about this many pixels; a trackpad sends many small amounts that add up to the same.
const NotchSize = 100;

// Calls the method for every notch the wheel turns over the input inside the element, with the number of notches (up is positive) and whether Shift is held. The page does not scroll while the pointer is over the element, so the handler is not passive. With Shift the browser turns a vertical wheel into a horizontal one, so the amount is taken from whichever of the two moved.
export function Watch(element, dotNetReference, methodName) {
    Unwatch(element);

    let amount = 0;
    const onWheel = event => {
        // Only over the digits: over the buttons the wheel scrolls the page as it does anywhere else.
        if (event.ctrlKey || !(event.target instanceof HTMLInputElement)) return;

        event.preventDefault();

        const delta = event.deltaY !== 0 ? event.deltaY : event.deltaX;
        amount += event.deltaMode === 1 ? delta * 33 : delta;
        const notches = Math.trunc(amount / NotchSize);
        if (notches === 0) return;

        amount -= notches * NotchSize;
        dotNetReference.invokeMethodAsync(methodName, -notches, event.shiftKey).catch(() => {
        });
    };

    element.addEventListener("wheel", onWheel, {passive: false});
    unwatchMap.set(element, () => element.removeEventListener("wheel", onWheel));
}

export function Unwatch(element) {
    unwatchMap.get(element)?.();
    unwatchMap.delete(element);
}
