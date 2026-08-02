#!/usr/bin/env python3
"""Export one glossy-shapes-preview rounded cube as OBJ + MTL.

Matches demos/glossy-shapes-preview.html defaults:
  RoundedBoxGeometry(0.96, 0.96, 0.96, segments=5, radius=0.12)
  base #EBEBF0, metallic 0.58, smoothness 0.48
"""
from __future__ import annotations

import math
import os
from pathlib import Path

OUT_DIR = Path(__file__).resolve().parent
SIZE = 0.96
RADIUS = 0.12
SEGMENTS = 5

# glossy-shapes-preview defaults
BASE_HEX = (0xEB / 255.0, 0xEB / 255.0, 0xF0 / 255.0)
METALLIC = 0.58
SMOOTHNESS = 0.48


def clamp(v, lo, hi):
    return max(lo, min(hi, v))


def build_rounded_box(size: float, radius: float, segments: int):
    """Port of project RoundedBoxMeshFactory (Unity) → lists of v/n/uv/tri."""
    segments = clamp(segments, 2, 8)
    radius = clamp(radius, 0.02, size * 0.45 * 0.5)
    h = size * 0.5
    r = radius
    inner = h - r

    verts: list[tuple[float, float, float]] = []
    norms: list[tuple[float, float, float]] = []
    uvs: list[tuple[float, float]] = []
    tris: list[tuple[int, int, int]] = []

    def add_vert(p, n):
        idx = len(verts)
        verts.append(p)
        norms.append(n)
        # face-projected UV from normal
        an = (abs(n[0]), abs(n[1]), abs(n[2]))
        if an[1] >= an[0] and an[1] >= an[2]:
            u, v = p[0], p[2]
        elif an[0] >= an[2]:
            u, v = p[2], p[1]
        else:
            u, v = p[0], p[1]
        uvs.append((u / size + 0.5, v / size + 0.5))
        return idx

    def quad(a, b, c, d, n):
        i0 = add_vert(a, n)
        i1 = add_vert(b, n)
        i2 = add_vert(c, n)
        i3 = add_vert(d, n)
        tris.append((i0, i1, i2))
        tris.append((i0, i2, i3))

    def vadd(a, b):
        return (a[0] + b[0], a[1] + b[1], a[2] + b[2])

    def vscale(a, s):
        return (a[0] * s, a[1] * s, a[2] * s)

    def vnorm(a):
        l = math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2]) or 1.0
        return (a[0] / l, a[1] / l, a[2] / l)

    # 6 faces
    quad((-inner, -inner, h), (inner, -inner, h), (inner, inner, h), (-inner, inner, h), (0, 0, 1))
    quad((inner, -inner, -h), (-inner, -inner, -h), (-inner, inner, -h), (inner, inner, -h), (0, 0, -1))
    quad((h, -inner, inner), (h, -inner, -inner), (h, inner, -inner), (h, inner, inner), (1, 0, 0))
    quad((-h, -inner, -inner), (-h, -inner, inner), (-h, inner, inner), (-h, inner, -inner), (-1, 0, 0))
    quad((-inner, h, inner), (inner, h, inner), (inner, h, -inner), (-inner, h, -inner), (0, 1, 0))
    quad((-inner, -h, -inner), (inner, -h, -inner), (inner, -h, inner), (-inner, -h, inner), (0, -1, 0))

    def edge(face_center, axis_a, axis_b, along, half_out, edge_len):
        axis_a = vnorm(axis_a)
        axis_b = vnorm(axis_b)
        along = vnorm(along)
        # mid on outer face
        mid = vadd(
            (
                face_center[0] - along[0] * (face_center[0] * along[0] + face_center[1] * along[1] + face_center[2] * along[2]),
                face_center[1] - along[1] * (face_center[0] * along[0] + face_center[1] * along[1] + face_center[2] * along[2]),
                face_center[2] - along[2] * (face_center[0] * along[0] + face_center[1] * along[1] + face_center[2] * along[2]),
            ),
            vscale(along, half_out),
        )
        # Project face_center onto plane perp to along, then push out
        dot = face_center[0] * along[0] + face_center[1] * along[1] + face_center[2] * along[2]
        mid = (
            face_center[0] - along[0] * dot + along[0] * half_out,
            face_center[1] - along[1] * dot + along[1] * half_out,
            face_center[2] - along[2] * dot + along[2] * half_out,
        )
        start = len(verts)
        s = segments
        for i in range(s + 1):
            ang = (i / s) * math.pi * 0.5
            nrm = vnorm(vadd(vscale(axis_a, math.cos(ang)), vscale(axis_b, math.sin(ang))))
            p0 = vadd(vadd(mid, vscale(along, -edge_len * 0.5)), vscale(nrm, r))
            p1 = vadd(vadd(mid, vscale(along, edge_len * 0.5)), vscale(nrm, r))
            add_vert(p0, nrm)
            add_vert(p1, nrm)
        for i in range(s):
            i0 = start + i * 2
            tris.append((i0, i0 + 2, i0 + 3))
            tris.append((i0, i0 + 3, i0 + 1))

    el = inner * 2
    # Z = ±h edges (simplified set matching factory intent)
    edge((inner, inner, 0), (1, 0, 0), (0, 1, 0), (0, 0, 1), h, el)
    edge((-inner, inner, 0), (0, 1, 0), (-1, 0, 0), (0, 0, 1), h, el)
    edge((-inner, -inner, 0), (-1, 0, 0), (0, -1, 0), (0, 0, 1), h, el)
    edge((inner, -inner, 0), (0, -1, 0), (1, 0, 0), (0, 0, 1), h, el)
    edge((inner, inner, 0), (0, 1, 0), (1, 0, 0), (0, 0, -1), h, el)
    edge((-inner, inner, 0), (-1, 0, 0), (0, 1, 0), (0, 0, -1), h, el)
    edge((-inner, -inner, 0), (0, -1, 0), (-1, 0, 0), (0, 0, -1), h, el)
    edge((inner, -inner, 0), (1, 0, 0), (0, -1, 0), (0, 0, -1), h, el)
    # X edges
    edge((0, inner, inner), (0, 0, 1), (0, 1, 0), (1, 0, 0), h, el)
    edge((0, inner, -inner), (0, 1, 0), (0, 0, -1), (1, 0, 0), h, el)
    edge((0, -inner, -inner), (0, 0, -1), (0, -1, 0), (1, 0, 0), h, el)
    edge((0, -inner, inner), (0, -1, 0), (0, 0, 1), (1, 0, 0), h, el)
    edge((0, inner, -inner), (0, 0, 1), (0, 1, 0), (-1, 0, 0), h, el)
    edge((0, inner, inner), (0, 1, 0), (0, 0, -1), (-1, 0, 0), h, el)
    edge((0, -inner, inner), (0, 0, -1), (0, -1, 0), (-1, 0, 0), h, el)
    edge((0, -inner, -inner), (0, -1, 0), (0, 0, 1), (-1, 0, 0), h, el)

    def corner(center, ax, ay, az):
        ax, ay, az = vnorm(ax), vnorm(ay), vnorm(az)
        s = segments
        ids = [[0] * (s + 1) for _ in range(s + 1)]
        for j in range(s + 1):
            v_ang = j / s * math.pi * 0.5
            for i in range(s + 1):
                u_ang = i / s * math.pi * 0.5
                nrm = vnorm(
                    vadd(
                        vadd(
                            vscale(ax, math.cos(u_ang) * math.cos(v_ang)),
                            vscale(ay, math.sin(u_ang) * math.cos(v_ang)),
                        ),
                        vscale(az, math.sin(v_ang)),
                    )
                )
                ids[i][j] = add_vert(vadd(center, vscale(nrm, r)), nrm)
        for j in range(s):
            for i in range(s):
                a, b, c, d = ids[i][j], ids[i + 1][j], ids[i + 1][j + 1], ids[i][j + 1]
                tris.append((a, b, c))
                tris.append((a, c, d))

    corner((inner, inner, inner), (1, 0, 0), (0, 1, 0), (0, 0, 1))
    corner((-inner, inner, inner), (0, 1, 0), (-1, 0, 0), (0, 0, 1))
    corner((-inner, -inner, inner), (-1, 0, 0), (0, -1, 0), (0, 0, 1))
    corner((inner, -inner, inner), (0, -1, 0), (1, 0, 0), (0, 0, 1))
    corner((inner, inner, -inner), (0, 1, 0), (1, 0, 0), (0, 0, -1))
    corner((-inner, inner, -inner), (-1, 0, 0), (0, 1, 0), (0, 0, -1))
    corner((-inner, -inner, -inner), (0, -1, 0), (-1, 0, 0), (0, 0, -1))
    corner((inner, -inner, -inner), (1, 0, 0), (0, -1, 0), (0, 0, -1))

    return verts, norms, uvs, tris


def write_mtl(path: Path):
    # Ns maps roughly from smoothness: higher smoothness → higher Ns
    ns = 10.0 + SMOOTHNESS * 200.0
    kd = BASE_HEX
    # specular approx from metallic
    ks = tuple(kd[i] * METALLIC + 0.04 * (1.0 - METALLIC) for i in range(3))
    text = f"""# glossy-shapes-preview single cube material
# baseColor=#EBEBF0 metallic={METALLIC} smoothness={SMOOTHNESS}
# depth/ao/edge/grad are shader-only; see block_style.json
newmtl GlossyRoundedCube
Ka {kd[0]:.6f} {kd[1]:.6f} {kd[2]:.6f}
Kd {kd[0]:.6f} {kd[1]:.6f} {kd[2]:.6f}
Ks {ks[0]:.6f} {ks[1]:.6f} {ks[2]:.6f}
Ns {ns:.3f}
Ni 1.450000
d 1.000000
illum 2
"""
    path.write_text(text, encoding="utf-8")


def write_obj(path: Path, mtl_name: str, verts, norms, uvs, tris):
    lines = [
        "# glossy-shapes-preview single rounded cube",
        f"# size={SIZE} radius={RADIUS} segments={SEGMENTS}",
        f"mtllib {mtl_name}",
        "o GlossyRoundedCube",
        "usemtl GlossyRoundedCube",
        "s 1",
    ]
    for x, y, z in verts:
        lines.append(f"v {x:.6f} {y:.6f} {z:.6f}")
    for x, y, z in norms:
        lines.append(f"vn {x:.6f} {y:.6f} {z:.6f}")
    for u, v in uvs:
        lines.append(f"vt {u:.6f} {v:.6f}")
    for a, b, c in tris:
        # OBJ is 1-based; include v/vt/vn
        a += 1
        b += 1
        c += 1
        lines.append(f"f {a}/{a}/{a} {b}/{b}/{b} {c}/{c}/{c}")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")


def main():
    verts, norms, uvs, tris = build_rounded_box(SIZE, RADIUS, SEGMENTS)
    obj_path = OUT_DIR / "glossy-rounded-cube.obj"
    mtl_path = OUT_DIR / "glossy-rounded-cube.mtl"
    write_mtl(mtl_path)
    write_obj(obj_path, mtl_path.name, verts, norms, uvs, tris)
    print(f"Wrote {obj_path}")
    print(f"Wrote {mtl_path}")
    print(f"verts={len(verts)} tris={len(tris)}")


if __name__ == "__main__":
    main()
