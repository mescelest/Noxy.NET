const watchMap = new WeakMap();

// The keys that scroll a list by themselves.
const scrollKeySet = new Set(["ArrowUp", "ArrowDown", "PageUp", "PageDown", "Home", "End", " "]);

// Brings the line at the index to the middle of the view. The scroll is smooth, so following the song does not jump. Nothing here counts as the user's scrolling: only the user's own wheel, touch, keys and scroll bar do (see Watch).
export function ScrollToLine(container, index) {
    const line = container.querySelector(`[data-line="${index}"]`);
    if (line) line.scrollIntoView({block: "center", behavior: "smooth"});
}

// Tells the component once, the first time the user scrolls the view by hand. The events are the user's own, so the view's smooth scroll to the current line can never be taken for it. Nothing is reported while all the lines fit and there is nothing to scroll.
export function Watch(container, dotNetReference, methodName) {
    const report = () => {
        if (container.scrollHeight <= container.clientHeight) return;

        dotNetReference.invokeMethodAsync(methodName).catch(() => {
        });
    };

    const handlerMap = {
        wheel: report,
        touchmove: report,
        keydown: (event) => {
            if (scrollKeySet.has(event.key) && event.target.tagName !== "INPUT" && event.target.tagName !== "TEXTAREA") report();
        },
        // A press on the scroll bar is a press on the container itself, not on one of its lines.
        pointerdown: (event) => {
            if (event.target === container) report();
        }
    };

    for (const [name, handler] of Object.entries(handlerMap)) container.addEventListener(name, handler, {passive: true});
    watchMap.set(container, handlerMap);
}

export function Unwatch(container) {
    const handlerMap = watchMap.get(container);
    if (!handlerMap) return;

    for (const [name, handler] of Object.entries(handlerMap)) container.removeEventListener(name, handler);
    watchMap.delete(container);
}
