import { fetchStl } from "./stl-model.js";
import { colorTint, createStlRenderer, initialView } from "./stl-renderer.js";

const cards = [...document.querySelectorAll("[data-stl-thumbnail]")].filter(card => card.dataset.stlThumbnail);
if (cards.length) {
    const queue = new Set();
    const cache = new Map();
    const maxSnapshots = 24;
    let running = false;
    let stopped = false;
    let noGraphics = false;
    let idle;
    let renderer;
    let canvas;
    const abort = new AbortController();

    function release() {
        clearTimeout(idle);
        renderer?.dispose();
        renderer = undefined;
        canvas = undefined;
    }

    async function snapshot(source, color) {
        // Един и същ файл с различен цвят дава различна миниатюра, затова цветът е част от ключа.
        const key = `${source}|${color ?? ""}`;
        if (cache.has(key)) {
            const image = cache.get(key);
            cache.delete(key);
            cache.set(key, image);
            return image;
        }
        if (noGraphics) throw new Error("WebGL unavailable");
        if (!renderer) {
            canvas = document.createElement("canvas");
            canvas.width = 352;
            canvas.height = 192;
            try {
                renderer = createStlRenderer(canvas, true);
            } catch (error) {
                noGraphics = true;
                release();
                throw error;
            }
        }

        const positions = await fetchStl(source, abort.signal);
        if (stopped) return;
        try {
            renderer.load(positions);
            renderer.draw(initialView, colorTint(color));
            const image = canvas.toDataURL("image/png");
            cache.set(key, image);
            if (cache.size > maxSnapshots) cache.delete(cache.keys().next().value);
            return image;
        } finally {
            renderer?.clear();
        }
    }

    async function renderQueue() {
        if (running || stopped) return;
        clearTimeout(idle);
        running = true;
        for (const card of queue) {
            queue.delete(card);
            if (stopped) break;
            const status = card.querySelector("[data-thumb-status]");
            status.textContent = "Зареждане…";
            try {
                const picture = await snapshot(card.dataset.stlThumbnail, card.dataset.stlColor);
                if (stopped) break;
                const image = card.querySelector("img");
                image.src = picture;
                image.hidden = false;
                card.querySelector("[data-thumb-placeholder]").hidden = true;
            } catch {
                if (!stopped) status.textContent = "Няма 3D преглед";
            }
        }
        running = false;
        if (!stopped) idle = setTimeout(release, 1500);
    }

    const observer = new IntersectionObserver(entries => {
        for (const entry of entries) {
            if (entry.isIntersecting) {
                queue.add(entry.target);
                observer.unobserve(entry.target);
            }
        }
        renderQueue();
    }, { rootMargin: "140px" });
    cards.forEach(card => observer.observe(card));

    addEventListener("pagehide", event => {
        if (event.persisted) return;
        stopped = true;
        abort.abort();
        observer.disconnect();
        queue.clear();
        cache.clear();
        release();
    });
}
