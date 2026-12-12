"""Offline, run from worktree root."""
import json
import runpy
import tempfile
from pathlib import Path

root = Path.cwd()
city = json.loads((root / "Data/build_regions.bialystok-full.json").read_text("utf8"))
rid = "bialystok-bagnowka"
assert rid in city["candidates"]
sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
corridor = runpy.run_path("tools/worldgen/streaming/route_links.py")["corridor"]
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    menu = Path(tmp) / "menu.csv"
    sync.__globals__["MENU_TEXT"] = menu
    for desc in ("Opis", "  "):
        menu.write_text(f"id,label,description,stage\n{rid},Test,{desc},0\n", encoding="utf8")
        cat = dict(regions=[])
        sync(cat, dict(regions=[], candidates=[rid]), [])
        print("menu", rid, repr(desc), "accepted", len(cat["candidates"]))

    tiles = {r: dict(id=r, xmin=i*10, xmax=i*10+10, ymin=0, ymax=10)
             for i, r in enumerate("abc")}
    links = [dict(id=k, tile=k[0], destination="any", replacesRoute="",
                  startX=x, endX=x+10, startY=y, endY=y)
             for k, x, y in (("a",0,1), ("b1",10,1), ("b2",10,9), ("c",20,9))]
    for paths in (["link:a","link:b1","link:c"], None):
        joins = corridor(dict(id="probe", tiles=list(tiles), paths=paths), tiles, links, Path(tmp))["joins"]
        print("paths", paths, [(j["exit"], j["entry"], j["gapM"]) for j in joins])

base = list(seams(city))
for change in ("regions", "candidates"):
    bad = {**city, change:city[change]+[rid]}
    rows = list(seams(bad))
    print("extra", rid, change, len(base), len(rows), "identical", rows == base)

