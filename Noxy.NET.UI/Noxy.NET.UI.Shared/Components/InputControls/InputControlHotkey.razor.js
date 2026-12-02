const keyEscape = "Escape";
const modifierPrefixList = ["Control", "Alt", "Shift", "Meta", "OS"];
const functionRecorded = "Recorded";
const functionCancelled = "Cancelled";

const stateMap = new WeakMap();

// A key that is only a modifier does not end the recording: the user is still building the combination.
function isModifierKey(code) {
    return modifierPrefixList.some(prefix => code.startsWith(prefix));
}

// The combination in the one shape the app stores: the modifiers that are held, in this order, then the code.
function toText(event) {
    const partList = [];
    if (event.ctrlKey) partList.push("Ctrl");
    if (event.altKey) partList.push("Alt");
    if (event.shiftKey) partList.push("Shift");
    if (event.metaKey) partList.push("Meta");
    partList.push(event.code);

    return partList.join("+");
}

export function Start(button, reference) {
    Stop(button);

    const finish = (functionName, ...argumentList) => {
        Stop(button);
        reference.invokeMethodAsync(functionName, ...argumentList).catch(() => {
        });
    };

    const keydown = event => {
        if (isModifierKey(event.code)) return;

        // A key held down repeats; the first press is the answer.
        if (event.repeat) {
            event.preventDefault();
            return;
        }

        // The key is the user's answer: nothing else on the page, and not the browser, gets it.
        event.preventDefault();
        event.stopPropagation();

        const hasModifier = event.ctrlKey || event.altKey || event.shiftKey || event.metaKey;
        if (event.code === keyEscape && !hasModifier) finish(functionCancelled);
        else finish(functionRecorded, toText(event));
    };
    const blur = () => finish(functionCancelled);

    button.addEventListener("keydown", keydown);
    button.addEventListener("blur", blur);
    stateMap.set(button, {keydown, blur});
    button.focus();
}

export function Stop(button) {
    const state = stateMap.get(button);
    if (!state) return;

    button.removeEventListener("keydown", state.keydown);
    button.removeEventListener("blur", state.blur);
    stateMap.delete(button);
}
