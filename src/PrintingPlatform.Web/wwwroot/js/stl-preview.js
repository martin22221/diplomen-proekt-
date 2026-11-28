import { parseStl } from "./stl-model.js";

const vertexSource = `#version 300 es
layout(location = 0) in vec3 position;
uniform vec4 rotation;
uniform vec2 projection;
uniform float distanceToModel;
out vec3 viewPosition;

void main() {
    // STL models use Z for height. The view uses Y for height.
    vec3 point = vec3(position.x, position.z, -position.y);
    vec3 yawed = vec3(rotation.x * point.x + rotation.y * point.z,
                      point.y,
                      rotation.x * point.z - rotation.y * point.x);
    viewPosition = vec3(yawed.x,
                        rotation.z * yawed.y - rotation.w * yawed.z,
                        rotation.w * yawed.y + rotation.z * yawed.z);

    // Perspective with a near plane at 0.1 and an infinite far plane.
    float depth = distanceToModel - viewPosition.z;
    gl_Position = vec4(viewPosition.xy * projection, depth - 0.2, depth);
}`;

const fragmentSource = `#version 300 es
precision highp float;
in vec3 viewPosition;
out vec4 color;

void main() {
    // Derive a flat normal from the triangle even if the file supplies a zero normal.
    vec3 normal = normalize(cross(dFdx(viewPosition), dFdy(viewPosition)));
    vec3 light = normalize(vec3(-0.45, 0.65, 1.0));
    float shade = 0.48 + 0.52 * abs(dot(normal, light));
    color = vec4(vec3(0.43, 0.78, 0.97) * shade, 1.0);
}`;

const initialView = { yaw: -0.45, pitch: -0.55, distance: 3.4 };

function createProgram(gl) {
    const program = gl.createProgram();
    for (const [type, source] of [[gl.VERTEX_SHADER, vertexSource], [gl.FRAGMENT_SHADER, fragmentSource]]) {
        const shader = gl.createShader(type);
        gl.shaderSource(shader, source);
        gl.compileShader(shader);
        gl.attachShader(program, shader);
        gl.deleteShader(shader);
    }
    gl.linkProgram(program);
    if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
        gl.deleteProgram(program);
        throw new Error("Could not initialize STL shaders");
    }
    return program;
}

function createRenderer(canvas, positions) {
    const gl = canvas.getContext("webgl2", { alpha: false, antialias: true });
    if (!gl) {
        throw new Error("WebGL 2 is unavailable");
    }

    const program = createProgram(gl);
    const buffer = gl.createBuffer();
    const vertexCount = positions.length / 3;
    gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
    gl.bufferData(gl.ARRAY_BUFFER, positions, gl.STATIC_DRAW);
    if (gl.getError() !== gl.NO_ERROR) {
        gl.deleteBuffer(buffer);
        gl.deleteProgram(program);
        throw new Error("Could not upload STL geometry");
    }

    gl.useProgram(program);
    gl.enableVertexAttribArray(0);
    gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 0, 0);
    gl.enable(gl.DEPTH_TEST);
    gl.clearColor(0.078, 0.137, 0.2, 1);

    const rotation = gl.getUniformLocation(program, "rotation");
    const projection = gl.getUniformLocation(program, "projection");
    const distance = gl.getUniformLocation(program, "distanceToModel");

    return view => {
        const pixelRatio = Math.min(window.devicePixelRatio || 1, 2);
        const width = Math.max(1, Math.round(canvas.clientWidth * pixelRatio));
        const height = Math.max(1, Math.round(canvas.clientHeight * pixelRatio));
        if (canvas.width !== width || canvas.height !== height) {
            canvas.width = width;
            canvas.height = height;
        }

        const scale = 2.0 * Math.min(gl.drawingBufferWidth, gl.drawingBufferHeight);
        gl.viewport(0, 0, gl.drawingBufferWidth, gl.drawingBufferHeight);
        gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        gl.uniform2f(projection, scale / gl.drawingBufferWidth, scale / gl.drawingBufferHeight);
        gl.uniform4f(rotation, Math.cos(view.yaw), Math.sin(view.yaw), Math.cos(view.pitch), Math.sin(view.pitch));
        gl.uniform1f(distance, view.distance);
        gl.drawArrays(gl.TRIANGLES, 0, vertexCount);
    };
}

function bindControls(preview, canvas, draw, onContextLoss) {
    const view = { ...initialView };
    let pointer;
    let frame = 0;

    function render() {
        if (!frame) {
            frame = requestAnimationFrame(() => {
                frame = 0;
                draw(view);
            });
        }
    }

    function rotate(dx, dy) {
        view.yaw += dx;
        view.pitch = Math.max(-Math.PI / 2, Math.min(Math.PI / 2, view.pitch + dy));
        render();
    }

    function zoom(factor) {
        view.distance = Math.max(1.25, Math.min(12, view.distance * factor));
        render();
    }

    canvas.addEventListener("pointerdown", event => {
        if (event.button === 0 && !pointer) {
            canvas.setPointerCapture(event.pointerId);
            pointer = { id: event.pointerId, x: event.clientX, y: event.clientY };
        }
    });
    canvas.addEventListener("pointermove", event => {
        if (pointer?.id === event.pointerId) {
            rotate((event.clientX - pointer.x) * 0.01, (event.clientY - pointer.y) * 0.01);
            pointer.x = event.clientX;
            pointer.y = event.clientY;
        }
    });
    canvas.addEventListener("lostpointercapture", event => {
        if (pointer?.id === event.pointerId) {
            pointer = undefined;
        }
    });
    canvas.addEventListener("wheel", event => {
        if (!event.ctrlKey && event.deltaY !== 0) {
            event.preventDefault();
            zoom(event.deltaY < 0 ? 0.9 : 1 / 0.9);
        }
    }, { passive: false });

    const arrowKeys = new Map([
        ["ArrowLeft", [-0.12, 0]], ["ArrowRight", [0.12, 0]],
        ["ArrowUp", [0, -0.12]], ["ArrowDown", [0, 0.12]]
    ]);
    canvas.addEventListener("keydown", event => {
        const direction = arrowKeys.get(event.key);
        if (direction) {
            event.preventDefault();
            rotate(...direction);
        }
    });

    preview.querySelector('[data-stl-zoom="in"]').addEventListener("click", () => zoom(0.8));
    preview.querySelector('[data-stl-zoom="out"]').addEventListener("click", () => zoom(1.25));
    preview.querySelector("[data-stl-reset]").addEventListener("click", () => {
        Object.assign(view, initialView);
        render();
    });

    const resizeObserver = new ResizeObserver(render);
    resizeObserver.observe(canvas);
    canvas.addEventListener("webglcontextlost", () => {
        resizeObserver.disconnect();
        cancelAnimationFrame(frame);
        onContextLoss();
    });
    render();
}

async function loadPreview(preview) {
    const status = preview.querySelector("[data-stl-status]");
    const viewer = preview.querySelector("[data-stl-viewer]");
    const link = preview.querySelector("[data-stl-download]");
    const canvas = viewer.querySelector("canvas");
    status.textContent = "Зареждане на 3D модела…";

    let contents;
    try {
        const response = await fetch(link.href, { cache: "no-store", redirect: "error" });
        if (!response.ok || response.headers.get("Content-Type") !== "application/octet-stream") {
            throw new Error("Could not download STL");
        }
        contents = await response.arrayBuffer();
    } catch {
        status.textContent = "STL файлът не може да се зареди. Проверете дали още имате достъп до заявката.";
        return;
    }

    let positions;
    try {
        positions = parseStl(contents);
    } catch {
        status.textContent = "STL моделът е невалиден или не съдържа повърхност за показване.";
        return;
    }

    try {
        const draw = createRenderer(canvas, positions);
        bindControls(preview, canvas, draw, () => {
            viewer.hidden = true;
            status.textContent = "3D прегледът е прекъснат. Презаредете страницата, за да опитате отново.";
        });
        viewer.hidden = false;
        status.textContent = "";
    } catch {
        status.textContent = "Браузърът не можа да покаже 3D модела. За преглед е необходим WebGL 2.";
    }
}

document.querySelectorAll("[data-stl-preview]").forEach(loadPreview);
