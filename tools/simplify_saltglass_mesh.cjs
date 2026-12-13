// Offline import only. The input packs interleaved position, normal and UV plus triangle indices.
const fs = require("node:fs");
const { MeshoptSimplifier } = require("meshoptimizer");

async function main() {
    await MeshoptSimplifier.ready;
    const bytes = fs.readFileSync(0);
    const vertices = bytes.readUInt32LE(0);
    const attributes = new Float32Array(bytes.buffer, bytes.byteOffset + 4, vertices * 8);
    const indices = new Uint32Array(bytes.buffer, bytes.byteOffset + 4 + vertices * 32,
        (bytes.length - 4 - vertices * 32) / 4);
    const positions = new Float32Array(vertices * 3);
    const shading = new Float32Array(vertices * 5);
    for (let i = 0; i < vertices; i++) {
        positions.set(attributes.subarray(8 * i, 8 * i + 3), 3 * i);
        shading.set(attributes.subarray(8 * i + 3, 8 * i + 8), 5 * i);
    }
    const [result] = MeshoptSimplifier.simplifyWithAttributes(indices, positions, 3, shading,
        5, [.06, .06, .06, .35, .35], null, Number(process.argv[2]) * 3, 1, []);
    process.stdout.write(Buffer.from(result.buffer, result.byteOffset, result.byteLength));
}
main().catch(error => { console.error(error); process.exitCode = 1; });
