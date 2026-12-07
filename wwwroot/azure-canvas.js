window.azureCanvas = (() => {
    const state = new WeakMap();

    function apply(svg) {
        const current = state.get(svg);
        if (!current) return;
        current.layer.setAttribute("transform", `translate(${current.x} ${current.y}) scale(${current.scale})`);
    }

    function zoom(svg, factor) {
        const current = state.get(svg);
        if (!current) return;
        const next = Math.max(.55, Math.min(2.8, current.scale * factor));
        const centerX = 500;
        const centerY = 230;
        current.x += centerX * (current.scale - next);
        current.y += centerY * (current.scale - next);
        current.scale = next;
        apply(svg);
    }

    return {
        attach(svg) {
            if (!svg || state.has(svg)) return;
            const layer = svg.querySelector(".cloud-pan-layer");
            if (!layer) return;
            const current = { layer, x: 0, y: 0, scale: 1, dragging: false, lastX: 0, lastY: 0 };
            state.set(svg, current);
            svg.addEventListener("pointerdown", event => {
                if (event.target.closest(".cloud-resource")) return;
                current.dragging = true;
                current.lastX = event.clientX;
                current.lastY = event.clientY;
                svg.setPointerCapture(event.pointerId);
            });
            svg.addEventListener("pointermove", event => {
                if (!current.dragging) return;
                const box = svg.getBoundingClientRect();
                current.x += (event.clientX - current.lastX) * 1000 / box.width;
                current.y += (event.clientY - current.lastY) * 460 / box.height;
                current.lastX = event.clientX;
                current.lastY = event.clientY;
                apply(svg);
            });
            const release = () => { current.dragging = false; };
            svg.addEventListener("pointerup", release);
            svg.addEventListener("pointercancel", release);
            svg.addEventListener("wheel", event => {
                event.preventDefault();
                zoom(svg, event.deltaY < 0 ? 1.12 : 1 / 1.12);
            }, { passive: false });
            svg.addEventListener("keydown", event => {
                const delta = 35;
                if (event.key === "ArrowLeft") current.x += delta;
                else if (event.key === "ArrowRight") current.x -= delta;
                else if (event.key === "ArrowUp") current.y += delta;
                else if (event.key === "ArrowDown") current.y -= delta;
                else if (event.key === "+" || event.key === "=") zoom(svg, 1.2);
                else if (event.key === "-") zoom(svg, 1 / 1.2);
                else if (event.key === "0") { current.x = current.y = 0; current.scale = 1; }
                else return;
                event.preventDefault();
                apply(svg);
            });
            apply(svg);
        },
        command(svg, command) {
            const current = state.get(svg);
            if (!current) return;
            if (command === "zoomIn") zoom(svg, 1.2);
            if (command === "zoomOut") zoom(svg, 1 / 1.2);
            if (command === "fit") { current.x = current.y = 0; current.scale = 1; apply(svg); }
            if (command === "fullscreen") svg.closest(".cloud-canvas-panel")?.requestFullscreen?.();
        }
    };
})();
