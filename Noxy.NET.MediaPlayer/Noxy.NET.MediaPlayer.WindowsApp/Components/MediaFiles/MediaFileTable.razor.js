const watchMap = new WeakMap();

const attributeResize = "data-resize";
const attributeResizing = "data-resizing";
const attributeActive = "data-active";
const propertyPrefix = "--column-width-";

function Clamp(value, min, max) {
    return Math.min(Math.max(value, min), max);
}

// The handle is an element of its own on the line between a column and the one before it (data-resize has the column, data-width its width now, data-min and data-max the limits). It is on the left of its column because the columns sit to the right of the title, which takes what is left: the line that moves when a column changes its width is its left one, and dragging it left makes the column wider.
// A press on it starts a drag; the pointer is captured, so the drag goes on outside the window and what follows is not a click on anything below.
function Start(state, event) {
    if (event.button !== 0 || state.drag) return;

    const handle = event.target instanceof Element ? event.target.closest(`[${attributeResize}]`) : null;
    if (!handle || !state.root.contains(handle)) return;

    const startWidth = Number(handle.dataset.width);
    state.drag = {
        column: handle.getAttribute(attributeResize),
        handle,
        startX: event.clientX,
        startWidth,
        min: Number(handle.dataset.min),
        max: Number(handle.dataset.max),
        width: startWidth,
        pointerId: event.pointerId
    };

    handle.setAttribute(attributeActive, "");
    state.root.setPointerCapture(event.pointerId);
    state.root.setAttribute(attributeResizing, "");
    event.preventDefault();
}

// The width follows the pointer without a call to .NET: the custom property is what the grid template of the column falls back from.
function Move(state, event) {
    const drag = state.drag;
    if (!drag || event.pointerId !== drag.pointerId) return;

    drag.width = Clamp(drag.startWidth - (event.clientX - drag.startX), drag.min, drag.max);
    state.root.style.setProperty(propertyPrefix + drag.column, `${drag.width}px`);
}

function Finish(state) {
    const drag = state.drag;
    state.drag = null;
    state.root.removeAttribute(attributeResizing);
    if (!drag) return null;

    drag.handle.removeAttribute(attributeActive);

    try {
        state.root.releasePointerCapture(drag.pointerId);
    } catch {
        // The capture is already gone, for example after the pointer was cancelled.
    }

    return drag;
}

// The custom property stays for two frames after the width is stored, so the column does not jump back to its old width before the table is drawn again.
function Release(state, column) {
    requestAnimationFrame(() => requestAnimationFrame(() => state.root.style.removeProperty(propertyPrefix + column)));
}

async function End(state, event) {
    if (!state.drag || event.pointerId !== state.drag.pointerId) return;

    const drag = Finish(state);
    try {
        await state.reference.invokeMethodAsync(state.method, drag.column, Math.round(drag.width));
    } catch {
        // The table can be gone while the call is on its way (the page was left during the drag): then there is nothing to store.
    } finally {
        Release(state, drag.column);
    }
}

function Cancel(state) {
    const drag = Finish(state);
    if (drag) state.root.style.removeProperty(propertyPrefix + drag.column);
}

export function Attach(root, reference, method) {
    Detach(root);

    const state = {root, reference, method, drag: null};
    state.down = event => Start(state, event);
    state.move = event => Move(state, event);
    state.up = event => End(state, event);
    state.cancel = () => Cancel(state);
    // The capture can end without a release reaching the page (the window lost focus during the drag): the drag then ends with the width it has, so it cannot stay stuck.
    state.lost = event => End(state, event);
    state.key = event => {
        if (event.key === "Escape") Cancel(state);
    };

    root.addEventListener("pointerdown", state.down);
    root.addEventListener("pointermove", state.move);
    root.addEventListener("pointerup", state.up);
    root.addEventListener("pointercancel", state.cancel);
    root.addEventListener("lostpointercapture", state.lost);
    document.addEventListener("keydown", state.key);
    watchMap.set(root, state);
}

export function Detach(root) {
    const state = watchMap.get(root);
    if (!state) return;

    Cancel(state);
    root.removeEventListener("pointerdown", state.down);
    root.removeEventListener("pointermove", state.move);
    root.removeEventListener("pointerup", state.up);
    root.removeEventListener("pointercancel", state.cancel);
    root.removeEventListener("lostpointercapture", state.lost);
    document.removeEventListener("keydown", state.key);
    watchMap.delete(root);
}

const rowSizeDefault = 48;

// The part of the page that scrolls the table: the nearest ancestor that has its own scrollbar.
function ScrollerOf(element) {
    for (let parent = element.parentElement; parent; parent = parent.parentElement) {
        const overflow = getComputedStyle(parent).overflowY;
        if ((overflow === "auto" || overflow === "scroll") && parent.scrollHeight > parent.clientHeight) return parent;
    }

    return document.scrollingElement;
}

// Puts the row near the top, with a few rows above it. The rows are one height, so the place of a row is its number times that height; the virtual list draws the rows that come into view.
export function ScrollToIndex(root, index, rowsAbove) {
    const body = root.querySelector(".body");
    if (!body) return;

    const scroller = ScrollerOf(body);
    const row = body.querySelector(".row");
    const height = row ? row.getBoundingClientRect().height : rowSizeDefault;
    const header = root.querySelector(".header-row");
    const headerHeight = header ? header.getBoundingClientRect().height : 0;

    const bodyTop = body.getBoundingClientRect().top - (scroller === document.scrollingElement ? 0 : scroller.getBoundingClientRect().top) + scroller.scrollTop;
    scroller.scrollTop = Math.max(0, bodyTop + (index - rowsAbove) * height - headerHeight);
}
