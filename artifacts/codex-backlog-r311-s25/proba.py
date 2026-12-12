"""Run offline from the worktree root. No generator or Unity."""
import json
import runpy
import sys
import tempfile
from pathlib import Path

sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
rl = runpy.run_path("tools/worldgen/streaming/route_links.py")
sys.path.insert(0, str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    root = Path(tmp)
    cache = root / "cache.json"
    snapshot = roads["_snapshot"]
    snapshot.__globals__["_side_effect_paths"] = lambda: [cache]
    for timing in ("after", "during"):
        cache.write_bytes(b"old")
        before = snapshot()
        cache.write_bytes(b"build")
        after = snapshot()
        cache.write_bytes(b"external")
        roads["_restore"](before, after if timing == "after" else snapshot())
        print("B-1002", timing, cache.read_bytes())

    tiles = {r: dict(id=r, xmin=i*10, xmax=i*10+10, ymin=0, ymax=10)
             for i, r in enumerate("ab")}
    tol = rl["TG"].PORTAL_TOL_M
    for gap in (tol, tol+0.0004, tol+0.0006):
        links = [dict(id=r, tile=r, destination="any", replacesRoute=r,
                      startX=10, startY=1+gap, endX=10, endY=1) for r in tiles]
        j, = rl["corridor"](dict(id="probe", tiles=list(tiles)), tiles, links, root)["joins"]
        print("B-1003", tol, gap, j["gapM"], "bad", len(j["side"]) != 1 or j["gapM"] > tol)

    city = json.loads(Path("Data/build_regions.bialystok-full.json").read_text("utf8"))
    rid = "bialystok-bagnowka"
    assert rid in city["candidates"]
    menu = root / "menu.csv"
    sync.__globals__["MENU_TEXT"] = menu
    for labels in ("A", "AB", "BA"):
        menu.write_text("id,label,description,stage\n" +
                        "".join(f"{rid},{label},Opis,0\n" for label in labels), encoding="utf8")
        cat = dict(regions=[])
        sync(cat, dict(regions=[], candidates=[rid]), [])
        print("B-1004", labels, cat["candidates"][0]["label"])

    baseline = list(seams(city))
    for schema in (city["schema"], "truck-sim-pl/build-regions/999", None):
        plan = dict(city, schema=schema)
        if schema is None:
            del plan["schema"]
        rows = list(seams(plan))
        print("B-1006", schema, len(rows), rows == baseline)
