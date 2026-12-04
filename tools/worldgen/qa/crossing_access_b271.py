"""Read-only inventory of OSM P-10 approaches in the pre-export road meshes."""
from collections import Counter
import csv
import json
from pathlib import Path
import sys

import numpy as np
import shapely

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from roads import markings, pipeline, standards
from roads.surface_safety import carriageway, island
from streetscape import cycleways, pavements, plots, stage
from terrain_mesh import conform


REGIONS = ("bialystok-industrial-c", "bialystok-dojlidy")
REACH_M = 4.0  # WORKING_VALUE: survey beyond the zebra edge, with the full section retained as evidence
Z_BAND_M = 0.5  # WORKING_VALUE: restrict the section to the level of the paint
KERB_JOIN_M = 0.05  # WORKING_VALUE: cross-section match between the kerb face and the road edge
EPS = 1e-7


class Sections:
    """Slice the 3D triangles, including vertical kerb faces invisible to a plan raycast."""

    def __init__(self, labelled_parts):
        triangles = []
        self.labels = []
        for label, part in labelled_parts:
            if len(part.T):
                triangles.append(part.V[part.T])
                self.labels.extend([(label, part.src)] * len(part.T))
        self.xyz = np.concatenate(triangles) if triangles else np.empty((0, 3, 3))
        lo, hi = self.xyz[:, :, :2].min(axis=1), self.xyz[:, :, :2].max(axis=1)
        self.tree = shapely.STRtree(shapely.box(*lo.T, *hi.T))

    def cut(self, center, normal, radius):
        out = []
        tangent = np.array([normal[1], -normal[0]])
        ray = shapely.LineString([center - radius * normal, center + radius * normal])
        for idx in self.tree.query(ray):
            tri = self.xyz[idx]
            xy = tri[:, :2] - center
            d = xy @ tangent
            if (d > EPS).all() or (d < -EPS).all() or (abs(d) <= EPS).all():
                continue
            xz = np.column_stack([xy @ normal, tri[:, 2]])
            pts = list(xz[abs(d) <= EPS])
            for i, j in ((0, 1), (1, 2), (2, 0)):
                if d[i] * d[j] < -EPS**2 and abs(d[i]) > EPS and abs(d[j]) > EPS:
                    pts.append(xz[i] + (xz[j] - xz[i]) * d[i] / (d[i] - d[j]))
            if len(pts) == 2 and np.linalg.norm(pts[0] - pts[1]) > EPS:
                (x0, z0), (x1, z1) = sorted(p.tolist() for p in pts)
                if x0 <= radius and x1 >= -radius:
                    label, src = self.labels[idx]
                    out.append((label, src, x0, z0, x1, z1))
        return sorted(out, key=lambda row: (row[2], row[4], row[0], row[3]))


def surfaces(parts):
    for p in parts:
        if island(p):
            yield "island", p
        elif carriageway(p):
            yield "road", p
        elif p.layer in ("road", "bridge"):
            if p.mat == "curb_concrete":
                yield "kerb", p
            elif p.mat.startswith(("sidewalk_", "path_")):
                yield "walk", p


def approach(section, sign, edge, paint_z):
    # Work outward from the outside stripe. A face's own end points give the true mesh step.
    rows = [(label, src, x0, z0, x1, z1) if sign == 1 else (label, src, -x1, z1, -x0, z0)
            for label, src, x0, z0, x1, z1 in section]
    nearby = [r for r in rows if r[4] >= edge - EPS and r[2] <= edge + REACH_M
              and min(abs(r[3] - paint_z), abs(r[5] - paint_z)) <= Z_BAND_M]
    faces = []
    for label, src, x0, z0, x1, z1 in nearby:
        if label != "kerb":
            continue
        if abs(x1 - x0) <= EPS:
            z0, z1 = sorted((z0, z1))
        if z1 - z0 > max(x1 - x0, EPS):
            faces.append((label, src, x0, z0, x1, z1))
    walk = min((r for r in nearby if r[0] == "walk"), key=lambda r: r[2], default=None)
    # A triangulated vertical face can yield two touching intervals. Join those before measuring.
    if not faces:
        return {"result": "walk_without_measured_kerb" if walk else "no_measured_approach",
                "walk_z_m": None if walk is None else walk[3]}
    for _, src, x, low, _, high in sorted(faces, key=lambda r: (r[2], r[3])):
        # The bottom of the face must meet asphalt. This excludes the back of a sidewalk or another deck.
        if any(r[0] == "road" and abs(r[4] - x) <= KERB_JOIN_M and abs(r[5] - low) <= KERB_JOIN_M
               for r in nearby):
            for r in sorted(faces, key=lambda r: r[3]):
                if r[1] == src and abs(r[2] - x) <= EPS and r[3] <= high + EPS:
                    high = max(high, r[5])
            break
    else:
        return {"result": "kerb_without_measured_road_join",
                "walk_z_m": None if walk is None else walk[3]}
    step = high - low
    walk = min((r for r in nearby if r[0] == "walk" and r[2] >= x - EPS),
               key=lambda r: r[2], default=None)
    return {"result": "raised" if step > pavements.CROSSING_KERB_M + 0.005 else "lowered",
            "kerb_src": src, "gap_from_paint_m": x - edge, "offset_m": sign * x,
            "gutter_z_m": low, "kerb_top_z_m": high, "step_m": step,
            "walk_z_m": None if walk is None else walk[3], "walk_src": None if walk is None else walk[1],
            "walk_gap_from_kerb_m": None if walk is None else walk[2] - x}


def inventory(w, trace, decisions):
    index = Sections(surfaces(w.buf.parts))
    chains = {c.id: c for c in w.net.chains}
    surviving = {id(p) for p in w.buf.parts if len(p.T)}
    records = []
    for node, chain, station, mode, paint in trace:
        paint = [p for p in paint if id(p) in surviving]
        c = chains[chain]
        center = c.line.point(station)
        _, normal = c.line.frame(station)
        row = dict(osm_node=node, chain=chain, station_m=station, mode=mode,
                   epsg2180=(center + w.origin).tolist(), local_en=center.tolist(),
                   decision=decisions.get(node, {"reason": "no_drop_decision"}),
                   paint_tris=sum(len(p.T) for p in paint))
        records.append(row)
        if not paint:
            row["result"] = "paint_removed"
            continue
        radius = float(c.hw_at(station)) + REACH_M
        section = index.cut(center, normal, radius)
        ink = Sections(("paint", p) for p in paint).cut(center, normal, radius)
        row["section"] = [rec for rec in section if rec[2] <= radius and rec[4] >= -radius] + ink
        measure(row)
    return records


def build_region(region):
    print(region, "pass 1", flush=True)
    before = pipeline.build(region, collision=False)
    deck_parts = [p for p in before.buf.parts if p.layer == "bridge" and not p.src.endswith(":parapet")]
    for p in deck_parts:
        p.footprint = True
    deck, mask = conform.rasterise(deck_parts, before.hf)
    clean, _ = conform.clean_under_bridges(before.hf.z, deck, mask,
                                          standards.BRIDGE_DECK_THICKNESS + standards.BRIDGE_KERB_H)
    hf = pipeline.P.Heightfield(clean, before.hf.bbox, before.origin)
    decisions = {}
    plan = stage.plan_plots(before, region, crossing_decisions=decisions)

    def apply(net):
        plots.apply_house_kerbs(net, plan["plots"])
        cycle = cycleways.crossing_drops(net, net.cycle_items)
        return plots.apply_drops(net, plan["drops"] + cycle)

    print(region, "pass 2", flush=True)
    after = pipeline.build(region, hf=hf, side_edit=apply, collision=False)
    after.plot_plan = plan
    records = {}
    for key, w in (("before", before), ("after", after)):
        print(region, key, "markings and sections", flush=True)
        trace, report = [], {}
        markings.build_markings(w.buf, w.net, w.junctions, w.ctx["points"], report, pedestrian_trace=trace)
        rows = inventory(w, trace, decisions)
        emitted_nodes = {r["osm_node"] for r in rows}
        traced_parts = {id(q) for _, _, _, _, parts in trace for q in parts}
        records[key] = {"p10_osm": rows, "triangles": sum(len(p.T) for p in w.buf.parts),
                        "other_p10_parts": dict(Counter(p.src for p in w.buf.parts
                           if p.src.startswith(("P-10@", "P-10J@", "AP-P-10@"))
                           and id(p) not in traced_parts)),
                        "no_osm_p10_emitted": [dict(osm_node=node, **d) for node, d in decisions.items()
                                              if node not in emitted_nodes],
                        "marking_counts": report["markings"]}
    return records


def measure(row):
    section = row.get("section")
    if section is None:
        return
    ink = [r for r in section if r[0] == "paint"]
    if not ink:
        row["result"] = "paint_outside_center_section"
        return
    row["result"] = "measured_section"
    for side, sign in (("L", 1), ("R", -1)):
        outer = max(ink, key=lambda r: r[4]) if sign == 1 else min(ink, key=lambda r: r[2])
        edge, z = (outer[4], outer[5]) if sign == 1 else (-outer[2], outer[3])
        row[side] = (approach(section, sign, edge, z - standards.MARKING_LIFT)
                     if edge > EPS else {"result": "no_paint_on_side"})


def export_sections(out, region, states):
    from PIL import Image, ImageDraw, ImageFont

    before = {r["osm_node"]: r for r in states["before"]["p10_osm"]}
    after = {r["osm_node"]: r for r in states["after"]["p10_osm"]}
    rows = []
    for key, state in states.items():
        for r in state["p10_osm"]:
            measure(r)
            for name in "LR":
                fields = dict(state=key, osm_node=r["osm_node"], chain=r["chain"], station_m=r["station_m"],
                              e=r["epsg2180"][0], n=r["epsg2180"][1], mode=r["mode"], paint_tris=r["paint_tris"],
                              drop_decision=r["decision"]["reason"], side=name)
                fields.update(r.get(name, {"result": r["result"]}))
                rows.append(fields)
    if rows:
        with (out / f"{region}.csv").open("w", newline="", encoding="utf-8") as file:
            writer = csv.DictWriter(file, fieldnames=list(dict.fromkeys(k for row in rows for k in row)))
            writer.writeheader()
            writer.writerows(rows)

    def choose(mode, accept):
        candidates = [r for r in after.values() if r["mode"] == mode and r["osm_node"] in before
                      and before[r["osm_node"]].get("result") == "measured_section"
                      and any(accept(r.get(side, {}).get("step_m", -1)) for side in "LR")]
        best = max(candidates, default=None, key=lambda r: sum(bool(r.get(side, {}).get("walk_src")) for side in "LR"))
        return None if best is None else best["osm_node"]

    examples = [node for node in (choose("ribbon", lambda h: 0 < h <= 0.025),
                                  choose("junction", lambda h: h >= 0.10)) if node is not None]
    palette = dict(road="#666a6f", paint="#ffffff", kerb="#ffb44c", walk="#7ec6e0", island="#9ec578")
    if examples:
        cameras = []
        for node in examples:
            row = after[node]
            e, n = row.get("local_en", row.get("origin_en"))
            z = next(r[3] for r in row["section"] if r[0] == "paint") - standards.MARKING_LIFT
            # WORKING_VALUE camera offsets. Fixed poses preserve the frame between imports.
            for name, de, dn, du in (("dojscia", -7, -4, 2.5), ("z_gory", 5, -5, 20)):
                cameras.append(dict(id=f"b271_{node}_{name}", seat="file", fov_deg=50,
                                    pos=[e + de, n + dn, z + du], look_at=[e, n, z],
                                    note=f"B-271 OSM {node}, {name} (WORKING_VALUE)"))
        (out / f"{region}-kamery.json").write_text(json.dumps({"cameras": cameras}, indent=2) + "\n", encoding="utf-8")
        try:
            font_name = ImageFont.truetype("segoeui.ttf").path
        except OSError:
            font_name = "DejaVuSans.ttf"
        title_font, text_font, scale_font = (ImageFont.truetype(font_name, size) for size in (20, 16, 13))
        for key, table in (("before", before), ("after", after)):
            im = Image.new("RGB", (880, 78 + 216 * len(examples)), "#1e252a")
            draw = ImageDraw.Draw(im)
            label = {"before": "przed", "after": "po"}[key]
            draw.text((22, 16), f"{region} | {label} | NMT / przekrój siatki", fill="white", font=title_font)
            for i, (name, color) in enumerate(zip(("jezdnia", "P-10", "krawężnik", "chodnik", "wyspa"), palette.values())):
                draw.text((22 + 105 * i, 50), name, fill=color, font=text_font)
            for i, node in enumerate(examples):
                row = table[node]
                base = 78 + i * 216
                peer = before[node]
                z0 = next(r[3] for r in peer["section"] if r[0] == "paint")
                radius = max(abs(r[2]) for r in peer["section"] if r[0] == "paint") + REACH_M
                rise = []
                for side in "RL":
                    h = row.get(side, {}).get("step_m")
                    rise.append(f"{side}: {h * 100:.1f} cm" if h is not None else f"{side}: brak pomiaru")
                draw.text((22, base), f"OSM {node} | {row['mode']} | {row['decision']['reason']} | {' / '.join(rise)}",
                          fill="white", font=text_font)
                draw.text((22, base + 26), f"Skala pozioma {390 / radius:.1f} px/m | pionowa 120 px/m | Z₀ {z0:.2f} m",
                          fill="#b9c9d0", font=scale_font)
                for label in palette:
                    for kind, _, x0, a, x1, b in row["section"]:
                        if kind == label and max(abs(a - z0), abs(b - z0)) < 0.9:
                            scale = 390 / radius
                            draw.line((440 + x0 * scale, base + 120 - (a - z0) * 120,
                                       440 + x1 * scale, base + 120 - (b - z0) * 120),
                                      fill=palette[label], width=3)
            im.save(out / f"{region}-{key}.png")


def authored_snapshot(out, region):
    """Supplement the OSM audit with painted_crossing overrides from the existing High export."""
    import hashlib
    from types import SimpleNamespace

    from qa.route_obstacles import read_glb

    rdir = pipeline.REGIONS / region
    manifest = json.loads((rdir / "generated/world_manifest.json").read_text(encoding="utf-8"))
    rows = []
    for override in pipeline.load_overrides(region):
        if override.get("kind") != "painted_crossing" or override.get("crossing", "P-10") != "P-10":
            continue
        line = np.asarray(override["line_en"])
        center = line.mean(axis=0)
        axis = line[1] - line[0]
        half = np.linalg.norm(axis) / 2
        ray = shapely.LineString([center - axis, center + axis]).buffer(REACH_M)
        parts, files = [], {}
        for ch in manifest["chunks"]:
            b = ch["bounds_local_m"]
            if not ray.intersects(shapely.box(b["e_min"], b["n_min"], b["e_max"], b["n_max"])):
                continue
            path = pipeline.REPO / ch["file"]
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            for layer, mat, vertices, faces in read_glb(path, nodes=("road", "bridge", "markings")):
                parts.append(SimpleNamespace(layer=layer, mat=mat, V=vertices, T=faces, src=path.name))
            if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
                raise RuntimeError(f"Snapshot changed during read: {path}")
            files[ch["file"]] = digest
        normal = axis / (2 * half)
        section = Sections(surfaces(parts)).cut(center, normal, half + REACH_M)
        ink = Sections(("paint", p) for p in parts if p.layer == "markings" and p.mat == "marking_white")
        within_line = [r for r in ink.cut(center, normal, half)
                       if r[2] >= -half - EPS and r[4] <= half + EPS]
        row = dict(id=override["id"], source_note=override["reason"], line_en=line.tolist(), chunks=files,
                   section=section + within_line)
        measure(row)
        rows.append(row)
    if rows:
        (out / f"{region}-authored-snapshot.json").write_text(json.dumps(rows, indent=1) + "\n", encoding="utf-8")


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    options = {r for r in sys.argv[2:] if r.startswith("--")}
    for region in [r for r in sys.argv[2:] if r not in options] or REGIONS:
        if "--authored-snapshot" in options:
            authored_snapshot(out, region)
            continue
        path = out / f"{region}.json"
        measurements = json.loads(path.read_text(encoding="utf-8")) if "--render-only" in options else build_region(region)
        export_sections(out, region, measurements)
        path.write_text(json.dumps(measurements, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
