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


if __name__ == "__main__":
    survey(Path(sys.argv[1]))
