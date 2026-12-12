export const maxFileBytes = 20 * 1024 * 1024;
const binaryHeaderBytes = 84;
const binaryFacetBytes = 50;
const coordinatesPerFacet = 9;
const decimal = /^[+-]?(?:\d+\.?\d*|\.\d+)(?:[eE][+-]?\d+)?$/;

export class StlWithoutSurfaceError extends Error {}

export function parseStl(buffer) {
    if (buffer.byteLength === 0 || buffer.byteLength > maxFileBytes) {
        throw new Error("Invalid STL size");
    }

    // Binary STL can also start with "solid". Its facet count and exact length identify it.
    const data = new DataView(buffer);
    const count = data.byteLength >= binaryHeaderBytes ? data.getUint32(80, true) : 0;
    const positions = count > 0 && data.byteLength === binaryHeaderBytes + count * binaryFacetBytes
        ? readBinaryFacets(data, count)
        : readTextFacets(decodeStlText(data));

    // Do this before uploading to the GPU so coordinates in any STL unit fit the same view.
    const min = [Infinity, Infinity, Infinity];
    const max = [-Infinity, -Infinity, -Infinity];
    for (let index = 0; index < positions.length; index++) {
        const axis = index % 3;
        min[axis] = Math.min(min[axis], positions[index]);
        max[axis] = Math.max(max[axis], positions[index]);
    }

    const center = min.map((value, axis) => (value + max[axis]) / 2);
    const radius = Math.hypot(...min.map((value, axis) => max[axis] - value)) / 2;
    if (radius === 0 || !hasSurface(positions)) {
        throw new StlWithoutSurfaceError("STL has no visible triangles");
    }

    for (let index = 0; index < positions.length; index++) {
        positions[index] = (positions[index] - center[index % 3]) / radius;
    }
    return positions;
}

function hasSurface(positions) {
    for (let index = 0; index < positions.length; index += coordinatesPerFacet) {
        const ax = positions[index + 3] - positions[index];
        const ay = positions[index + 4] - positions[index + 1];
        const az = positions[index + 5] - positions[index + 2];
        const bx = positions[index + 6] - positions[index];
        const by = positions[index + 7] - positions[index + 1];
        const bz = positions[index + 8] - positions[index + 2];
        if (ay * bz !== az * by || az * bx !== ax * bz || ax * by !== ay * bx) {
            return true;
        }
    }
    return false;
}

function readBinaryFacets(data, count) {
    const positions = new Float32Array(count * coordinatesPerFacet);
    for (let facet = 0; facet < count; facet++) {
        const offset = binaryHeaderBytes + facet * binaryFacetBytes;
        for (let component = 0; component < 12; component++) {
            const value = data.getFloat32(offset + component * 4, true);
            if (!Number.isFinite(value)) {
                throw new Error("Invalid STL coordinate");
            }
            if (component >= 3) {
                positions[facet * coordinatesPerFacet + component - 3] = value;
            }
        }
    }
    return positions;
}

function decodeStlText(data) {
    // Match StreamReader's BOM detection for text models already accepted by storage.
    const bom = data.byteLength >= 4 ? data.getUint32(0) : 0;
    if (bom === 0xfffe0000 || bom === 0x0000feff) {
        if (data.byteLength % 4 !== 0) {
            throw new Error("Incomplete UTF-32 sequence");
        }
        let text = "";
        for (let offset = 4; offset < data.byteLength; offset += 4) {
            text += String.fromCodePoint(data.getUint32(offset, bom === 0xfffe0000));
        }
        return text;
    }

    const prefix = data.byteLength >= 2 ? data.getUint16(0) : 0;
    const encoding = prefix === 0xfffe ? "utf-16le" : prefix === 0xfeff ? "utf-16be" : "utf-8";
    return new TextDecoder(encoding, { fatal: true }).decode(data);
}

function* nonemptyLines(text) {
    for (const [line] of text.matchAll(/[^\r\n]+/g)) {
        const trimmed = line.trim();
        if (trimmed) {
            yield trimmed;
        }
    }
}

function readTextFacets(text) {
    const lines = nonemptyLines(text);
    const nextLine = () => lines.next().value;
    if (!/^solid(?:[ \t]|$)/.test(nextLine() ?? "")) {
        throw new Error("Missing STL header");
    }

    let positions = new Float32Array(256 * coordinatesPerFacet);
    let length = 0;
    let line = nextLine();
    while (line && !/^endsolid(?:[ \t]|$)/.test(line)) {
        readVector(line, /^facet\s+normal\s+/);
        if (!/^outer\s+loop$/.test(nextLine() ?? "")) {
            throw new Error("Missing STL facet loop");
        }

        if (length === positions.length) {
            const expanded = new Float32Array(length * 2);
            expanded.set(positions);
            positions = expanded;
        }
        for (let vertex = 0; vertex < 3; vertex++) {
            positions.set(readVector(nextLine() ?? "", /^vertex\s+/), length);
            length += 3;
        }

        if (nextLine() !== "endloop" || nextLine() !== "endfacet") {
            throw new Error("Incomplete STL facet");
        }
        line = nextLine();
    }

    if (length === 0 || !line || nextLine() !== undefined) {
        throw new Error("Incomplete STL model");
    }
    return positions.subarray(0, length);
}

function readVector(line, prefix) {
    const coordinates = line.replace(prefix, "").split(/\s+/);
    if (line.length > 1024 || !prefix.test(line) || coordinates.length !== 3 ||
        !coordinates.every(value => decimal.test(value))) {
        throw new Error("Invalid STL vector");
    }

    const values = coordinates.map(value => Math.fround(Number(value)));
    if (!values.every(Number.isFinite)) {
        throw new Error("Invalid STL coordinate");
    }
    return values;
}

export async function fetchStl(source, signal) {
    const response = await fetch(source, { cache: "no-store", redirect: "error", signal });
    const type = response.headers.get("Content-Type")?.split(";", 1)[0];
    if (!response.ok || !["application/octet-stream", "model/stl", "application/sla", "model/x.stl-ascii", "model/x.stl-binary"].includes(type)) {
        throw new Error("STL unavailable");
    }
    return parseStl(await response.arrayBuffer());
}
