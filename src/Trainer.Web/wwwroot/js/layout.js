// The page content scrolls inside the frame, not the window, so Blazor's own
// "scroll to top on navigation" does not reach it. MainLayout calls this instead.
// With a target id (from a #fragment) that is on the page, it scrolls there instead of to the top.
window.trainerLayout = {
    scrollTop(element, targetId) {
        const target = targetId && document.getElementById(targetId);
        if (target && element?.contains(target)) target.scrollIntoView({ block: "start", behavior: "instant" });
        else element?.scrollTo({ top: 0, left: 0, behavior: "instant" });
    },
};
