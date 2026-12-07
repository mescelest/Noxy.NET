const watchMap = new WeakMap();

// How far the finger has to travel for a release to refresh, and how much of that travel the indicator follows.
const triggerPixels = 440;
const followRatio = 0.15;

// Nothing around the element is scrolled down. Which of them does the scrolling is the page's business, so all are asked.
const isAtTop = (element) => {
    for (let current = element; current; current = current.parentElement) {
        if (current.scrollTop > 0) return false;
    }

    return true;
};

// Pulling down while the page is scrolled to its top shows the indicator; letting go far enough calls the method.
export function Watch(root, dotNetReference, methodName) {
    let startY = null;
    let travel = 0;

    const reset = () => {
        startY = null;
        travel = 0;
        root.style.removeProperty("--pull-distance");
    };

    const handlerMap = {
        touchstart: (event) => {
            // A menu is inside the list in the markup but over the page on screen: a drag in it is the menu's own.
            const isPull = !event.target.closest(".BottomSheet") && isAtTop(root) && event.touches.length === 1;
            startY = isPull ? event.touches[0].clientY : null;
            travel = 0;
        },
        touchmove: (event) => {
            if (startY === null) return;

            travel = event.touches[0].clientY - startY;
            if (travel <= 0 || !isAtTop(root)) {
                reset();
                return;
            }

            if (event.cancelable) event.preventDefault();
            root.style.setProperty("--pull-distance", `${Math.min(travel, triggerPixels) * followRatio}px`);
        },
        touchend: () => {
            const isPulled = travel >= triggerPixels;
            reset();
            if (isPulled) dotNetReference.invokeMethodAsync(methodName).catch(() => {
            });
        },
        touchcancel: reset
    };

    for (const [name, handler] of Object.entries(handlerMap)) root.addEventListener(name, handler, {passive: name !== "touchmove"});
    watchMap.set(root, handlerMap);
}

export function Unwatch(root) {
    const handlerMap = watchMap.get(root);
    if (!handlerMap) return;

    for (const [name, handler] of Object.entries(handlerMap)) root.removeEventListener(name, handler);
    watchMap.delete(root);
}
