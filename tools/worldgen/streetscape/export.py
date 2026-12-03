"""Export of the street-furniture prototype library and the small generated textures.

art-source/world/props/street_props.glb   prototypes (LOD0, .lod1, .col nodes), sign faces embedded
art-source/world/props/props_meta.json    triangle counts per prototype/LOD (mesh budget table)
art-source/world/signs/<code>.png         our sign-face reproductions (streetscape.signs)
art-source/world/textures/{fence_mesh,dock_digits}.png
All deterministic (same inputs -> same bytes).
"""

from __future__ import annotations

import functools
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from terrain_mesh.gltf import GLB

from . import props as PP
from . import life_cars as LC
from . import vehicle_lod_atlas as VLA
from . import signs as SG
from . import hedge_textures as HT
from . import chain_bollards as CB
from . import field_bales as FB
from . import furniture_textures as FT
from . import plot_kit as PKT
from . import sign_norms as SN
from .materials import M

REPO = Path(__file__).resolve().parents[3]
ART = REPO / "art-source" / "world"



CREASE_DEG = 38.0       # WORKING_VALUE: faces meeting at more than this keep a hard edge (box corners, 6-gon posts)


def crease_normals(prims, angle_deg=CREASE_DEG):
    """Per-corner normals for one prototype (ADR 0041 par. 7): corners are welded by position (0.5 mm) across all
    primitives of the mesh and averaged (area weighted) over the faces within `angle_deg` of the corner's own face,
    so curved shells shade smooth and real creases stay hard. Returns new prims with "N" and re-indexed V / UV / T."""
    if not prims:
        return prims
    cs = float(np.cos(np.radians(angle_deg)))
    P, _F, own = [], [], []
    for k, p in enumerate(prims):
        V, T = np.asarray(p["V"], float), np.asarray(p["T"], np.int64).reshape(-1, 3)
        P.append(V[T])                                   # (m, 3, 3)
        own += [k] * len(T)
    C = np.concatenate(P) if P else np.zeros((0, 3, 3))
    if len(C) == 0:
        return prims
    fn = np.cross(C[:, 1] - C[:, 0], C[:, 2] - C[:, 0])
    ln = np.linalg.norm(fn, axis=1)
    fu = fn / np.where(ln > 1e-12, ln, 1.0)[:, None]
    key = np.round(C.reshape(-1, 3) / 0.0005).astype(np.int64)
    _, pid = np.unique(key, axis=0, return_inverse=True)
    pid = pid.reshape(-1)
    face = np.repeat(np.arange(len(C)), 3)
    order = np.argsort(pid, kind="stable")
    bounds = np.flatnonzero(np.diff(pid[order])) + 1
    N = np.zeros((len(C) * 3, 3))
    for grp in np.split(order, bounds):
        f = face[grp]
        if len(grp) == 1:
            N[grp[0]] = fu[f[0]]
            continue
        U = fu[f]
        mask = (U @ U.T) >= cs
        N[grp] = mask.astype(float) @ fn[f]
    nl = np.linalg.norm(N, axis=1)
    bad = nl < 1e-12
    N[bad] = fu[face[bad]]
    nl = np.linalg.norm(N, axis=1)
    N[nl < 1e-12] = [0.0, 0.0, 1.0]
    N /= np.linalg.norm(N, axis=1)[:, None]
    N = N.reshape(-1, 3, 3)
    out, off = [], 0
    for p in prims:
        V, T = np.asarray(p["V"], float), np.asarray(p["T"], np.int64).reshape(-1, 3)
        UV = np.asarray(p["UV"], float) if p.get("UV") is not None else np.zeros((len(V), 2))
        m = len(T)
        rows = np.concatenate([V[T].reshape(-1, 3), np.round(N[off:off + m].reshape(-1, 3), 3), UV[T].reshape(-1, 2)], axis=1)
        off += m
        uniq, inv = np.unique(np.round(rows, 5), axis=0, return_inverse=True)
        q = dict(p)
        q["V"], q["N"], q["UV"], q["T"] = uniq[:, :3], uniq[:, 3:6], uniq[:, 6:8], inv.reshape(-1, 3)
        out.append(q)
    return out


def fence_mesh_png():
    """3D welded panel mesh 50 x 200 mm (vertical wires 50 mm apart, horizontal 200 mm), 1 m tile, alpha."""
    n = 512
    im = Image.new("RGBA", (n, n), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for k in range(20):
        x = int(k * n / 20)
        d.rectangle([x, 0, x + 2, n], fill=(255, 255, 255, 255))
    for k in range(5):
        y = int(k * n / 5)
        d.rectangle([0, y, n, y + 3], fill=(255, 255, 255, 255))
    return im


def car_dirt_png(w=512, h=128, seed=41):
    """Road film of a parked car (ADR 0041 par. 8), white RGB + alpha, tiles in u. v = 0 (image bottom) is the sill /
    bumper edge: dense film that thins upward into splatter and is gone at v = 1 (the top edge of the overlay
    mesh must not show). Vertical run marks where melt water washed the film. WORKING_VALUE look, no measured data."""
    rng = np.random.default_rng(seed)

    def field(sx, sy):
        a = rng.random((h, w))
        for ax, n in ((1, sx), (0, sy)):
            k = max(1, int(n))
            c = np.cumsum(np.concatenate([a, a, a], axis=ax) if ax == 1 else np.pad(a, ((k, k), (0, 0)), mode="edge"), axis=ax)
            if ax == 1:
                a = (c[:, w + k:2 * w + k] - c[:, w - k:2 * w - k]) / (2 * k)
            else:
                a = (c[2 * k:2 * k + h] - c[:h]) / (2 * k)
        return (a - a.min()) / max(1e-6, a.max() - a.min())
    v = (1.0 - (np.arange(h) + 0.5) / h)[:, None]
    big, mid, fine = field(40, 10), field(8, 6), field(1, 1)
    runs = field(2, 40)
    edge = 0.62 + 0.30 * big                                   # where the dense film ends (v)
    film = np.clip((edge - v) / 0.30, 0, 1) ** 1.2 * (0.72 + 0.28 * mid)
    splat = np.clip((fine * 0.6 + mid * 0.4 - 0.52 - 0.35 * v) * 6.0, 0, 1) * 0.55        # droplets above the film
    a = np.clip(np.maximum(film, splat) * (1.0 - 0.45 * np.clip((runs - 0.62) * 5, 0, 1) * (v > 0.12)), 0, 1)
    a *= np.clip((1.0 - v) / 0.12, 0, 1)                       # nothing at the top edge
    rgb = np.clip(0.82 + 0.18 * mid + 0.10 * (fine - 0.5), 0, 1)
    im = np.dstack([rgb * 255, rgb * 255, rgb * 250, a * 255]).astype(np.uint8)
    return Image.fromarray(im, "RGBA")


@functools.cache
def _generated_textures():
    """The procedural PNGs of textures() - a pure function of the code (no input data), so rendered and encoded once
    per process (ADR 0281 K5: build_world called textures() 3x, ~57 s in the cloud). Two parts so textures() keeps
    the dict order / override order of the original single literal around the two files read from disk."""
    head = {**{k: SG.png_bytes(im) for k, im in FT.textures().items()},
            "fence_mesh": SG.png_bytes(fence_mesh_png()), "dock_digits": SG.png_bytes(SG.digits_atlas()),
            "plate_back": SG.png_bytes(SG.plate_back()), "car_dirt": SG.png_bytes(car_dirt_png()),
            "car_plates": SG.png_bytes(LC.plate_atlas()),
            "car_tyre": SG.png_bytes(LC.tyre_texture())}
    tail = {**{k: SG.png_bytes(im) for k, im in HT.textures().items()},
            # house plot kit (ADR 0114): one alpha atlas for fences / gates / garden plants (streetscape.plot_kit)
            **{k: SG.png_bytes(im) for k, im in PKT.textures().items()},
            **{k: SG.png_bytes(im) for k, im in CB.textures().items()},      # ADR 0183
            **{k: SG.png_bytes(im) for k, im in FB.textures().items()}}      # ADR 0346
    return tuple(head.items()), tuple(tail.items())


def textures():
    head, tail = _generated_textures()
    return {**dict(head),
            # hero viaduct railing (ADR 0067): generated by art-source/world/materials/_src/sets_viaduct.py --railing
            "viaduct_steel": (ART / "textures" / "viaduct_steel.png").read_bytes(),
            # hero fire station (ADR 0070): fence / gate / lettering, art-source/world/materials/_src/sets_fire_station.py --alpha
            "fire_station_alpha": (ART / "textures" / "fire_station_alpha.png").read_bytes(),
            **dict(tail)}


def glb_materials():
    tx = textures()
    out = {}
    for k, v in M.items():
        v = dict(v)
        if "texture" in v:
            v["texture_png"] = tx[v.pop("texture")]
        out[k] = v
    return out


def export(codes, boards, out_dir=None):
    out_dir = Path(out_dir) if out_dir else ART / "props"
    sign_dir = (out_dir.parent / "signs") if out_dir != ART / "props" else ART / "signs"
    tex_dir = (out_dir.parent / "textures") if out_dir != ART / "props" else ART / "textures"
    VLA.generate(texture_dir=tex_dir)
    for d in (out_dir, sign_dir, tex_dir):
        d.mkdir(parents=True, exist_ok=True)
    mats = dict(glb_materials())
    sign_png = {}
    reverse_faces = {SG.TAXI_REVERSE[c] for c in codes if c in SG.TAXI_REVERSE}
    for c in sorted(set(codes) | reverse_faces):
        _, im = SG.face(c)
        sign_png[c] = SG.png_bytes(SG.weather(im.resize((256, 256), SG.Image.LANCZOS), c))
        mats[f"sign_{c}"] = {"color": [1, 1, 1], "rough": 0.45, "texture_png": sign_png[c], "alpha_cutoff": 0.5}
    for c, (w, h, im) in sorted(boards.items()):
        if c.startswith("MG"):         # ADR 0189: masonry gate kit atlas (brick, concrete, plaques, faces) - native
            sign_png[c] = SG.png_bytes(im.convert("RGB"))      # resolution, its own wear, matt like masonry
            mats[f"sign_{c}"] = {"color": [1, 1, 1], "rough": 0.85, "texture_png": sign_png[c]}
            continue
        ww = 512
        hh = max(32, int(round(ww * im.size[1] / im.size[0])))
        face = SG.weather(im.resize((ww, hh), SG.Image.LANCZOS), c, 0.7)
        if c.startswith("OB_"):        # ADR 0162: plain grey back band under the face -> 1 material per board
            bpx = PP.BOARD_BAND_PX
            full = SG.Image.new("RGB", (ww, hh + bpx), PP.BOARD_BACK_SRGB)
            full.paste(face.convert("RGB"), (0, 0))
            face = full
            PP.BOARD_BAND[c] = bpx / (hh + bpx)
        sign_png[c] = SG.png_bytes(face)
        mats[f"sign_{c}"] = {"color": [1, 1, 1], "rough": 0.45, "texture_png": sign_png[c]}
    from . import life_props as LP
    for c in sorted(LP.SIGNS):
        b = SG.png_bytes(LP.sign_texture(c))
        sign_png[f"facade_{c}"] = b
        mats[f"sign_facade_{c}"] = {"color": [1, 1, 1], "rough": 0.5, "texture_png": b}
    pb = SG.png_bytes(LP.plate_texture())
    tex_extra = {"plate_pl": pb}
    mats["plate_pl"] = {"color": [1, 1, 1], "rough": 0.4, "texture_png": pb}
    for c, b in sign_png.items():
        p = sign_dir / f"{c}.png"
        if not p.exists() or p.read_bytes() != b:
            p.write_bytes(b)
    for k, b in {**textures(), **tex_extra}.items():
        p = tex_dir / f"{k}.png"
        if not p.exists() or p.read_bytes() != b:
            p.write_bytes(b)
    P = PP.build_all(codes, {c: (w, h) for c, (w, h, _) in boards.items()})
    glb = GLB(mats)
    meta = {}
    for name in sorted(P):
        lod0, lod1, col, *more = P[name]
        t0 = glb_tris = 0
        # Vehicles (ADR 0050): contact shadow / AO patch as its own node "<name>.contact" with the shader parameters in
        # its extras; InstanceImporter turns every distinct spec into one instanced prototype (one draw per spec, not
        # one per vehicle prototype and LOD).
        cspec = LP.contact_spec(name)
        if cspec is not None:
            cm = PP.Mesh()
            LP.contact_quad(cm, cspec)
            glb.add_mesh(name + ".contact", cm.out(), {"contact": cspec})
        prims = LC.paint_deposition(crease_normals(lod0.out()), name)
        prims = VLA.tractor_glass(prims, name)
        extras = {"lod": 0}
        vehicle = name.startswith(VLA.PREFIXES)
        if vehicle:
            extras.update(vehicle_lod_atlas=True, vehicle_lod_ends_m=(
                [25.0, 85.0, 300.0] if name.startswith(("car_", "van_")) else [40.0, 100.0, 300.0]))
        glb.add_mesh(name, prims, extras)
        t0 = sum(len(p["T"]) for p in prims)
        p1 = LC.paint_deposition(crease_normals(lod1.out()), name)
        p1 = VLA.consolidate(p1, name)
        glb.add_mesh(name + ".lod1", p1, {"lod": 1})
        t1 = sum(len(p["T"]) for p in p1)
        if col is not None:
            glb.add_mesh(name + ".col", col.out(), {"collision": True})
        meta[name] = {"tris_lod0": int(t0), "tris_lod1": int(t1), "materials": sorted({p["mat"] for p in prims})}
        if vehicle:
            meta[name]["materials_lod1"] = [p["mat"] for p in p1]
        if more and more[0] is not None:          # optional third LOD (cars, vans: far parking rows)
            p2 = LC.paint_deposition(crease_normals(more[0].out()), name)
            p2 = VLA.consolidate(p2, name)
            glb.add_mesh(name + ".lod2", p2, {"lod": 2})
            meta[name]["tris_lod2"] = int(sum(len(p["T"]) for p in p2))
            if vehicle:
                meta[name]["materials_lod2"] = [p["mat"] for p in p2]
        elif name.startswith(("tractor_", "trailer_")):
            # The existing 276–316-triangle yard silhouette is already small. LOD2
            # aliases it rather than losing separate wheels/supports in another decimation.
            glb.add_mesh(name + ".lod2", p1, {"lod": 2, "vehicle_lod_alias": 1})
            meta[name]["tris_lod2"] = t1
            meta[name]["materials_lod2"] = [p["mat"] for p in p1]
            meta[name]["lod2_alias"] = 1
        del glb_tris
    data = glb.bytes({"library": "street_props", "frame": "x right, y front, z up (glTF: x=-x, y=z, z=y)"})
    (out_dir / "street_props.glb").write_bytes(data)
    type_2 = sorted((set(codes) & SN.FOIL_TYPE_2_FACES)
                    | {c for c, (_, _, im) in boards.items() if im.info.get("retroreflective_type") == 2})
    text = json.dumps({"prototypes": meta, "boards_m": {c: [w, h] for c, (w, h, _) in boards.items()},
                       "retroreflective_type_2": type_2},
                      indent=1, sort_keys=True) + "\n"
    (out_dir / "props_meta.json").write_text(text, encoding="utf-8", newline="\n")
    return meta
