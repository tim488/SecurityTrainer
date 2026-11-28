// Endpoints in the mission text are buttons: a click loads the request into the request console.
window.trainerEndpoints = {
    // One listener per Markdown block, however often it re-renders.
    attach(root, component) {
        if (!root || root.dataset.endpoints) return;
        root.dataset.endpoints = "on";
        root.addEventListener("click", event => {
            const button = event.target.closest("button.endpoint");
            if (button && root.contains(button))
                component.invokeMethodAsync("LoadEndpoint", button.dataset.method, button.dataset.path);
        });
    },
};

window.trainerConsole = {
    // Brings the console into view and puts the cursor in the path. A placeholder such as
    // {id} or ... is selected, so typing replaces it.
    focusPath(input) {
        if (!input) return;
        input.scrollIntoView({ behavior: "smooth", block: "center" });
        input.focus({ preventScroll: true });
        const placeholder = /\{[^}]*\}|\.\.\./.exec(input.value);
        if (placeholder) input.setSelectionRange(placeholder.index, placeholder.index + placeholder[0].length);
        else input.setSelectionRange(input.value.length, input.value.length);
    },
};
