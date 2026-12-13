const vertexSource = `#version 300 es
layout(location = 0) in vec3 position;
uniform vec4 rotation;
uniform vec2 projection;
uniform float distanceToModel;
out vec3 viewPosition;
out vec3 barycentric;
out float layerHeight;

void main() {
    vec3 point = vec3(position.x, position.z, -position.y);
    vec3 yawed = vec3(rotation.x * point.x + rotation.y * point.z,
                      point.y,
                      rotation.x * point.z - rotation.y * point.x);
    viewPosition = vec3(yawed.x,
                        rotation.z * yawed.y - rotation.w * yawed.z,
                        rotation.w * yawed.y + rotation.z * yawed.z);
    float depth = distanceToModel - viewPosition.z;
    gl_Position = vec4(viewPosition.xy * projection, depth - 0.2, depth);
    int corner = gl_VertexID % 3;
    barycentric = vec3(corner == 0 ? 1.0 : 0.0, corner == 1 ? 1.0 : 0.0, corner == 2 ? 1.0 : 0.0);
    layerHeight = position.z;
}`;

const fragmentSource = `#version 300 es
precision highp float;
in vec3 viewPosition;
in vec3 barycentric;
in float layerHeight;
uniform vec3 tint;
uniform bool wire;
uniform bool specimen;
out vec4 color;

void main() {
    vec3 normal = normalize(cross(dFdx(viewPosition), dFdy(viewPosition)));
    vec3 key = normalize(vec3(-0.45, 0.85, 0.78));
    float shade = 0.43 + 0.63 * max(0.0, dot(normal, key));
    shade += 0.12 * pow(1.0 - abs(normal.z), 2.0);
    float layers = 1.0;
    if (specimen) {
        float frequency = 185.0;
        float visibility = 1.0 - smoothstep(0.5, 2.4, fwidth(layerHeight * frequency));
        layers -= 0.13 * visibility * (0.5 + 0.5 * cos(layerHeight * frequency * 6.28318));
    }
    vec3 surface = tint * shade * layers + vec3(0.045, 0.038, 0.033);
    if (wire) {
        vec3 edges = smoothstep(vec3(0.0), max(fwidth(barycentric) * 1.3, vec3(0.00001)), barycentric);
        surface = mix(mix(tint, vec3(1.0), 0.55), surface * 0.32, min(min(edges.x, edges.y), edges.z));
    }
    color = vec4(surface, 1.0);
}`;

export const initialView = { yaw: -0.46, pitch: 0.53, distance: 3.35 };
export const defaultTint = [1, 0.46, 0.16];

// Обща за 3D прегледа и миниатюрите: превръща въведения цвят (име на български или #rrggbb) в RGB.
const colorNames = new Map(Object.entries({
    "черен": "#393638", "черно": "#393638", "бял": "#f1e9d8", "бяло": "#f1e9d8",
    "сив": "#a59e94", "сиво": "#a59e94", "син": "#4c8ee8", "синьо": "#4c8ee8",
    "червен": "#e54436", "червено": "#e54436", "зелен": "#43b978", "зелено": "#43b978",
    "жълт": "#edc343", "жълто": "#edc343", "оранжев": "#ff792b", "оранжево": "#ff792b"
}));

export function colorTint(value) {
    const normalized = value?.trim().toLowerCase();
    const hex = colorNames.get(normalized) ?? normalized;
    return /^#[0-9a-f]{6}$/.test(hex ?? "")
        ? [1, 3, 5].map(index => parseInt(hex.slice(index, index + 2), 16) / 255)
        : defaultTint;
}

function createProgram(gl) {
    const program = gl.createProgram();
    try {
        for (const [type, source] of [[gl.VERTEX_SHADER, vertexSource], [gl.FRAGMENT_SHADER, fragmentSource]]) {
            const shader = gl.createShader(type);
            gl.shaderSource(shader, source);
            gl.compileShader(shader);
            gl.attachShader(program, shader);
            gl.deleteShader(shader);
        }
        gl.linkProgram(program);
        if (!gl.getProgramParameter(program, gl.LINK_STATUS)) {
            throw new Error("Could not initialize STL shaders");
        }
        return program;
    } catch (error) {
        gl.deleteProgram(program);
        throw error;
    }
}

export function createStlRenderer(canvas, snapshot = false) {
    const gl = canvas.getContext("webgl2", { alpha: true, antialias: true, preserveDrawingBuffer: snapshot });
    if (!gl) {
        throw new Error("WebGL 2 is unavailable");
    }

    let program;
    let buffer;
    let vertexCount = 0;
    function dispose() {
        gl.deleteBuffer(buffer ?? null);
        gl.deleteProgram(program ?? null);
        gl.getExtension("WEBGL_lose_context")?.loseContext();
    }

    try {
        program = createProgram(gl);
        buffer = gl.createBuffer();
        gl.useProgram(program);
        gl.bindBuffer(gl.ARRAY_BUFFER, buffer);
        gl.enableVertexAttribArray(0);
        gl.vertexAttribPointer(0, 3, gl.FLOAT, false, 0, 0);
        gl.enable(gl.DEPTH_TEST);
        gl.clearColor(0, 0, 0, 0);
    } catch (error) {
        dispose();
        throw error;
    }

    const rotation = gl.getUniformLocation(program, "rotation");
    const projection = gl.getUniformLocation(program, "projection");
    const distance = gl.getUniformLocation(program, "distanceToModel");
    const tint = gl.getUniformLocation(program, "tint");
    const wire = gl.getUniformLocation(program, "wire");
    const specimen = gl.getUniformLocation(program, "specimen");

    return {
        load(positions) {
            gl.bufferData(gl.ARRAY_BUFFER, positions, gl.STATIC_DRAW);
            if (gl.getError() !== gl.NO_ERROR) {
                vertexCount = 0;
                throw new Error("Could not upload STL geometry");
            }
            vertexCount = positions.length / 3;
        },
        clear() {
            gl.bufferData(gl.ARRAY_BUFFER, 0, gl.STATIC_DRAW);
            vertexCount = 0;
            gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
        },
        draw(view, color, mesh = false, demo = false) {
            const width = gl.drawingBufferWidth;
            const height = gl.drawingBufferHeight;
            if (!width || !height) return;
            const scale = 2.62 * Math.min(width, height);
            gl.viewport(0, 0, width, height);
            gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
            gl.uniform2f(projection, scale / width, scale / height);
            gl.uniform4f(rotation, Math.cos(view.yaw), Math.sin(view.yaw), Math.cos(view.pitch), Math.sin(view.pitch));
            gl.uniform1f(distance, view.distance);
            gl.uniform3fv(tint, color);
            gl.uniform1i(wire, mesh);
            gl.uniform1i(specimen, demo);
            gl.drawArrays(gl.TRIANGLES, 0, vertexCount);
        },
        dispose
    };
}
