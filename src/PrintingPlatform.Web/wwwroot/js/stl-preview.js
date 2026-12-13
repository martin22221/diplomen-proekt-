import { fetchStl } from "./stl-model.js";
import { colorTint as tint, createStlRenderer, initialView } from "./stl-renderer.js";
import "./stl-thumbnails.js";

const reducedMotion = matchMedia("(prefers-reduced-motion: reduce)");
const demoView = { yaw: 0.28, pitch: 1.0, distance: 2.45 };
const unavailable = "Интерактивният преглед изисква WebGL 2.";

function bindPreview(preview) {
    const canvas = preview.querySelector("canvas");
    const status = preview.querySelector("[data-stl-status]");
    const fallback = preview.querySelector("[data-stl-fallback], [data-stl-placeholder]");
    const controls = [...preview.querySelectorAll("[data-stl-controls]")];
    const isDemo = Boolean(preview.querySelector("[data-stl-fallback]"));
    const home = isDemo ? demoView : initialView;
    const view = { ...home };
    const modeButtons = [...preview.querySelectorAll("[data-stl-mode]")];
    const events = new AbortController();
    const options = { signal: events.signal };
    let renderer;
    let pointer;
    let frame = 0;
    let motion;
    let loaded = false;
    let wire = false;
    let color = tint(preview.dataset.stlColor);

    function render() {
        if (loaded && !frame) frame = requestAnimationFrame(draw);
    }

    function draw(now) {
        frame = 0;
        if (!loaded) return;
        if (motion) {
            const t = reducedMotion.matches ? 1 : Math.min(1, (now - motion.started) / 270);
            const share = 1 - (1 - t) ** 3;
            for (const key of ["yaw", "pitch", "distance"]) {
                view[key] = motion.from[key] + (motion.to[key] - motion.from[key]) * share;
            }
            if (t === 1) motion = undefined;
        }
        const pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
        const width = Math.max(1, Math.round(canvas.clientWidth * pixelRatio));
        const height = Math.max(1, Math.round(canvas.clientHeight * pixelRatio));
        if (canvas.width !== width) canvas.width = width;
        if (canvas.height !== height) canvas.height = height;
        renderer.draw(view, color, wire, isDemo);
        if (motion) render();
    }

    function moveTo(target) {
        if (reducedMotion.matches) {
            motion = undefined;
            Object.assign(view, target);
        } else {
            motion = { from: { ...view }, to: target, started: performance.now() };
        }
        render();
    }

    function rotate(dx, dy) {
        motion = undefined;
        view.yaw += dx;
        view.pitch = Math.max(-Math.PI / 2, Math.min(Math.PI / 2, view.pitch + dy));
        render();
    }

    function zoom(factor) {
        motion = undefined;
        view.distance = Math.max(1.35, Math.min(10, view.distance * factor));
        render();
    }

    function hide(message) {
        loaded = false;
        motion = undefined;
        cancelAnimationFrame(frame);
        frame = 0;
        canvas.hidden = true;
        fallback.hidden = false;
        controls.forEach(item => { item.hidden = true; });
        status.textContent = message;
        renderer?.clear();
    }

    function show(positions) {
        try {
            renderer ??= createStlRenderer(canvas);
            renderer.load(positions);
            loaded = true;
            fallback.hidden = true;
            canvas.hidden = false;
            controls.forEach(item => { item.hidden = false; });
            status.textContent = "";
            Object.assign(view, home, { distance: home.distance * 1.12 });
            moveTo(home);
        } catch {
            hide(unavailable);
        }
    }

    canvas.addEventListener("pointerdown", event => {
        if (event.button === 0 && !pointer) {
            canvas.setPointerCapture(event.pointerId);
            pointer = { id: event.pointerId, x: event.clientX, y: event.clientY };
        }
    }, options);
    canvas.addEventListener("pointermove", event => {
        if (pointer?.id !== event.pointerId) return;
        rotate((event.clientX - pointer.x) * .01, (event.clientY - pointer.y) * .01);
        pointer.x = event.clientX;
        pointer.y = event.clientY;
    }, options);
    canvas.addEventListener("lostpointercapture", () => { pointer = undefined; }, options);
    canvas.addEventListener("wheel", event => {
        if (!event.ctrlKey && event.deltaY && document.activeElement === canvas) {
            event.preventDefault();
            zoom(event.deltaY < 0 ? .9 : 1 / .9);
        }
    }, { ...options, passive: false });
    const arrowKeys = new Map([
        ["ArrowLeft", [-.12, 0]], ["ArrowRight", [.12, 0]],
        ["ArrowUp", [0, -.12]], ["ArrowDown", [0, .12]]
    ]);
    canvas.addEventListener("keydown", event => {
        const direction = arrowKeys.get(event.key);
        if (direction) {
            event.preventDefault();
            rotate(...direction);
        }
    }, options);

    modeButtons.forEach(button => button.addEventListener("click", () => {
        wire = button.dataset.stlMode === "wire";
        modeButtons.forEach(item => item.setAttribute("aria-pressed", String(item === button)));
        render();
    }, options));
    preview.querySelector('[data-stl-zoom="in"]').addEventListener("click", () => zoom(.83), options);
    preview.querySelector('[data-stl-zoom="out"]').addEventListener("click", () => zoom(1.2), options);
    preview.querySelector("[data-stl-reset]").addEventListener("click", () => {
        view.yaw = home.yaw + Math.atan2(Math.sin(view.yaw - home.yaw), Math.cos(view.yaw - home.yaw));
        moveTo(home);
    }, options);

    const observer = new ResizeObserver(render);
    observer.observe(canvas);
    canvas.addEventListener("webglcontextlost", () => {
        hide("3D прегледът е прекъснат. Презаредете страницата, за да опитате отново.");
    }, options);
    addEventListener("pagehide", event => {
        if (event.persisted) return;
        events.abort();
        observer.disconnect();
        cancelAnimationFrame(frame);
        renderer?.dispose();
    }, options);

    preview.addEventListener("studio:upload", event => {
        if (event.detail.positions) show(event.detail.positions);
        else hide(event.detail.message);
    }, options);
    preview.addEventListener("studio:color", event => {
        color = tint(event.detail);
        render();
    }, options);

    if (preview.hasAttribute("data-stl-upload")) preview.hidden = false;

    const source = preview.dataset.stlSource;
    if (source) {
        status.textContent = "Зареждане на STL модела…";
        fetchStl(source, options.signal).then(show).catch(() => {
            if (!options.signal.aborted) hide("STL моделът не може да се зареди или покаже.");
        });
    }
}

document.querySelectorAll("[data-stl-preview]").forEach(bindPreview);
