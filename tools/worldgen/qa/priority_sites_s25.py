"""Read-only High GLB + local ortho audit. Run from repo root with wgpy.cmd."""
import json
import mmap
import random
import struct
import sys
from pathlib import Path

import numpy as np
import rasterio
import shapely
from PIL import Image, ImageDraw

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from roads import pipeline as P, network, junctions, gores, compact_roundabout
from streetscape import furniture as F, signs_route as SR
from streetscape.priority_sites import PrioritySites

OUT = Path("artifacts/codex-znaki-pobocze-s25")
RAW = Path("Data/raw/derived")
CASES = ["3145340766", "3144201322", "7360309971", "8267572947"]


def triangles(path):
    with path.open("rb") as f, mmap.mmap(f.fileno(), 0, access=mmap.ACCESS_READ) as data:
        end = 20 + struct.unpack_from("<I", data, 12)[0]
        doc = json.loads(data[20:end])

        def read(k):
            a = doc["accessors"][k]
            view = doc["bufferViews"][a["bufferView"]]
            assert not view.get("byteStride")
            size = 3 if a["type"] == "VEC3" else 1
            offset = end + 8 + view.get("byteOffset", 0) + a.get("byteOffset", 0)
            return np.frombuffer(data, {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]],
                                 size * a["count"], offset).reshape(-1, 3).copy()

        for mesh in doc["meshes"]:
            for p in mesh["primitives"]:
                mat = doc["materials"][p["material"]]["name"]
                if mat.startswith(("road_", "apron_")):
                    v = read(p["attributes"]["POSITION"])[:, [0, 2]]
                    v[:, 0] *= -1
                    yield v[read(p["indices"])]


def audit(rid):
    gen = P.REGIONS / rid / "generated"
    ctx, src, manifest = [json.loads((gen / (name + ".json")).read_text(encoding="utf8"))
                          for name in ("osm_context", "streetscape_sources", "world_manifest")]
    origin = np.array([P.load_region(rid)["origin"][k] for k in ("x", "y")])
    net, graph, overrides, _ = P.build_network(rid)
    pts, _ = P.ctx_local(ctx, origin)
    foot, walk, yards = P.ST.side_inputs(ctx, src, overrides, origin)
    net.cycle_items = []
    network.assign_sides(net, foot, built_up=True, walkways=walk, yards=yards)
    js = junctions.build_junctions(net, pts)
    network.assign_sides(net, foot, built_up=True, walkways=walk, yards=yards, trims=True)
    for c in net.chains:
        c.z = np.zeros(len(c.line.s))
        c.e = np.zeros(len(c.line.s))
    gp = gores.plan(net, js, overrides, origin)
    compact_roundabout.plan_islands(net, js, gp)
    tris = [t for chunk in manifest["chunks"] for t in triangles(Path(chunk["file"]))]
    roads = shapely.STRtree(shapely.polygons(np.concatenate(tris)))
    sites = PrioritySites(roads, js, gp.islands, pts, overrides)
    attrs = {e["id"]: e["attrs"] for e in graph["edges"]}
    result = {"origin": origin.tolist(), "triangles": len(roads.geometries)}
    for phase in ("before", "after"):
        for j in js:
            j.minor_signs = []
        pl = F.Placer(lambda e, n: np.zeros(np.shape(e)))
        if phase == "after":
            pl.priority = sites
        rep, codes, boards = {}, set(), {}
        F.signals(pl, net, js, rep)
        F.junction_signs(pl, net, js, pts, rep, codes)
        F.speed_signs(pl, net, rep, codes)
        F.crossing_signs(pl, net, pts, rep, codes)
        F.direction_boards(pl, net, attrs, rep, boards)
        SR.osm_signs(pl, net, src, origin, js, rep, codes)
        SR.roundabout_signs(pl, net, js, attrs, rep, codes, boards, src=src, origin=origin)
        custom = {f"override:{o['id']}": o for o in overrides if f"override:{o['id']}" in sites.custom}
        if custom:
            from streetscape import gate3_landmarks as G3
            G3.build(pl, net, graph, list(custom.values()), origin, boards, rep)
            assert not rep["gate3_landmarks"]["stale"], rep["gate3_landmarks"]["stale"]
        if phase == "after":
            sites.verify(pl.items)
        rows = []
        for it in pl.items:
            if it.get("src") in sites.custom:
                xy = [it["e"], it["n"]]
                code = next(a["face"] for a in custom[it["src"]]["parts"] if a["face"] in ("A-7", "B-20"))
                rows.append(dict(src=it["src"], code=code, xy=xy, yaw=it["yaw"],
                                 conflicts=sites.conflicts(shapely.Point(xy), .03015)))
                continue
            if it["p"] not in ("plate_A-7", "plate_B-20"):
                continue
            xy = [it["e"], it["n"]]
            assert any(o["p"] == "sign_post" and [o["e"], o["n"]] == xy for o in pl.items)
            rows.append(dict(src=it["src"], code=it["p"][6:], xy=xy, yaw=it["yaw"],
                             conflicts=sites.conflicts(shapely.Point(xy), .03015)))
        result[phase] = rows
    result["dropped"] = sites.dropped
    (OUT / f"{rid}.json").write_text(json.dumps(result, indent=1), encoding="utf8")
    print(rid, len(result["before"]), len(result["after"]), flush=True)


def tiles():
    trips = json.loads(Path("game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json")
                       .read_text(encoding="utf8"))["trips"]
    offers = sorted({j[k] for t in trips if t.get("surveyAccepted") for j in t["joins"] for k in ("from", "to")})
    assert len(offers) == 33
    return offers + ["knyszyn-s", "dk65-02", "bialystok-bojary", "bialystok-dojlidy"]


def summary():
    from collections import Counter
    data = {r: json.loads((OUT / f"{r}.json").read_text()) for r in tiles()}
    lines = ["tile\tbefore\tafter\troad_before\tpatch_before\tisland_before\tremoved\tadded\trebuild"]
    for r, d in data.items():
        first, last = d["before"], d["after"]
        def counts(rows):
            return Counter((x["src"], x["code"]) for x in rows)
        removed, added = counts(first) - counts(last), counts(last) - counts(first)
        lines.append("\t".join(map(str, [r, len(first), len(last),
                        *(sum(x["conflicts"][i] for x in first) for i in range(3)),
                        sum(removed.values()), sum(added.values()), int(first != last)])))
    (OUT / "tiles.tsv").write_text("\n".join(lines)+"\n")
    for group in (tiles()[:33], tiles()[33:], tiles()):
        for phase in ("before", "after"):
            rows = [x for r in group for x in data[r][phase]]
            print(len(group), phase, len(rows), Counter(x["code"] for x in rows),
                  sum(any(x["conflicts"]) for x in rows), np.sum([x["conflicts"] for x in rows], axis=0))
    pool = [(r, x) for r in data for x in data[r]["after"]]
    cases = [next(pair for pair in pool if pair[1]["src"] == "osm:node/"+nid) for nid in CASES]
    sample = random.Random(25).sample([pair for pair in pool if pair not in cases], 12)
    sheet = Image.new("RGB", (4*320, 4*340))
    for k, (r, x) in enumerate(cases+sample):
        d = data[r]
        xy = np.array(x["xy"])
        with rasterio.open(RAW / r / "ortho_0p25m.tif") as tif:
            row, col = tif.index(*(xy + d["origin"]))
            window = rasterio.windows.Window(col-80, row-80, 160, 160)
            im = Image.fromarray(tif.read([1, 2, 3], window=window, boundless=True).transpose(1, 2, 0)).resize((320, 320))
        draw = ImageDraw.Draw(im)
        for y in d["before"]:
            if y["src"] == x["src"] and y["code"] == x["code"]:
                a,b = (np.array(y["xy"])-xy)*[8,-8]+160
                draw.ellipse((a-5,b-5,a+5,b+5), outline="red", width=3)
        yaw = x["yaw"]
        draw.line((160,160,160-28*np.sin(yaw),160-28*np.cos(yaw)), fill="cyan", width=2)
        draw.ellipse((154,154,166,166), outline="cyan", width=2)
        im.save(OUT / f"{k:02}.png")
        u,v = k%4*320,k//4*340
        sheet.paste(im,(u,v+20))
        ImageDraw.Draw(sheet).text((u+2,v+2), f"{k} {r} {x['code']} {x['src']}",fill="white")
    sheet.save(OUT / "ortho.png")


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True, parents=True)
    for tile in sys.argv[1:] or tiles():
        audit(tile)
    if not sys.argv[1:]:
        summary()
