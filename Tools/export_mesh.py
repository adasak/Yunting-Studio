"""Blender background export of selected meshes for the GCM1 decoder tests.

This standalone geometry sample does not replace the full scene, navigation,
light charts, or material library. It deliberately omits object and file names.
"""
from pathlib import Path
import struct
import sys
import zlib

import bpy
import numpy as np


def deflate(data):
    return zlib.compress(data, 6)[2:-4]


def delta(values):
    """Zigzag the signed modular difference and split low/high byte streams."""
    u = values.astype("<u2")
    u[1:] = u[1:] - u[:-1]
    zig = ((u << 1) ^ (u.view("<i2") >> 15)).astype("<u2")
    return zig.reshape(-1).view("u1").reshape(-1, 2).T.tobytes()


def encode(record):
    name, glass, verts, indices = record
    p = verts[:, :12].copy().view("<f4")
    if not np.isfinite(p).all() or np.abs(p).max() >= 9999 or indices.max() >= len(verts):
        raise ValueError("Invalid geometry: " + name)
    # Keep adjacent planes on common binary lattice lines. Precision on a
    # kitchen fixture is normally 1/16384 metre, large walls use 1/4096 m.
    step = np.exp2(np.ceil(np.log2(np.maximum(np.ptp(p, axis=0) / 65533, 2.**-14))))
    origin = np.floor(p.min(axis=0) / step) * step
    short = np.rint((p - origin) / step)
    assert short.max() <= 65535 and short.min() >= 0
    coords = b"".join(delta(short[:, i]) for i in range(3))
    attr = verts[:, 12:].copy()
    attr[1:, :3] = attr[1:, :3] - attr[:-1, :3]
    header = b"GCM1" + struct.pack("<6f", *origin, *step)
    payload = header + deflate(coords + attr.T.tobytes() + delta(indices))
    tag = name.encode("ascii")
    if not (1 <= len(tag) <= 255 and 1 <= len(verts) <= 65535 and 1 <= len(indices) <= 60000):
        raise ValueError(f"Batch exceeds runtime limits: {name}")
    return (struct.pack("<BBiii", len(tag), glass, len(verts), len(indices), len(payload)) +
            tag + payload, name, len(indices)//3, step.max())


def batches(obj, depsgraph, tag):
    instance = obj.evaluated_get(depsgraph)
    mesh = instance.to_mesh()
    try:
        mesh.calc_loop_triangles()
        if not mesh.loop_triangles:
            return
        # Exchange Blender Y/Z and reverse triangle winding for Unity. Negative
        # scale may already compensate for this reflection.
        world = np.array(instance.matrix_world)[[0, 2, 1]]
        linear = world[:, :3]
        normal_matrix = np.linalg.inv(linear)
        triangles = np.empty(len(mesh.loop_triangles) * 3, dtype=np.int32)
        mesh.loop_triangles.foreach_get("loops", triangles)
        if np.linalg.det(linear) < 0:
            triangles = triangles.reshape(-1, 3)[:, ::-1].reshape(-1)
        points = np.empty(len(mesh.vertices) * 3, dtype=np.float32)
        mesh.vertices.foreach_get("co", points)
        points = points.reshape(-1, 3) @ linear.T + world[:, 3]
        ids = np.empty(len(mesh.loops), dtype=np.int32)
        mesh.loops.foreach_get("vertex_index", ids)
        normals = np.empty(len(mesh.loops) * 3, dtype=np.float32)
        mesh.corner_normals.foreach_get("vector", normals)
        normals = normals.reshape(-1, 3) @ normal_matrix
        normals /= np.maximum(np.linalg.norm(normals, axis=1, keepdims=True), 1e-9)
        color = instance.active_material.diffuse_color if instance.active_material else instance.color
        srgb = np.power(np.clip(np.asarray(color[:3]), 0, 1), 1 / 2.2)
        for start in range(0, len(triangles), 60000):
            tri = triangles[start:start+60000]
            rows = np.zeros((len(tri), 28), dtype="u1")
            rows[:, :12] = points[ids[tri]].astype("<f4").view("u1")
            rows[:, 12:15] = np.rint(normals[tri]*127).astype("i1").view("u1")
            rows[:, 16:19] = np.rint(srgb * 255).astype("u1")
            rows[:, 19] = 255
            # Deduplicate complete corners, retaining hard edges and first-use order.
            _, first, index = np.unique(rows.view("V28").ravel(), return_index=True, return_inverse=True)
            order = np.argsort(first)
            remap = np.empty(len(first), dtype="<u2")
            remap[order] = np.arange(len(first))
            yield encode((tag, 0, rows[first[order]], remap[index.reshape(-1)]))
    finally:
        instance.to_mesh_clear()


def main(path):
    if path.suffix.lower() != ".ytmesh":
        raise ValueError("Use an output filename ending in .ytmesh")
    scene = bpy.context.evaluated_depsgraph_get()
    objects = sorted((o for o in bpy.context.selected_objects if o.type == "MESH"), key=lambda o: o.name)
    count = total = 0
    # The demo stream reuses the scene container but has no household metadata.
    with path.open("xb") as dst:
        dst.write(struct.pack("<ii", 0x57593131, 2) + b"{}")
        for i, obj in enumerate(objects):
            for data, _, nt, _ in batches(obj, scene, f"mesh{i:04}"):
                count += 1
                if count > 1600:
                    raise ValueError("Too many batches for the runtime reader")
                total += nt
                dst.write(data)
        if not count:
            raise ValueError("Select at least one mesh with faces before saving your file")
        dst.write(bytes(1))
    print(f"GCM1: {count} batches, {total} triangles")


if __name__ == "__main__":
    main(Path(sys.argv[sys.argv.index("--") + 1]))
