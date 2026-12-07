(() => {
    const seen = new Set();
    const storagePrefix = "dotnet-code-maturity-catalog-";

    const scan = () => {
        document.querySelectorAll("[data-catalog-entrance]").forEach(catalog => {
            if (!catalog.querySelector(".catalog-entrance-cards")) return;
            const key = catalog.dataset.catalogEntrance;
            if (seen.has(catalog)) return;
            seen.add(catalog);
            try {
                if (sessionStorage.getItem(storagePrefix + key) === "true") return;
                sessionStorage.setItem(storagePrefix + key, "true");
            } catch { /* A disabled storage API should not block the catalog. */ }
            if (document.documentElement.classList.contains("intro-playing"))
                window.setTimeout(() => catalog.classList.add("catalog-entrance-play"), 2100);
            else catalog.classList.add("catalog-entrance-play");
        });
    };

    new MutationObserver(scan).observe(document.documentElement, { childList: true, subtree: true });
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", scan, { once: true });
    else scan();
})();
