import json, runpy, tempfile
from pathlib import Path
from types import SimpleNamespace

sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
corridor = runpy.run_path("tools/worldgen/streaming/route_links.py")["corridor"]
city = json.loads(Path("Data/build_regions.bialystok-full.json").read_text("utf8"))
rid = "bialystok-bagnowka"
assert rid in city["candidates"]
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    menu = Path(tmp)/"menu.csv"
    sync.__globals__["MENU_TEXT"] = menu
    for stage in (0,-1,4):
        menu.write_text(f"id,label,description,stage\n{rid},A,Opis,{stage}\n")
        cat = dict(regions=[])
        sync(cat,dict(regions=[], candidates=[rid]),[])
        print("B-1007",cat["candidates"])
    for paths in (["route"], ["link:absent"], [None]):
        print("B-1008",paths,corridor(dict(id="probe",tiles=[rid],paths=paths),{rid:{}},[],Path(tmp)))
    registry = seams.__globals__["REGIONS"]
    original = registry[rid]
    x,y,X,Y = original.bbox
    try:
        for box in ((x,y,X,Y),(X,y,x,Y)):
            registry[rid] = SimpleNamespace(bbox=box)
            rows = list(seams(city))
            print("B-1009",box,len(rows),sum(rid in row for row in rows))
    finally:
        registry[rid] = original

# Observe attempted restore operations without touching the actual cache.
import sys
from unittest.mock import patch
sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
print("B-1002 target",cache.resolve(), "outside",not cache.resolve().is_relative_to(Path.cwd()))
restore = roads["_restore"]
for before in ({cache:b"old"},{}):
    after = {cache:b"build"}
    with patch.dict(restore.__globals__, _snapshot=lambda:after), \
         patch.object(Path,"write_bytes",autospec=True) as write, \
         patch.object(Path,"unlink",autospec=True) as delete:
        restore(before,after)
        print("B-1002 simulated", "existing" if before else "new",write.call_count,delete.call_count)
