const watchMap = new WeakMap();

// Whether the text is cut: it is wider than the room it has. CSS cannot say it, so the component asks.
function Measure(state) {
    const isCut = state.text.scrollWidth > state.text.clientWidth;
    if (isCut === state.isCut) return;

    state.isCut = isCut;
    // The component can be gone while the call is on its way: then there is nobody to tell.
    state.reference.invokeMethodAsync(state.method, isCut).catch(() => {
    });
}

// Tells .NET when the text starts or stops being cut, as the column is dragged or the window changes.
export function Watch(text, reference, method) {
    Unwatch(text);

    const state = {text, reference, method, isCut: false, observer: null};
    state.observer = new ResizeObserver(() => Measure(state));
    state.observer.observe(text);
    watchMap.set(text, state);
    Measure(state);
}

// For a text that changed without the box changing size.
export function Check(text) {
    const state = watchMap.get(text);
    if (state) Measure(state);
}

export function Unwatch(text) {
    const state = watchMap.get(text);
    if (!state) return;

    state.observer.disconnect();
    watchMap.delete(text);
}
