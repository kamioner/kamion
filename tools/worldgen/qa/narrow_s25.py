"""Run from repo root via wgpy under heavy, passing previous audit directory."""
import csv
import json
import sys
from pathlib import Path

import numpy as np
import rasterio
from PIL import Image, ImageDraw
from shapely.geometry import LineString

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from roads import network, pipeline

OUT = Path("artifacts/codex-waskie-miejsca-s25")
ROOT = Path("Data/Regions")


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def survey(previous):
    def rows(name):
        with (previous / (name + ".csv")).open(encoding="utf-8-sig") as file:
            return list(csv.DictReader(file))

    old = {(r["tile"], r["edge"]): int(r["id"]) for r in rows("measurements")
           if float(r["delta"]) > .75}
    seen = {r["edge"] for name in ("samples", "extra", "review") for r in rows(name)}
    picks = []
    for tile in sorted({r["tile"] for r in rows("tiles")}):
        graph = read(ROOT / tile / "roads.graph.json")
        net = network.load(graph, graph["bbox"][:2], pipeline.load_overrides(tile))
        pool = []
        for e in graph["edges"]:
            k = e["id"]
            s = net.sections.get(k)
            if not s:
                continue
            tags = {key: v["v"] for key, v in e["attrs"].items()}
            line = LineString(e["geometry"])
            prior = old.get((tile, k))
            item = (prior, tile, k, s.width, s.highway, line, s.provenance, tags)
            if prior:
                picks.append(item)
            elif (k not in seen and s.highway in ("primary", "secondary", "tertiary", "unclassified")
                  and not (s.oneway or s.bridge or s.roundabout or s.center_offset or s.width_profile)
                  and s.lanes == 2 and line.length >= 50 and tags.get("surface") == "asphalt"
                  and all(tags.get(t) in (None, "yes", "designated", "permissive")
                          for t in ("access", "hgv", "motor_vehicle", "vehicle"))
                  and not any(t.startswith(("maxweight", "maxheight", "maxlength", "maxwidth",
                                            "maxaxleload", "hgv:", "access:")) for t in tags)):
                pool.append(item)
        for item in sorted(pool, key=lambda a: (a[3], -a[5].length))[:6]:
            picks.append(item)
            seen.add(item[2])
    picks.sort(key=lambda a: a[0] or 999)
    print(len(picks), sum(bool(a[0]) for a in picks))
    data = []
    for i, (prior, tile, k, width, road, line, provenance, tags) in enumerate(picks):
        if i % 16 == 0:
            sheet = Image.new("RGB", (960, 960))
        with rasterio.open(Path("Data/raw/derived") / tile / "ortho_0p25m.tif") as src:
            # Straighten along the axis. One pixel per 0.1 m across, stations at 25/50/75%.
            stations = np.concatenate([line.length * f + np.arange(-35, 35)*.2
                                       for f in (.25, .5, .75)])
            def points(d):
                return np.array([line.interpolate(max(0, t+d)).coords[0] for t in stations])
            v = points(1)-points(-1)
            v /= np.linalg.norm(v, axis=1)[:, None]
            x, y = (points(0)[:, None, :] + v[:, None, ::-1]*[-1, 1]
                    * np.arange(-120, 120)[None, :, None]/10).T
            c, r = (~src.transform)*(x.T, y.T)
            c, r = np.floor(c).astype(int), np.floor(r).astype(int)
            win = rasterio.windows.Window(c.min(), r.min(), int(np.ptp(c))+1, int(np.ptp(r))+1)
            rgb = src.read([1, 2, 3], window=win, boundless=True)[:, r-r.min(), c-c.min()]
        im = Image.new("RGB", (240, 240))
        im.paste(Image.fromarray(rgb.transpose(1, 2, 0)), (0, 25))
        draw = ImageDraw.Draw(im)
        draw.text((2, 2), f"{i+1} #{prior or '-'} {road} {width} {tile}")
        for y in (25, 95, 165):
            draw.line((0, y, 239, y), fill="black")
            for x in range(0, 240, 10):
                draw.line((x, y, x, y+ (7 if (x-120)%50 == 0 else 3)), fill="yellow")
            for side in (-1, 1):
                x = round(120+side*width*5)
                for j in range(y+5, y+70, 10):
                    draw.line((x, j, x, j+3), fill="cyan")
        sheet.paste(im, (240*(i%4), 240*((i//4)%4)))
        if i%16 == 15 or i == len(picks)-1:
            sheet.save(OUT / f"sheet{i//16}.png")
        data.append(dict(id=i+1, previous=prior, tile=tile, edge=k, width=width, length=line.length,
                         tags=tags, provenance=provenance, zero=float(np.mean(rgb == 0))))
    (OUT / "survey.json").write_text(json.dumps(data, indent=2), encoding="utf-8")



def compare(tile, after):
    """Compare entire tile meshes, including unchanged roads and the outer 5 m."""
    import hashlib
    from unittest.mock import patch

    import shapely
    from roads import consistency

    root = ROOT / tile
    overrides = pipeline.load_overrides(tile)
    selected = [o["target"]["edge"] for o in overrides if o["id"].startswith("narrow-s25-")]
    assert selected
    if after == "before":
        overrides = [o for o in overrides if not o["id"].startswith("narrow-s25-")]
    with patch.object(pipeline, "load_overrides", return_value=overrides):
        world = pipeline.build(tile, collision=False)
    report = consistency.check(world, [], tile, pipeline)
    src = read(root / "generated/streetscape_sources.json")
    objects = {
        "building": [(b["id"], b["geometry"]) for b in read(root / "buildings.geojson")["features"]],
        "fence": [(str(b["osm_way"]), b["geometry"]) for b in src["osm"]["ways"]
                  if b.get("tags", {}).get("barrier") == "fence"],
    }
    triangles = np.concatenate([p.V[p.T] for p in world.buf.parts
                                if p.layer in ("road", "bridge", "paved") and len(p.T)
                                and p.mat in consistency.CARRIAGEWAY])
    xy = triangles[:, :, :2] + np.array(world.origin)
    polys = shapely.polygons(xy)
    tree = shapely.STRtree(polys[shapely.area(polys) > .0001])
    result = {kind: sorted({key for key, geo in items if len(tree.query(
        shapely.geometry.shape(geo), predicate="intersects"))}) for kind, items in objects.items()}
    graph = read(root / "roads.graph.json")
    lo, hi = np.array(graph["bbox"]).reshape(2, 2)
    border = triangles[np.any((xy <= lo+5) | (xy >= hi-5), axis=(1, 2))]
    result["border"] = [len(border), hashlib.sha256(np.sort(
        border.reshape(len(border), -1).copy().view("V"+str(border[0].nbytes)).ravel()).tobytes()).hexdigest()]
    result["blind"] = [c for c in report["cases"] if c["kind"] == "lane_blind_end"]
    result["width"] = {k: world.net.sections[k].width for k in selected}
    result["obstacle_distance"] = {}
    for edge in graph["edges"]:
        k = edge["id"]
        if k not in selected:
            continue
        line = LineString(edge["geometry"])
        result["obstacle_distance"][k] = {
            kind: min((line.distance(shapely.geometry.shape(g)) for _, g in items), default=None)
            for kind, items in objects.items()}
    print(tile, after, {k: len(result[k]) for k in ("building", "fence", "blind")},
          result["width"], result["border"], flush=True)
    (OUT / f"{tile}-{after}.json").write_text(json.dumps(result, indent=2))
    return result



def verify(before, after):
    for key in ("building", "fence", "blind", "border"):
        if before[key] != after[key]:
            raise ValueError(f"Changed network evidence: {key}")
    for edge, width in after["width"].items():
        if not before["width"][edge] < width <= 6.5:
            raise ValueError(f"Unexpected width for {edge}: {width}")
        # WORKING_VALUE: at least 1 m beyond the nominal half width.
        for kind, distance in after["obstacle_distance"][edge].items():
            if distance is not None and distance < width/2 + 1:
                raise ValueError(f"{edge} too close to {kind}")


def navigation():
    from navgraph import build_route_graph as nav

    rows = read(OUT / "survey.json")
    mask = (nav.F_NO_TRUCK | nav.F_RESTRICTED | nav.F_HGV_DESTINATION |
            nav.F_HGV_TIMED | nav.F_OFF_REACH)
    for tile in sorted({r["tile"] for r in rows}):
        graph = nav.load_graph(tile)
        root = ROOT / tile
        turns = read(root / "turn_restrictions.json")["restrictions"]
        table = nav.build(graph, nav.read_origin(str(root)), turns,
                          closed_edges=nav.load_closed_edges(tile, graph))
        # Recompute reachability on the unrestricted subgraph as well as respecting
        # the game's original off-reach flags. This does not simulate turn sequences.
        limits = ("maxweight_c", "maxaxleload_c", "maxheight_cm", "maxlength_cm")
        edges = {e["id"]: e for e in table["edges"]}
        usable = [e.copy() for e in edges.values()
                  if not e["flags"] & mask and not any(e[k] for k in limits)]
        nav.mark_reachability(dict(table, edges=usable))
        reachable = {e["id"] for e in usable if not e["flags"] & nav.F_OFF_REACH}
        for row in rows:
            if row["tile"] != tile:
                continue
            edge = edges.get(row["edge"])
            row["flags"] = edge["flags"] if edge else None
            row["eligible"] = row["edge"] in reachable
    (OUT / "navigation.json").write_text(json.dumps(rows, indent=2))
    print("New eligible", sum(r["eligible"] for r in rows if not r["previous"]))
    print("Rejected", [(r["id"], r["flags"]) for r in rows if not r["eligible"]])


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    mode = sys.argv[1]
    if mode in ("--compare", "--verify"):
        for tile in ("dw669-wiadukt", "bialystok-knyszynska"):
            verify(*(compare(tile, state) if mode == "--compare" else
                     read(OUT / f"{tile}-{state}.json") for state in ("before", "after")))
    elif mode == "--navigation":
        navigation()
    else:
        survey(Path(mode))
