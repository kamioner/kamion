"""Distant through-truss bridges from authored deck axes, independent of track-bed generation."""

import numpy as np

from . import buildings_mesh as BM
from . import rail as RL
from .beam_bridge import LAYERS, UP, _level_box
from .truss_bridge import _member

KIND = "rail_bridge_silhouette"


def _track(acc, track, a, b, origin, side, zground):
    """Short visible continuation of the active track, using the surveyed deck ends."""
    layer = LAYERS[0]
    bed_top = 0.01  # WORKING_VALUE: sits above the existing deck skin (deck z - 0.01).
    rails = [a + UP * bed_top, b + UP * bed_top]
    wire_approaches = []
    for end, outer_en in zip((a, b), track["approach_ends_en"]):
        run = np.asarray(outer_en) - origin - end[:2]
        length = np.linalg.norm(run)
        direction = np.r_[run / length, 0.0]
        setback = track["mast_setback_m"]
        stations = np.unique(np.r_[0, 4, 8, 12, setback, length])
        points = end + stations[:, None] * direction
        # Bridge end ties into the embankment crown sampled along the OSM axis.
        points[:, 2] = [zground(*p[:2]) + RL.BED_LIFT for p in points]
        points[:2, 2] = np.interp(stations[:2], [0, 8], [end[2] + bed_top, points[2, 2]])
        half_crown = RL.SLEEPER_L / 2 + RL.BALLAST_SHOULDER
        top = points[:, None, :] + np.asarray([-half_crown, half_crown])[None, :, None] * side
        feet = top + np.asarray([-.45, .45])[None, :, None] * side
        for i, row in enumerate(feet):
            row[:, 2] = np.minimum([zground(*p[:2]) - 0.08 for p in row], top[i, :, 2] - 0.20)
        for i in range(len(points) - 1):
            south, north = top[i]
            ns, nn = top[i + 1]
            faces = [(north, south, ns, nn), (south, feet[i, 0], feet[i + 1, 0], ns),
                     (feet[i, 1], north, nn, feet[i + 1, 1])]
            for face in faces:
                # The two approach axes run in opposite directions.
                acc.quad(layer, "bed_stones", *(face if np.dot(direction, b - a) > 0 else face[::-1]))

        for sign in (-1, 1):
            offset = sign * (track["gauge_m"] + RL.RAIL_HEAD_W) / 2 * side + UP * RL.RAIL_H / 2
            for start, finish in zip(points[:-1], points[1:]):
                _member(acc, layer, "steel_painted_grey", start + offset, finish + offset, side,
                        RL.RAIL_HEAD_W, RL.RAIL_H, skip=())

        at_mast = points[np.searchsorted(stations, setback)]
        pole = at_mast + track["mast_lateral_m"] * side
        ground = zground(*pole[:2])
        contact = at_mast + UP * (RL.RAIL_H + track["contact_height_m"])
        head = pole.copy()
        head[2] = contact[2] + 0.82
        _level_box(acc, layer, "truss_concrete", pole, direction, side, .27, .27,
                   ground - .16, ground + .24)
        _level_box(acc, layer, "steel_painted_grey", pole, direction, side, .105, .105,
                   ground + .22, head[2])
        _member(acc, layer, "steel_painted_grey", head, contact + UP * .22, direction, .07, .07)
        _member(acc, layer, "steel_painted_grey", contact + UP * .22, contact, direction, .04, .04)
        wire_approaches.append(points[stations <= setback] + UP * (RL.RAIL_H + track["contact_height_m"]))

    for sign in (-1, 1):
        offset = sign * (track["gauge_m"] + RL.RAIL_HEAD_W) / 2 * side + UP * RL.RAIL_H / 2
        _member(acc, layer, "steel_painted_grey", rails[0] + offset, rails[1] + offset, side,
                RL.RAIL_HEAD_W, RL.RAIL_H, skip=())
    # Follow the same profile at the portals as over the span.
    wire = np.concatenate((wire_approaches[0][::-1], wire_approaches[1]))
    for start, finish in zip(wire[:-1], wire[1:]):
        _member(acc, layer, "steel_painted_grey", start, finish, side, .024, .024)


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
            if "track" in span:
                a, b = np.column_stack((np.asarray(span["ends_en"]) - w.origin, span["deck_z_m"]))
                side = np.cross(UP, (b - a) / np.linalg.norm((b - a)[:2]))
                track = BM.Acc()
                _track(track, span["track"], a, b, w.origin, side, zground)
                track.flush(w.buf, f"{src}:{way}:track")
            tris = {layer: sum(len(p.T) for p in w.buf.parts[start:] if p.layer == layer) for layer in LAYERS}
            spans.append({"osm_way": way, "length_m": length, "tris": tris})
        w.net.overrides_applied.append({"id": override["id"], "targets": [s["osm_way"] for s in spans]})
        report.append({"id": override["id"], "status": "applied", "spans": spans})
    return report
