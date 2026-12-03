// Pages needs a static title for crawlers. Blazor appends a route-specific title;
// keep the first title in sync because browsers expose that one as document.title.
(() => {
    const staticTitle = document.head.querySelector("title");
    if (!staticTitle) return;

    const sync = () => {
        if (!staticTitle.isConnected) return;
        const titles = document.head.querySelectorAll("title");
        const routeTitle = titles[titles.length - 1];
        if (routeTitle && routeTitle !== staticTitle && staticTitle.textContent !== routeTitle.textContent) {
            staticTitle.textContent = routeTitle.textContent;
        }
    };

    new MutationObserver(sync).observe(document.head, { childList: true, subtree: true, characterData: true });
    sync();
})();
