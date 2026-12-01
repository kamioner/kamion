"""Distant through-truss bridges from authored deck axes, independent of track-bed generation."""

import numpy as np

from . import buildings_mesh as BM
from .beam_bridge import LAYERS, UP, _level_box
from .truss_bridge import _member

KIND = "rail_bridge_silhouette"


def _span(acc, span, origin, panels, height, zground):
    a, b = np.column_stack((np.asarray(span["ends_en"]) - origin, span["deck_z_m"]))
    axis = b - a
    along = np.r_[axis[:2] / np.linalg.norm(axis[:2]), 0.0]
    side = np.cross(UP, along)
    half_width = span["width_m"] / 2
    steel = span["steel"]
    # Member sections and pier recesses are WORKING_VALUE from the Commons views.
    for lod, layer in enumerate(LAYERS):
        detailed = lod == 0
        count = panels if detailed else panels // 2
        nodes = np.linspace(a, b, count + 1)
        acc.box(layer, "steel_painted_grey", (a + b) / 2 - UP * 0.30,
                axis / 2, side * half_width, UP * 0.29)
        for p in (a, b):
            bottom = min(zground(*p[:2]) - 0.5, p[2] - 1.0)
            _level_box(acc, layer, "truss_concrete", p, along, side,
                       1.12, half_width + 0.25, bottom, p[2] - 0.36)
        for sign in (-1, 1):
            lower = nodes + sign * (half_width - 0.26) * side
            upper = lower + UP * height
            for chord, depth in ((lower, 0.64), (upper, 0.44)):
                _member(acc, layer, steel, chord[0], chord[-1], side, 0.48, depth, skip=())
            for lo, hi in zip(lower, upper):
                _member(acc, layer, steel, lo, hi, side, 0.28, 0.30)
            for i in range(count):
                _member(acc, layer, steel, lower[i], upper[i + 1], side, 0.21, 0.23)
                _member(acc, layer, steel, upper[i], lower[i + 1], side, 0.21, 0.23)
                if detailed:
                    mid = (lower[i] + lower[i + 1]) / 2
                    _member(acc, layer, steel, mid, mid + UP * height, side, 0.14, 0.16)
        roof = nodes + UP * height
        edge = side * (half_width - 0.26)
        for p in roof:
            _member(acc, layer, steel, p - edge, p + edge, along, 0.25, 0.28)
        if detailed:
            for p, q in zip(roof[:-1], roof[1:]):
                _member(acc, layer, steel, p - edge, q + edge, UP, 0.16, 0.19)
                _member(acc, layer, steel, p + edge, q - edge, UP, 0.16, 0.19)
    return round(float(np.linalg.norm(axis[:2])), 2)


def apply(w, overrides, zground):
    report = []
    for override in overrides:
        if override.get("kind") != KIND:
            continue
        src = f"rail_bridge:{override['id']}"
        spans = []
        for span in override["spans"]:
            acc = BM.Acc()
            way = f"w{span['osm_way']}"
            length = _span(acc, span, w.origin, override["panels"], override["height_m"], zground)
            start = len(w.buf.parts)
            acc.flush(w.buf, f"{src}:{way}")
            tris = {layer: sum(len(p.T) for p in w.buf.parts[start:] if p.layer == layer) for layer in LAYERS}
            spans.append({"osm_way": way, "length_m": length, "tris": tris})
        w.net.overrides_applied.append({"id": override["id"], "targets": [s["osm_way"] for s in spans]})
        report.append({"id": override["id"], "status": "applied", "spans": spans})
    return report
