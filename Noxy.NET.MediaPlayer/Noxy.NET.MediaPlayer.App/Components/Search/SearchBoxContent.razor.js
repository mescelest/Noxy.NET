const selectorSelected = "[aria-selected='true']";
const keyMenu = "ContextMenu";
const keyF10 = "F10";
const keyUp = "ArrowUp";
const keyDown = "ArrowDown";

// The selected row is moved with the arrow keys, which do not scroll the list: this keeps it in sight.
export function ScrollSelectedIntoView(container) {
    container?.querySelector(selectorSelected)?.scrollIntoView({block: "nearest"});
}

// Where a menu opens for the selected row: the middle of it, just under it. Null when no row is selected.
export function GetSelectedRowPoint(container) {
    const row = container?.querySelector(selectorSelected);
    if (!row) return null;

    const box = row.getBoundingClientRect();

    return [box.left + box.width / 2, box.bottom];
}

// The page handles these keys, so the browser's own action is stopped: the Menu key and Shift+F10 raise its menu, and the up and down arrows move the cursor in the field, which they only do here to move through the results.
export function WatchKeys(root) {
    root.addEventListener("keydown", event => {
        if (event.key === keyMenu || (event.shiftKey && event.key === keyF10) || event.key === keyUp || event.key === keyDown) event.preventDefault();
    });
}
