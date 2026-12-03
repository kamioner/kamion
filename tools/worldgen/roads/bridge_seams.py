"""Shared cross-sections of OSM bridge edges cut by the tile grid (B-134)."""

import json
from dataclasses import dataclass

import numpy as np

from . import profile as P
from . import seam_taper as ST
from .network import Chain


@dataclass(frozen=True)
class Cut:
    chain: Chain
    end: int
    direction: int  # chain direction relative to the OSM edge


@dataclass(frozen=True)
class Section:
    xy: np.ndarray
    normal: np.ndarray
    hw: float
    z: float
    crossfall: float


def cuts(net):
    """Key by the unsplit graph edge and its cut point, independent of tile origin and piece index."""
    for c in net.chains:
        for i in c.meta.get("bridge_cuts", ()):
            node = c.node_a if i == 0 else c.node_b
            edge = net.sec_list[c.sec_idx[i]].edge_id.split("#", 1)[0]
            xy = tuple(np.round(net.nodes[node]["xy"] + net.origin, 3))
            yield (edge, xy), Cut(c, i, -1 if c.meta["rev"][i] else 1)


def pair_sections(a, origin_a, b, origin_b):
    """In-memory cross-section from two independently solved raw NMT profiles."""
    ca, ia, da = a.chain, a.end, a.direction
    cb, ib, db = b.chain, b.end, b.direction
    n = ca.line.n[ia] * da + cb.line.n[ib] * db
    n /= np.linalg.norm(n)
    xy = ((ca.line.p[ia] + origin_a) + (cb.line.p[ib] + origin_b)) / 2.0
    hw = float((ca.hw[ia] + cb.hw[ib]) / 2.0)
    # Keep the higher independently solved end so the common anchor never lowers either raw solution.
    z = float(max(ca.z[ia], cb.z[ib]))
    e = float((ca.e[ia] * da + cb.e[ib] * db) / 2.0)
    return (Section(xy - origin_a, n * da, hw, z, e * da),
            Section(xy - origin_b, n * db, hw, z, e * db))


def opposite(a, b):
    """True when the cut ends face in opposite directions along their original OSM edge."""
    return (a.end == b.end) == (a.direction != b.direction)


def plan_region(region_id, net, hf, ties):
    """Read neighbouring graphs and raw terrain once per matching tile. No generated road meshes are needed."""
    from . import pipeline

    own = dict(cuts(net))
    if not own:
        return {}
    pending = {}
    peers = {}
    for d in sorted(pipeline.REGIONS.iterdir()):
        if d.name == region_id or not all((d / f).is_file()
                                           for f in ("region.yaml", "roads.graph.json", "terrain.json")):
            continue
        x0, y0, x1, y1 = ST._bbox(pipeline.load_region(d.name))
        if not any(x0 <= x <= x1 and y0 <= y <= y1 and (x in (x0, x1) or y in (y0, y1))
                   for _, (x, y) in own):
            continue
        peer, _, _, _ = pipeline.build_network(d.name)
        pairs = [(key, cut) for key, cut in cuts(peer)
                 if key in own and opposite(own[key], cut)
                 and float(own[key].chain.line.n[own[key].end] @ cut.chain.line.n[cut.end])
                 * own[key].direction * cut.direction > 0]
        if not pairs:
            continue
        terrain = json.loads((d / "terrain.json").read_text(encoding="utf-8"))
        if not (pipeline.REPO / terrain["encoding"]["file"]).is_file():
            continue
        peers[d.name] = (peer, terrain)
        for key, cut in pairs:
            pending.setdefault(key, []).append((d.name, cut))
    matches = {key: items[0] for key, items in pending.items() if len(items) == 1}
    if not matches:
        return {}
    P.build_profiles(net, hf, ties)
    for name in sorted({name for name, _ in matches.values()}):
        peer, terrain = peers[name]
        P.build_profiles(peer, P.load_heightfield(terrain, pipeline.REPO, peer.origin),
                         pipeline.profile_ties(name))
    return {(own[key].chain.id, own[key].end):
            pair_sections(own[key], net.origin, cut, peers[name][0].origin)[0]
            for key, (name, cut) in matches.items()}


def apply_widths(net):
    for c in net.chains:
        for i in c.meta.get("bridge_cuts", ()):
            join = net.bridge_seams.get((c.id, i))
            if join is None:
                continue
            dist = np.abs(c.line.s - c.line.s[i])
            t = np.clip(dist / min(15.0, c.length / 2.0), 0.0, 1.0)
            c.hw += (join.hw - c.hw[i]) * (1.0 - t * t * (3.0 - 2.0 * t))
