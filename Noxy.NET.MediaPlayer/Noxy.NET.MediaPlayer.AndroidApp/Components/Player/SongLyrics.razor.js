const watchMap = new WeakMap();

// The keys that scroll a list by themselves.
const scrollKeySet = new Set(["ArrowUp", "ArrowDown", "PageUp", "PageDown", "Home", "End", " "]);

// How far from the middle of the view, as a part of its height, the current line has to be for the view to count as back with the song.
const backZone = 0.1;

// How long the view has to be still, with no finger on it, before it can count as back.
const settleMilliseconds = 200;

// Brings the line at the index to the middle of the view. Only the view itself scrolls (not the page around it), and smoothly, so following the song does not jump. Nothing here counts as the user's scrolling: only the user's own wheel, touch, keys and scroll bar do (see Watch). Following the song again is what this is for, so the user no longer counts as away.
export function ScrollToLine(container, index) {
    const state = watchMap.get(container);
    if (state) state.away = false;

    const line = container.querySelector(`[data-line="${index}"]`);
    if (!line) return;

    const box = container.getBoundingClientRect();
    const lineBox = line.getBoundingClientRect();
    const top = container.scrollTop + (lineBox.top - box.top) - (container.clientHeight - lineBox.height) / 2;
    container.scrollTo({top: Math.max(0, top), behavior: "smooth"});
}

// Tells the component the first time the user scrolls the view by hand, and again when the user has scrolled back so that the current line is in view. The events are the user's own, so the view's smooth scroll to the current line can never be taken for it. Nothing is reported while all the lines fit and there is nothing to scroll.
export function Watch(container, dotNetReference, awayMethodName, backMethodName) {
    const state = {away: false, touching: false, timer: 0};

    const report = () => {
        if (container.scrollHeight <= container.clientHeight) return;

        state.away = true;
        dotNetReference.invokeMethodAsync(awayMethodName).catch(() => {
        });
    };

    // Once the current line is back near the middle of the view the view is back with the song: the button goes. A line that is merely in view does not count, or reading a few lines ahead would be undone at once.
    const check = () => {
        if (!state.away) return;

        const line = container.querySelector("[data-current]");
        if (!line) return;

        const box = container.getBoundingClientRect();
        const lineBox = line.getBoundingClientRect();
        const offset = Math.abs((lineBox.top + lineBox.bottom) / 2 - (box.top + box.bottom) / 2);
        if (offset > container.clientHeight * backZone) return;

        state.away = false;
        dotNetReference.invokeMethodAsync(backMethodName).catch(() => {
        });
    };

    // Judged once the view has come to rest. While it moves, the line passing the middle would hide and show the button over and over.
    const settle = () => {
        clearTimeout(state.timer);
        state.timer = setTimeout(() => {
            if (!state.touching) check();
        }, settleMilliseconds);
    };

    const lift = () => {
        state.touching = false;
        settle();
    };

    const handlerMap = {
        wheel: report,
        touchstart: () => {
            state.touching = true;
        },
        touchmove: report,
        touchend: lift,
        touchcancel: lift,
        keydown: (event) => {
            if (scrollKeySet.has(event.key) && event.target.tagName !== "INPUT" && event.target.tagName !== "TEXTAREA") report();
        },
        // A press on the scroll bar is a press on the container itself, not on one of its lines.
        pointerdown: (event) => {
            if (event.target === container) report();
        },
        scroll: settle
    };

    for (const [name, handler] of Object.entries(handlerMap)) container.addEventListener(name, handler, {passive: true});
    watchMap.set(container, Object.assign(state, {handlerMap}));
}

export function Unwatch(container) {
    const state = watchMap.get(container);
    if (!state) return;

    clearTimeout(state.timer);
    for (const [name, handler] of Object.entries(state.handlerMap)) container.removeEventListener(name, handler);
    watchMap.delete(container);
}
