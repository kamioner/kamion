"""Uncompressed KTL2 network section. Pass build_road_geometry(...)[0].net.

Header <4sI followed by canonical UTF-8 JSON metadata, then chain streams in
metadata order. Each stream starts with absolute E,N,U (<3H, 65535 escapes
to a following i32 per component), then signed byte deltas (-128 escapes
to i32). Units 4 cm, 4 cm, cm relative to SW and base_cm. Each point also
has <Hhh station increment in mm, curvature in 1/km, crossfall in 1/10000
(-32768 = crown). Positive lateral is chain left. Runs are [first sample, edge ID, half width mm, direction, bridge, L..., R...].
Side fields from verge onwards use mm. Spans are [chain, start mm, end mm,
reverse] in chain station order, before applying travel direction.
Arc = [edge index, from node, to node, reverse chain]. Turns reference arcs.
Restriction indices and flags retain KRTG semantics including via-way paths.
LZ4, CRC and section limits belong to the outer tile writer/reader.
"""
import json
import struct
from collections import defaultdict

import numpy as np

from navgraph import build_route_graph as nav
from roads import pipeline, standards

SIDE = ('kind', 'mat', 'walk', 'median', 'tight', 'verge', 'h', 'w', 'depth')


def _routing(region, net, restrictions):
    graph = nav.load_graph(region)
    closed = nav.load_closed_edges(region, graph)
    t = nav.build(graph, net.origin, restrictions, closed_edges=closed)
    active = {e['id'] for e in graph['edges']} - closed
    used = {e[k] for e in graph['edges'] if e['id'] in active for k in ('from', 'to')}
    # KRTG also keeps isolated nodes unless orphaned by a closure.
    orphan = {e[k] for e in graph['edges'] if e['id'] in closed for k in ('from', 'to')} - used
    ids = sorted(n['id'] for n in graph['nodes'] if n['id'] not in orphan)
    t['nodes'] = [[nid, boundary] for nid, (_, _, boundary) in zip(ids, t['nodes'], strict=True)]
    for edge in t['edges']:
        del edge['pts']  # use only final road axes
    return {k: t[k] for k in ('nodes', 'names', 'edges', 'restrictions', 'via_way_restrictions',
                              'unmapped_restrictions', 'closed_edges', 'skipped_edges')}


def _directions(t, spans):
    arcs = []
    outgoing = defaultdict(list)
    for i, edge in enumerate(t['edges']):
        a, b = edge['from'], edge['to']
        reverse = spans[edge['id']][-1]
        outgoing[a].append(len(arcs))
        arcs.append([i, a, b, reverse])
        if not edge['flags'] & nav.F_ONEWAY:
            outgoing[b].append(len(arcs))
            arcs.append([i, b, a, not reverse])

    banned, only = defaultdict(set), defaultdict(set)
    for f, v, dest, kind in t['restrictions']:
        (only if kind else banned)[f, v].add(dest)
    turns = []
    for i, (f, _, v, rev) in enumerate(arcs):
        for j in outgoing[v]:
            dest, _, _, back = arcs[j]
            reason = 'open'
            if dest in banned[f, v]:
                reason = 'no'
            elif only[f, v] and dest not in only[f, v]:
                reason = 'only'
            elif f == dest and rev != back:
                reason = 'u_turn'
            turns.append([i, j, reason])
    t.update(arcs=arcs, turns=turns)


def _runs(c, net):
    # Side dimensions and carriageway half width in mm, flags unscaled.
    columns = [c.sec_idx, np.rint(c.hw * 1000), c.dirn, c.bridge]
    for side in ('L', 'R'):
        for key in SIDE:
            values = c.side[side][key]
            columns.append(np.rint(values * 1000) if key in SIDE[5:] else values)
    data = np.column_stack(columns)
    if not np.isfinite(data).all():
        raise ValueError(f'nonfinite section in {c.id}')
    starts = np.flatnonzero(np.r_[True, np.any(data[1:] != data[:-1], axis=1)])
    return [[int(i), net.sec_list[int(c.sec_idx[i])].edge_id, *data[i, 1:].astype(int).tolist()]
            for i in starts]


def _points(c, offset, base_cm):
    xyz = np.column_stack(((c.line.p + offset) * 25, c.z * 100 - base_cm))
    if not np.isfinite(xyz).all():
        raise ValueError(f'nonfinite axis in {c.id}')
    xyz = np.rint(xyz).astype(np.int64)
    ds = np.diff(np.rint(c.line.s * 1000).astype(np.int64), prepend=0)
    out = bytearray()
    for i, row in enumerate(xyz):
        for value in (row - xyz[i - 1] if i else row):
            if i:
                out.extend(struct.pack('<b', value) if -128 < value < 128 else struct.pack('<bi', -128, value))
            else:
                out.extend(struct.pack('<H', value) if 0 <= value < 65535 else struct.pack('<Hi', 65535, value))
        slope = -32768 if np.isnan(c.e[i]) else round(c.e[i] * 10000)
        out.extend(struct.pack('<Hhh', ds[i], round(c.line.kappa[i] * 1000), slope))
    return out


def encode_network(net, region, base_cm, restrictions=None):
    """Return section bytes for a completed offline network, using the tile EVRF base."""
    if restrictions is None:
        path = pipeline.REGIONS / region / 'turn_restrictions.json'
        restrictions = json.loads(path.read_text(encoding='utf8'))['restrictions']
    if getattr(net, "region_id", region) != region:
        raise ValueError("network and tile region differ")
    t = _routing(region, net, restrictions)
    bbox = pipeline.load_region(region)['bbox']
    sw = np.array([bbox['xmin'], bbox['ymin']])
    spans = {}
    t.update(sw_cm=np.rint(sw * 100).astype(int).tolist(), base_cm=base_cm,
             crown=standards.CROSSFALL, side_fields=SIDE, chains=[], spans=spans,
             sections={eid: vars(s) for eid, s in net.sections.items()})
    body = bytearray()
    for index, c in enumerate(sorted(net.chains, key=lambda x: x.id)):
        scale = c.length / c.raw_spans[-1][1]
        for a, b, eid, reverse in c.raw_spans:
            if eid in spans:
                raise ValueError(f'duplicate span {eid}')
            spans[eid] = [index, round(a * scale * 1000), round(b * scale * 1000), bool(reverse)]
        t['chains'].append(dict(id=c.id, count=len(c.z), runs=_runs(c, net),
                                trims_mm=[round(c.t_a * 1000), round(c.t_b * 1000)]))
        body.extend(_points(c, net.origin - sw, base_cm))
    _directions(t, spans)
    meta = json.dumps(t, ensure_ascii=False, sort_keys=True, separators=(',', ':'),
                      allow_nan=False, default=lambda v: v.tolist()).encode()
    return struct.pack('<4sI', b'NET1', len(meta)) + meta + body


def decode_network(blob):
    """Reference decoder for offline comparisons. Points are E,N,U,s,kappa,e in SI."""
    magic, size = struct.unpack_from('<4sI', blob)
    pos = 8 + size
    if magic != b'NET1' or pos > len(blob):
        raise ValueError('invalid network header')
    t = json.loads(blob[8:pos])
    east, north = t['sw_cm']
    for chain in t['chains']:
        xyz = [0, 0, 0]
        station = 0
        points = chain['points'] = []
        for i in range(chain['count']):
            for axis in range(3):
                value, = struct.unpack_from('<b' if i else '<H', blob, pos)
                pos += 1 if i else 2
                if value == (-128 if i else 65535):
                    value, = struct.unpack_from('<i', blob, pos)
                    pos += 4
                xyz[axis] += value
            ds, curvature, slope = struct.unpack_from('<Hhh', blob, pos)
            pos += 6
            station += ds
            points.append([(east + 4 * xyz[0]) / 100, (north + 4 * xyz[1]) / 100,
                           (t['base_cm'] + xyz[2]) / 100, station / 1000, curvature / 1000,
                           None if slope == -32768 else slope / 10000])
    if pos != len(blob):
        raise ValueError('trailing network bytes')
    return t


def arc_axis(network, arc_index):
    """Decoded EPSG:2180 E,N and EVRF height along a directed arc, including both cuts."""
    edge, _, _, reverse = network['arcs'][arc_index]
    eid = network['edges'][edge]['id']
    chain, lo, hi, _ = network['spans'][eid]
    points = np.asarray(network['chains'][chain]['points'], dtype=float)
    s = points[:, 3]
    start, end = lo / 1000, hi / 1000
    cuts = np.column_stack([np.interp([start, end], s, col) for col in points[:, :3].T])
    axis = np.vstack((cuts[0], points[(s > start) & (s < end), :3], cuts[1]))
    return axis[::-1] if reverse else axis
