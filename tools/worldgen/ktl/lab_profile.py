"""Offline KTL1 laboratory variant. KTLQ adds a profile byte per edge and one cover byte per NMT sample.

Keep the camera tail, centre elevations and object records byte-identical.
Only the visual grid gets the ditch depression. Never use for wheel contact.
"""
import argparse
import json
from pathlib import Path
import struct

import numpy as np
from scipy.spatial import cKDTree
from scipy.ndimage import distance_transform_edt, gaussian_filter
from shapely.ops import polygonize
from shapely import LineString, Polygon, set_precision, union_all
from collections import Counter, defaultdict
from PIL import Image, ImageDraw


def ground_mask(graph, sources, *, subdivisions=1024):
    """One byte per 2 m node. Top two bits are cover, low six road clearance."""
    if graph["bbox"] != sources["bbox"]:
        raise ValueError("ground envelope mismatch")
    west, _, _, north = graph["bbox"]

    def pixels(coords):
        scale = subdivisions / 2048
        return [(round((x-west)*scale), round((north-y)*scale)) for x, y in coords]

    cover = Image.new("L", (subdivisions+1, subdivisions+1))
    for layer, kind, code in (("OT_PTTR_A", "roślinność trawiasta", 1),
                              ("OT_PTTR_A", "uprawa na gruntach ornych", 2),
                              ("OT_PTLZ_A", None, 3)):
        mask = Image.new("L", cover.size)
        draw = ImageDraw.Draw(mask)
        for feature in sources["bdot10k"].get(layer, []):
            if kind and feature["props"].get("rodzaj") != kind:
                continue
            geom = feature["geometry"]
            polygons = geom["coordinates"] if geom["type"] == "MultiPolygon" else [geom["coordinates"]]
            for outer, *holes in polygons:
                draw.polygon(pixels(outer), 255)
                for hole in holes:
                    draw.polygon(pixels(hole), 0)
        cover.paste(code, (0, 0, *cover.size), mask)

    if subdivisions != 1024:
        return cover
    roads = Image.new("L", cover.size, 1)
    draw = ImageDraw.Draw(roads)
    for edge in graph["edges"]:
        draw.line(pixels(edge["geometry"]), 0)
    # WORKING_VALUE: KTL1 two-lane half width, shader reaches full grass at 20 m.
    clearance = np.clip((distance_transform_edt(roads)*2 - 3.2)/20, 0, 1)
    return ((np.asarray(cover) << 6) | np.rint(63*clearance).astype(np.uint8)).tobytes()


def filtered_mask(cover, sigma):
    # KTLR WORKING_VALUE: 4 bits clearance, 15 meadow-to-crop levels + forest.
    # Filter before decimation on the entire tile, never on individual patches.
    kind = cover >> 6
    blue = gaussian_filter(np.choose(kind, [5.5, 0., 14., 5.5]), sigma)
    value = np.where(kind == 3, 15, np.rint(blue)).astype(np.uint8)
    return (value << 4) | np.rint((cover & 63) * (15 / 63)).astype(np.uint8)


def pack_junctions(arms):
    data = bytearray(struct.pack("<H", len(arms)))
    for node, strips in sorted(arms.items()):
        surface = union_all([set_precision(p, 1) for p, _ in strips], grid_size=1)
        # WORKING_VALUE: soften only re-entrant corners between the approaches.
        surface = set_precision(set_precision(surface, 0).buffer(320,quad_segs=5).buffer(-320,quad_segs=5).simplify(2),1)
        if surface.geom_type != "Polygon" or not surface.is_valid:
            raise ValueError(f"disconnected junction {node}")
        # Preserve the cut station heights. Interpolate new union vertices on
        # the nearest strip boundary, with stable input order at ties.
        rings = [surface.exterior, *surface.interiors]
        data.extend(struct.pack("<H", len(rings)))
        for ring in rings:
            data.extend(struct.pack("<H", len(ring.coords)-1))
            for x, z in list(ring.coords)[:-1]:
                def height(strip):
                    _, (a, b) = strip
                    delta = b[:2]-a[:2]
                    t = np.clip(np.dot([x,z]-a[:2], delta)/np.dot(delta, delta), 0, 1)
                    return np.linalg.norm([x,z]-a[:2]-t*delta), round(a[2]+t*(b[2]-a[2]))
                y = min(map(height, strips))[1]
                data.extend(struct.pack("<iiH", int(x), int(z), y))
    return data


def traffic_islands(lines, stations):
    # WORKING_VALUE: only compact enclosed links in the road graph. A raised
    # edge around the grass, without adding asphalt or changing wheel contact.
    rings = []
    tree = cKDTree(stations[:, :2])
    for loop in polygonize(lines):
        if loop.area > 1500:
            continue
        shape = loop.buffer(-5.4).buffer(1.0, quad_segs=3).simplify(.08)
        if shape.geom_type != "Polygon" or shape.area < 5 or shape.interiors:
            continue
        inside = shape.buffer(-.16, join_style="mitre")
        if inside.is_empty or inside.geom_type != "Polygon":
            continue
        ring = set_precision(shape.difference(inside), .01)
        if ring.geom_type != "Polygon" or len(ring.interiors) != 1:
            continue
        data = bytearray(struct.pack("<H", 2))
        for boundary in (ring.exterior, *ring.interiors):
            coords = np.array(boundary.coords)[:-1]
            distance, idx = tree.query(coords, k=4)
            weights = 1 / np.maximum(distance, .01)
            heights = (stations[idx, 2]*weights).sum(axis=1)/weights.sum(axis=1)
            data.extend(struct.pack("<H", len(coords)))
            for (x, z), h in zip(coords, heights):
                data.extend(struct.pack("<iiH", round(x*100), round(z*100), round(h)+6))
        rings.append(data)
        print(f"island_area_m2={shape.area:.2f} center={shape.centroid}")
    return struct.pack("<H", len(rings)) + b"".join(rings)


def parcel_texture(graph, sources):
    # Rasterise BDOT directly at 4x resolution. Centre the low-pass kernel
    # on each output node, including both tile endpoints. R8, south first.
    cover = ground_mask(graph, sources, subdivisions=896*4)
    blue = cover.point([100, 0, 255, 100] + [0]*252)
    filtered = gaussian_filter(np.asarray(blue, dtype=np.float32), 3)  # WORKING_VALUE
    return np.rint(filtered[::-4, ::4]).astype(np.uint8).tobytes()

def _encode_trimmed_point(xy_m, z_cm):
    return np.column_stack((
        np.rint(xy_m[:, 0] * 25).astype("<u2"),
        np.rint(xy_m[:, 1] * 25).astype("<u2"),
        np.rint(np.clip(z_cm, 0, 65535)).astype("<u2"),
    ))


def upgrade(source, graph, sources, detailed=False, inlets=False):
    if inlets:
        detailed = True
    edges = sorted(graph["edges"], key=lambda e: e["id"])
    if source[:8] != struct.pack("<4sI", b"KTL1", len(edges)):
        raise ValueError("expected matching KTL1 graph")
    out = bytearray(b"KTLQ" + source[4:8])
    degree = Counter(e[k] for e in edges for k in ("from", "to"))
    arms = defaultdict(list)
    roads = []
    lines = []
    spans = {}
    phases = []
    markings = []
    if inlets:
        out[3] = ord("S")
    elif detailed:
        out[3] = ord("R")
    offset = 8
    west, south, east, north = graph["bbox"]
    stations = []
    inlet_res = None
    inlet_mod = None
    edge_records = {}
    if inlets:
        import sys as _sys
        _wg = str(Path(__file__).resolve().parent.parent)
        if _wg not in _sys.path:
            _sys.path.insert(0, _wg)
        import inlets as inlet_mod  # noqa: PLC0415
        edge_pts_cm = {}
        widths_cm = {}
        scan = 8
        for edge in edges:
            _, _, base_w, count = struct.unpack_from("<4H", source, scan)
            pts = np.frombuffer(source, "<u2", count * 3, scan + 8).reshape(-1, 3)
            xy = pts[:, :2] * .04
            path = np.asarray(edge["geometry"]) - [west, south]
            if not np.allclose(xy[[0, -1]], path[[0, -1]], atol=.021, rtol=0):
                raise ValueError(f"edge mismatch {edge['id']}")
            eid = edge["id"]
            cm = pts.astype(float) * [4, 4, 1]
            # Flatten compact paved connectors before computing junctions so elevations match.
            attrs = {k: v.get("v") for k, v in edge["attrs"].items()}
            paved = attrs.get("surface") in ("asphalt", "paving_stones", "concrete")
            w_cm = inlet_mod.resolve_width_cm(edge)
            if (attrs.get("highway") in ("secondary", "tertiary") and paved and w_cm >= 500
                    and degree[edge["from"]] >= 3 and degree[edge["to"]] >= 3):
                chain = np.r_[0., np.linalg.norm(np.diff(xy, axis=0), axis=1).cumsum()]
                if 0 < chain[-1] < 30:
                    cm = cm.copy()
                    cm[:, 2] = np.rint(np.interp(chain, [0, chain[-1]], cm[[0, -1], 2]))
                    edge_records[eid] = True
            edge_pts_cm[eid] = cm
            widths_cm[eid] = w_cm
            scan += 8 + 6 * count
        inlet_res = inlet_mod.build_inlets(edges, edge_pts_cm, widths_cm, degree)
        print(f"inlet_stats={inlet_res['stats']}")
    for edge in edges:
        _, _, width, count = struct.unpack_from("<4H", source, offset)
        end = offset + 8 + 6 * count
        points = np.frombuffer(source, "<u2", count * 3, offset + 8).reshape(-1, 3)
        xy = points[:, :2] * .04
        path = np.asarray(edge["geometry"]) - [west, south]
        if not np.allclose(xy[[0, -1]], path[[0, -1]], atol=.021, rtol=0):
            raise ValueError(f"edge mismatch {edge['id']}")
        attrs = {k: v.get("v") for k, v in edge["attrs"].items()}
        if inlets:
            eid = edge["id"]
            width_cm = widths_cm[eid]
            rural = (attrs.get("highway") == "primary" and attrs.get("surface") == "asphalt"
                     and width_cm >= 500 and attrs.get("bridge") in (None, "no")
                     and attrs.get("tunnel") in (None, "no"))
            paved = attrs.get("surface") in ("asphalt", "paving_stones", "concrete")
            profile = 1 if rural else 2 if paved else 3
            if attrs.get("highway") in ("secondary", "tertiary") and paved and width_cm >= 500:
                profile |= 16
            cm_full = edge_pts_cm[eid]
            if edge_records.get(eid):
                profile |= 64
            xy_full = cm_full[:, :2] * 0.01
            z_full = cm_full[:, 2]
            cum = np.r_[0., np.linalg.norm(np.diff(xy_full, axis=0), axis=1).cumsum()]
            d0, d1 = inlet_res["trims"][eid]
            if d0 > 0:
                profile |= 4
            if d1 > 0:
                profile |= 8
            trim_xy, trim_z, lo_s, hi_s = inlet_mod._trim_edge_points(xy_full, z_full, cum, d0, d1)
            trim_pts = _encode_trimmed_point(trim_xy, trim_z)
            roads.append(np.column_stack((xy_full, z_full)))
            lines.append(LineString(xy_full))
            out.append(profile)
            if rural:
                lengths = np.linalg.norm(np.diff(cm_full, axis=0), axis=1)
                if edge["to"] in spans:
                    raise ValueError("ambiguous primary predecessor")
                spans[edge["to"]] = (edge["from"], lengths.sum())
                # Record start/end distances (in cm) of the trimmed span for continuous phase & markings.
                phases.append((len(out), edge["from"], cm_full, lengths, lo_s * 100.0, hi_s * 100.0))
                out.extend(bytes(2))
            # Write graph-resolved width_cm instead of base.ktl's hardcoded 320 * lanes!
            out.extend(source[offset:offset+4])
            out.extend(struct.pack("<HH", width_cm, len(trim_pts)))
            out.extend(trim_pts.tobytes())
        elif detailed:
            rural = (attrs.get("highway") == "primary" and attrs.get("surface") == "asphalt"
                     and width == 640 and attrs.get("bridge") in (None, "no")
                     and attrs.get("tunnel") in (None, "no"))
            paved = attrs.get("surface") in ("asphalt", "paving_stones", "concrete")
            profile = 1 if rural else 2 if paved else 3
            if attrs.get("highway") in ("secondary", "tertiary") and paved and width == 640:
                profile |= 16
            # KTL1 follows bare NMT, including drainage cuts across short links.
            # WORKING_VALUE: use the endpoint grade for compact paved connectors.
            if profile & 16 and degree[edge["from"]]>=3 and degree[edge["to"]]>=3:
                chain = np.r_[0., np.linalg.norm(np.diff(xy, axis=0), axis=1).cumsum()]
                if 0 < chain[-1] < 30:
                    points = points.copy()
                    points[:, 2] = np.rint(np.interp(chain,[0,chain[-1]],points[[0,-1],2]))
                    profile |= 64
            roads.append(np.column_stack((xy,points[:, 2])))
            lines.append(LineString(xy))
            lo, hi = 0, count
            cm = points.astype(float) * [4, 4, 1]
            trim = 3 if count >= 10 else 1
            if trim == 3:
                profile |= 32
            for k, i, j, flag in (("from", 0, trim, 4), ("to", -1, -1-trim, 8)):
                if degree[edge[k]] < 3 or count < 4:
                    continue
                a, b = cm[i], cm[j]
                dx, dz = b[:2]-a[:2]
                if not (dx or dz):
                    continue
                normal = np.array([dz, -dx])*width/(2*np.hypot(dx, dz))
                # Match the first remaining segment at the cut, including bends.
                dx2, dz2 = cm[j+(1 if i==0 else -1), :2]-b[:2]
                cut = normal if not (dx2 or dz2) else np.array([dz2, -dx2])*width/(2*np.hypot(dx2, dz2))
                poly = Polygon([a[:2]-normal, b[:2]-cut, b[:2]+cut, a[:2]+normal])
                arms[edge[k]].append((poly, (a, b)))
                profile |= flag
                if i == 0:
                    lo += trim
                else:
                    hi -= trim
            out.append(profile)
            if rural:
                # The Knyszyn-w primary chain has consistent directed edges.
                lengths = np.linalg.norm(np.diff(cm, axis=0), axis=1)
                if edge["to"] in spans:
                    raise ValueError("ambiguous primary predecessor")
                spans[edge["to"]] = (edge["from"], lengths.sum())
                phases.append((len(out), edge["from"], cm, lengths, lo, hi))
                out.extend(bytes(2))
            out.extend(source[offset:offset+6])
            out.extend(struct.pack("<H", hi-lo))
            out.extend(points[lo:hi].tobytes())
        else:
            rural = (attrs.get("highway") == "primary" and attrs.get("surface") == "asphalt"
                     and width == 640 and attrs.get("bridge") in (None, "no")
                     and attrs.get("tunnel") in (None, "no"))
            out.append(int(rural))
            out.extend(source[offset:end])
        offset = end
        if rural:
            stations.append(xy)

    # WORKING_VALUE: shallow visual ditch in the 2 m NMT grid. Taper around
    # junctions and borders, preserve the original samples outside the verge.
    tree = cKDTree(np.concatenate(stations)) if stations else None
    ends = cKDTree(np.concatenate([s[[0, -1]] for s in stations])) if stations else None
    changed = 0
    cover = np.frombuffer(ground_mask(graph, sources), np.uint8).reshape(1025, 1025)
    if detailed:
        for pos, node, cm, lengths, lo, hi in phases:
            distance = 0
            seen = set()
            while node in spans:
                if node in seen:
                    raise ValueError("cyclic primary chain")
                seen.add(node)
                node, length = spans[node]
                distance += length
            if inlets:
                lo_cm, hi_cm = lo, hi
                struct.pack_into("<H", out, pos, round(distance + lo_cm) % 1200)
                seg_start = 0.0
                for i, length in enumerate(lengths):
                    seg_end = seg_start + length
                    if length > 0 and (seg_start < lo_cm or seg_end > hi_cm):
                        a, b = cm[i], cm[i + 1]
                        dx, dz = b[:2] - a[:2]
                        side = np.array([dz, -dx, 0]) * 6 / length
                        for start in range(int((distance + seg_start) // 1200) * 1200,
                                           int(distance + seg_end) + 1, 1200):
                            u = max(0.0, (start - (distance + seg_start)) / length)
                            v = min(1.0, (start + 400 - (distance + seg_start)) / length)
                            # Keep dashes strictly inside the trimmed junction end!
                            if seg_start < lo_cm:
                                v = min(v, max(0.0, (lo_cm - seg_start) / length))
                            elif seg_end > hi_cm:
                                u = max(u, min(1.0, (hi_cm - seg_start) / length))
                            if (v - u) * length < 3:
                                continue
                            x, y = a + u * (b - a), a + v * (b - a)
                            ring = bytearray(struct.pack("<HH", 1, 4))
                            for e, n, h in (x - side, y - side, y + side, x + side):
                                ring.extend(struct.pack("<iiH", round(e), round(n), round(h) + 3))
                            markings.append(ring)
                    seg_start = seg_end
            else:
                struct.pack_into("<H", out, pos, round(distance+sum(lengths[:lo])) % 1200)
                for i, length in enumerate(lengths):
                    if (i<lo or i>=hi-1) and length>0:
                        a, b = cm[i], cm[i+1]
                        dx, dz = b[:2]-a[:2]
                        side = np.array([dz,-dx,0])*6/length
                        # Continue only the centre dashes across through junctions.
                        for start in range(int(distance//1200)*1200, int(distance+length)+1, 1200):
                            u = max(0, (start-distance)/length)
                            v = min(1, (start+400-distance)/length)
                            if (v-u)*length < 3:
                                continue
                            x, y = a+u*(b-a), a+v*(b-a)
                            ring = bytearray(struct.pack("<HH",1,4))
                            for e, n, h in (x-side,y-side,y+side,x+side):
                                ring.extend(struct.pack("<iiH",round(e),round(n),round(h)+3))
                            markings.append(ring)
                    distance += length
        all_stations = np.concatenate(roads)
        if inlets:
            contours = inlet_mod.pack_contours(inlet_res["junctions"])
            out.extend(contours)
            # Compute island curbs cleanly from enclosed loops minus paved roads/junctions.
            paved_polys = list(inlet_res["junction_polys_m"])
            for edge in edges:
                eid = edge["id"]
                if not inlet_mod.is_paved(edge):
                    continue
                cm_full = edge_pts_cm[eid]
                xy_full = cm_full[:, :2] * 0.01
                cum = np.r_[0., np.linalg.norm(np.diff(xy_full, axis=0), axis=1).cumsum()]
                d0, d1 = inlet_res["trims"][eid]
                txy, _, _, _ = inlet_mod._trim_edge_points(xy_full, cm_full[:, 2], cum, d0, d1)
                if len(txy) >= 2:
                    paved_polys.append(LineString(txy).buffer(widths_cm[eid] / 200.0, cap_style="flat", join_style="mitre"))
            paved_union = union_all(paved_polys) if paved_polys else None
            island_blob, _ = inlet_mod.build_island_curbs(lines, all_stations, paved_union=paved_union)
            out.extend(island_blob)
            # Skip inlet curbs lying inside a compact island loop so they never overlap the island curb.
            island_loops = [loop for loop in polygonize(lines) if loop.area <= 1500]
            filtered_curbs = []
            for coords, heights in inlet_res["curbs"]:
                c_poly = Polygon([(x * 0.01, y * 0.01) for x, y in coords])
                if any(loop.contains(c_poly.centroid) for loop in island_loops):
                    continue
                filtered_curbs.append((coords, heights))
            curb_blob = inlet_mod.pack_curbs(filtered_curbs)
            out.extend(curb_blob)
            print(f"inlet_curbs={len(filtered_curbs)} curb_bytes={len(curb_blob)}")
            # Sample junction polygon interiors too so terrain never pokes through curved inlets.
            extra_pts = []
            for nid, _, rings in inlet_res["junctions"]:
                rc, rz = rings[0]
                for (ex, ey), hz in zip(rc, rz):
                    extra_pts.append([ex * 0.01, ey * 0.01, float(hz)])
            road_tree = cKDTree(np.vstack((all_stations[:, :2], np.asarray(extra_pts)[:, :2])) if extra_pts else all_stations[:, :2])
            all_road_z = np.concatenate((all_stations[:, 2], np.asarray(extra_pts)[:, 2])) if extra_pts else all_stations[:, 2]
        else:
            contours = pack_junctions(arms)
            out.extend(contours)
            road_tree = cKDTree(all_stations[:, :2])
            all_road_z = all_stations[:, 2]
            out.extend(traffic_islands(lines, all_stations))
        out.extend(struct.pack("<H", len(markings)))
        out.extend(b"".join(markings))
        texture = parcel_texture(graph, sources)
        out.extend(struct.pack("<I", len(texture)))
        out.extend(texture)
        print(f"parcel_bytes={len(texture)}")
        print(f"junctions={len(inlet_res['junctions']) if inlets else len(arms)} contour_bytes={len(contours)}")
        fine, coarse = filtered_mask(cover, 1), filtered_mask(cover, 2)
        coarse[::32, :] = fine[::32, :]
        coarse[:, ::32] = fine[:, ::32]
    masks = bytearray()
    for patch in range(1024):
        step = source[offset]
        if step not in (2, 8):
            raise ValueError("bad NMT spacing")
        size = (64 // step + 1)**2
        row, col = divmod(patch, 32)
        if detailed:
            cover = fine if step == 2 else coarse
        masks.extend(cover[row*32:row*32+33:step//2, col*32:col*32+33:step//2].tobytes())
        heights = np.frombuffer(source, "<u2", size, offset + 1)
        if tree and step == 2:
            y, x = np.mgrid[0:65:step, 0:65:step].reshape(2, -1)
            xy = np.column_stack((64 * (patch % 32) + x, 2048 - 64 * (patch // 32) - y))
            if detailed:
                # KTLR builds the continuous rural ditch ribbon from the road
                # profile in runtime (no 2 m grid ditch aliasing). Keep only
                # cross-slope carriageway clearance where terrain rises above
                # the road edge, preserving the original tile seams.
                dist, near = road_tree.query(xy)
                above = heights.astype(float)-all_road_z[near]+12
                fade_road = np.clip((7-dist)/2, 0, 1)
                fade_road *= np.clip(np.minimum(xy, 2048-xy).min(axis=1)/8, 0, 1)
                depth = np.rint(np.clip(above,0,48)*fade_road)
            else:
                distance = tree.query(xy)[0]
                fade = np.clip((ends.query(xy)[0] - 12) / 8, 0, 1)
                fade *= np.clip(np.minimum(xy, 2048 - xy).min(axis=1) / 8, 0, 1)
                depth = np.rint(48 * fade * np.clip(1 - abs(distance - 6) / 2, 0, 1))
            changed += np.count_nonzero(depth)
            heights = np.maximum(0, heights - depth).astype("<u2")
        out.append(step)
        out.extend(heights.tobytes())
        offset += 1 + 2 * size
    out.extend(masks)
    out.extend(source[offset:])
    return out, len(stations), changed


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("source", type=Path)
    parser.add_argument("graph", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--detailed", action="store_true")
    parser.add_argument("--inlets", action="store_true")
    args = parser.parse_args()
    sources = args.graph.parent / "generated/streetscape_sources.json"
    data, roads, samples = upgrade(args.source.read_bytes(), json.loads(args.graph.read_bytes()),
                                   json.loads(sources.read_bytes()), args.detailed, args.inlets)
    args.output.write_bytes(data)
    print(f"bytes={len(data)} rural={roads} lowered_samples_including_shared={samples}")
