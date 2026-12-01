"""Steel girder bridge on a generated road deck, with authored span proportions."""

import numpy as np

from roads import meshing as M
from . import buildings_mesh as BM, hero_bridge as HB
from .truss_bridge import _member, _strip

KIND = "beam_bridge"
LAYERS = ("buildings", "buildings_low")
CONCRETE = "bridge_concrete"
GIRDER = "steel_painted_grey"
RAIL = "truss_steel"
UP = np.array([0.0, 0.0, 1.0])
# WORKING_VALUE: cross-section of the rebuilt steel superstructure.
GIRDER_DEPTH = 1.18
GIRDER_OFFSETS = (-2.85, 0.0, 2.85)


def plan(net, overrides):
    """Resolve each override once. A missing or fragmented span keeps the generic bridge."""
    targets = {}
    report = []
    for override in overrides:
        if override.get("kind") != KIND:
            continue
        ways = {str(w) for w in override["target"]["osm_way"]}
        chains = HB._chains(net, ways)
        if len(chains) == 1:
            c = chains[0]
            start, end = HB._run(c)
            # WORKING_VALUE: allow sampling at tag boundaries but reject an unrelated bridge run.
            if c.id not in targets and abs((end - start) / override["reference_run_m"] - 1) <= 0.05:
                # The design span sequence is authored west to east, regardless of chain direction.
                ends = (start, end) if c.line.point(start)[0] < c.line.point(end)[0] else (end, start)
                targets[c.id] = (override, ends)
                continue
        net.overrides_stale.append(override["id"])
        report.append({"id": override["id"], "status": "stale", "why": "expected one full elevated run"})
    return targets, report


class Deck:
    def __init__(self, chain, ends):
        self.chain = chain
        self.start, end = ends
        self.direction = np.sign(end - self.start)
        self.length = abs(end - self.start)

    def at(self, x):
        s = self.start + self.direction * x
        row = HB._station(self.chain, s)
        left, right = np.array(row["l"]), np.array(row["r"])
        t, n = self.chain.line.frame(s)
        along = np.append(t * self.direction, 0.0)
        north = np.append(n * np.sign(n[1]), 0.0)
        south, north_edge = (right, left) if n[1] > 0 else (left, right)
        center = np.array(row["c"])
        return center, along, north, south, north_edge


def _level_box(acc, layer, material, center, along, north, half_l, half_w, bottom, top):
    p = center.copy()
    p[2] = (bottom + top) / 2
    acc.box(layer, material, p, along * half_l, north * half_w, UP * (top - bottom) / 2)


def _supports(acc, buf, deck, joints, depth, zground, src):
    rows = []
    for i, x in enumerate(joints):
        center, along, north, south, edge = deck.at(x)
        slab = min(south[2], edge[2]) - depth
        bearing = slab - GIRDER_DEPTH
        abutment = i in (0, len(joints) - 1)
        mid = (south + edge) / 2 if abutment else center
        half_w = np.linalg.norm(edge[:2] - south[:2]) / 2 if abutment else 3.32
        half_l = 0.82 if abutment else 0.72
        ground = min(float(zground(*p[:2])) for p in (mid, mid - half_w * north, mid + half_w * north))
        bottom = min(ground - 0.65, bearing - 0.65)
        for layer in LAYERS:
            if abutment:
                _level_box(acc, layer, CONCRETE, mid, along, north, half_l, half_w, bottom, slab + 0.04)
                outward = -along if i == 0 else along
                for side in (-1, 1):
                    wing = mid + outward * 1.65 + north * side * (half_w - 0.18)
                    _level_box(acc, layer, CONCRETE, wing, along, north, 1.50, 0.22, bottom, slab + 0.04)
            else:
                _level_box(acc, layer, CONCRETE, mid, along, north, 0.59, 2.42, bottom, bearing - 0.46)
                _level_box(acc, layer, CONCRETE, mid, along, north, half_l, half_w, bearing - 0.46, bearing + 0.02)
                if layer == "buildings":
                    for offset in GIRDER_OFFSETS:
                        pad = mid + north * offset
                        _level_box(acc, layer, GIRDER, pad, along, north, 0.38, 0.42, bearing, bearing + 0.11)
        M.box(buf, "collision", "collision_building", mid[:2], along[:2], half_l, half_w,
              bottom, slab if abutment else bearing, src + ":support")
        rows.append({"kind": "abutment" if abutment else "pier", "station_m": round(float(x), 2),
                     "ground_m": round(ground, 2), "bottom_m": round(bottom, 2)})
    return rows


def _superstructure(acc, deck, joints, depth):
    for layer in LAYERS:
        detailed = layer == "buildings"
        step = 5.0 if detailed else 12.0
        xs = np.unique(np.r_[joints, np.linspace(0, deck.length, int(np.ceil(deck.length / step)) + 1)])
        rows = [deck.at(x) for x in xs]
        normals = np.array([row[2] for row in rows])
        axis = np.array([np.r_[c[:2], min(s[2], n[2]) - depth] for c, _, _, s, n in rows])
        for offset in GIRDER_OFFSETS:
            points = axis + normals * offset
            if detailed:
                _strip(acc, layer, GIRDER, points - UP * 0.05, normals, 0.64, 0.05)
                _strip(acc, layer, GIRDER, points - UP * (GIRDER_DEPTH / 2), normals, 0.16, GIRDER_DEPTH / 2 - 0.08)
                _strip(acc, layer, GIRDER, points - UP * (GIRDER_DEPTH - 0.07), normals, 0.76, 0.07)
            else:
                _strip(acc, layer, GIRDER, points - UP * GIRDER_DEPTH / 2, normals, 0.64, GIRDER_DEPTH / 2)
        if detailed:
            _strip(acc, layer, "steel_galv", axis - normals * 3.8 - UP * 0.18, normals, 0.20, 0.10)
            for x in (joints[:-1] + joints[1:]) / 2:
                c, t, n, s, e = deck.at(x)
                z = min(s[2], e[2]) - depth - 0.59
                _level_box(acc, layer, GIRDER, c, t, n, 0.12, 2.89, z - 0.22, z + 0.22)


def _railings(acc, deck):
    # WORKING_VALUE: three horizontal rails above a flanged post and a simplified distant profile.
    for layer in LAYERS:
        detailed = layer == "buildings"
        step = 4.0 if detailed else 12.0
        rows = [deck.at(x) for x in np.linspace(0, deck.length, int(np.ceil(deck.length / step)) + 1)]
        for side, index in ((1, 3), (-1, 4)):
            normals = np.array([row[2] for row in rows])
            points = np.array([row[index] + row[2] * side * 0.13 for row in rows])
            rails = ((1.10, 0.072), (0.72, 0.044), (0.38, 0.044)) if detailed else ((1.10, 0.072), (0.52, 0.060))
            for height, width in rails:
                _strip(acc, layer, RAIL, points + UP * height, normals, width, width / 2)
            spacing = 2.35 if detailed else 6.0
            for x in np.linspace(0.06, deck.length - 0.06, int(np.ceil(deck.length / spacing)) + 1):
                row = deck.at(x)
                p = row[index] + row[2] * side * 0.13
                _member(acc, layer, RAIL, p - UP * 0.02, p + UP * 1.11, row[2], 0.054, 0.074)


def _joints(buf, deck, src):
    c = deck.chain
    for end in (0, deck.length):
        # Two abutment joints; span heads share the continuous deck. Follow the road crown.
        center = deck.start + deck.direction * np.clip(end, 0.66, deck.length - 0.66)
        ss = np.array([center - 0.07, center + 0.07])
        normals = c.line.frame(ss)[1]
        widths = c.hw_at(ss) + 0.24
        lat = widths[:, None] * np.array([-1.0, 0.0, 1.0])
        xy = c.line.point(ss)[:, None, :] + normals[:, None, :] * lat[:, :, None]
        z = c.crossfall_z(np.repeat(ss, 3), lat.ravel()).reshape(2, 3) + 0.016
        vertices = np.dstack((xy, z)).reshape(-1, 3)
        buf.add("markings", "steel_painted", vertices, vertices[:, :2], M.grid_tris(2, 3), src=src + ":joint")


def apply(w, targets, report, zground, log=lambda *args: None):
    for c in w.net.chains:
        if c.id not in targets:
            continue
        override, ends = targets[c.id]
        deck = Deck(c, ends)
        depth = float(M.bridge_style(c)["deck_depth_m"])
        spans = np.asarray(override["spans_m"], float)
        joints = np.r_[0.0, np.cumsum(spans) / spans.sum() * deck.length]
        joints[-1] = deck.length
        removed = sum(len(p.T) for p in w.buf.parts if p.src == c.id + ":parapet")
        w.buf.parts[:] = [p for p in w.buf.parts if p.src != c.id + ":parapet"]
        src = f"beam:{override['id']}"
        acc = BM.Acc()
        _superstructure(acc, deck, joints, depth)
        _railings(acc, deck)
        supports = _supports(acc, w.buf, deck, joints, depth, zground, src)
        _joints(w.buf, deck, src)
        acc.flush(w.buf, src)
        tris = {layer: sum(len(p.T) for p in w.buf.parts if p.src.startswith(src) and p.layer == layer)
                for layer in (*LAYERS, "markings", "collision")}
        w.net.overrides_applied.append({"id": override["id"], "targets": [f"w{x}" for x in override["target"]["osm_way"]]})
        w.bridges.append({"chain": c.id, "span_m": round(deck.length, 2), "piers": len(supports) - 2,
                          "confidence": "medium", "note": f"beam_bridge override {override['id']}"})
        row = {"id": override["id"], "status": "applied", "chain": c.id, "run_m": round(deck.length, 2),
               "span_m": np.diff(joints).round(2).tolist(), "supports": supports, "tris": tris,
               "generic_parapet_tris_removed": removed}
        report.append(row)
        log("beam bridge", override["id"], row)
