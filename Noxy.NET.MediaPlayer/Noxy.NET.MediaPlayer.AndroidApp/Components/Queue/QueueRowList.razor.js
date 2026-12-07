const watchMap = new WeakMap();

// How close to an edge of the list the finger has to be for it to scroll, and how far it scrolls each frame.
const edgePixels = 60;
const scrollStep = 8;

// Blazor may not have drawn the whole height yet, so a few frames are given to reach the place.
export function ScrollTo(root, pixels) {
    let attempts = 0;
    const apply = () => {
        const list = root.querySelector("ul");
        if (!list) return;

        list.scrollTop = pixels;
        if (Math.abs(list.scrollTop - pixels) > 1 && ++attempts < 20) requestAnimationFrame(apply);
    };
    apply();
}

// Dragging a handle carries a copy of the row; letting go over another row calls the method. The listeners sit on the root, which stays while rows are drawn and removed under the finger.
export function Watch(root, dotNetReference, methodName) {
    let drag = null;

    const unmark = () => root.querySelectorAll("[data-drop]").forEach((row) => row.removeAttribute("data-drop"));

    const mark = () => {
        unmark();
        drag.target = null;
        const row = document.elementFromPoint(drag.x, drag.y)?.closest("li[data-movable], li[data-anchor]");
        if (!row || !root.contains(row) || row.dataset.item === drag.itemID) return;

        const box = row.getBoundingClientRect();
        const after = row.hasAttribute("data-anchor") || drag.y > box.top + box.height / 2;
        row.setAttribute("data-drop", after ? "after" : "before");
        drag.target = {itemID: row.dataset.item, after};
    };

    const tick = () => {
        if (!drag) return;

        const list = root.querySelector("ul");
        const box = list.getBoundingClientRect();
        const step = drag.y < box.top + edgePixels ? -scrollStep : drag.y > box.bottom - edgePixels ? scrollStep : 0;
        if (step !== 0) {
            list.scrollTop += step;
            mark();
        }
        drag.frame = requestAnimationFrame(tick);
    };

    const end = (isDropped) => {
        if (!drag) return;

        const {itemID, target, ghost, row, frame} = drag;
        drag = null;
        cancelAnimationFrame(frame);
        ghost.remove();
        row.removeAttribute("data-dragged");
        unmark();
        if (isDropped && target) dotNetReference.invokeMethodAsync(methodName, itemID, target.itemID, target.after).catch(() => {
        });
    };

    const handlerMap = {
        pointerdown: (event) => {
            const row = event.target.closest("[data-handle]")?.closest("li");
            if (!row || drag) return;

            event.preventDefault();
            root.setPointerCapture(event.pointerId);
            const box = row.getBoundingClientRect();
            const ghost = row.cloneNode(true);
            ghost.setAttribute("data-ghost", "");
            Object.assign(ghost.style, {left: `${box.left}px`, top: `${box.top}px`, width: `${box.width}px`});
            root.appendChild(ghost);
            row.setAttribute("data-dragged", "");
            drag = {itemID: row.dataset.item, row, ghost, offset: event.clientY - box.top, x: event.clientX, y: event.clientY, target: null};
            drag.frame = requestAnimationFrame(tick);
        },
        pointermove: (event) => {
            if (!drag) return;

            drag.x = event.clientX;
            drag.y = event.clientY;
            drag.ghost.style.top = `${event.clientY - drag.offset}px`;
            mark();
        },
        pointerup: () => end(true),
        pointercancel: () => end(false)
    };

    for (const [name, handler] of Object.entries(handlerMap)) root.addEventListener(name, handler);
    watchMap.set(root, {handlerMap, end});
}

export function Unwatch(root) {
    const watch = watchMap.get(root);
    if (!watch) return;

    watch.end(false);
    for (const [name, handler] of Object.entries(watch.handlerMap)) root.removeEventListener(name, handler);
    watchMap.delete(root);
}
