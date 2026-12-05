let stop = null;

// Keeps a custom property of the root element at the height from the top of the element to the bottom of the window, so whatever must sit above the footer (the toasts) follows its real size, in a narrow window too.
export function Watch(element, property) {
    Unwatch();

    const root = document.documentElement;
    const update = () => root.style.setProperty(property, `${Math.max(0, window.innerHeight - element.getBoundingClientRect().top)}px`);
    const observer = new ResizeObserver(update);
    observer.observe(element);
    window.addEventListener("resize", update);
    update();

    stop = () => {
        observer.disconnect();
        window.removeEventListener("resize", update);
        root.style.removeProperty(property);
    };
}

export function Unwatch() {
    stop?.();
    stop = null;
}
