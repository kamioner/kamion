import json, runpy, tempfile, sys
from pathlib import Path
from unittest.mock import patch
sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
corridor = runpy.run_path("tools/worldgen/streaming/route_links.py")["corridor"]
plan = json.loads(Path("Data/build_regions.bialystok-full.json").read_text("utf8"))
rid = "bialystok-bagnowka"
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    root = Path(tmp)
    seams.__globals__["ROOT"] = root
    for n in (1,2):
        cat = dict(regions=[])
        sync(cat,dict(regions=[], candidates=[rid]*n),[])
        print("B-1015",n,[row["id"] for row in cat["candidates"]])
    for ids in ([rid],[]):
        print("B-1016",corridor(dict(id="probe",tiles=ids),{rid:{}},[],root))
    for regions in (plan["regions"],plan["regions"]+[rid]):
        rows = list(seams(dict(plan,regions=regions)))
        print("B-1017",set(regions).intersection(plan["candidates"]),len(rows),sum(rid in row[:3] for row in rows))
sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
print("B-1002",cache.resolve(), "outside",not cache.resolve().is_relative_to(Path.cwd()))
restore = roads["_restore"]
for now in (b"build",b"concurrent"):
    with patch.dict(restore.__globals__, _snapshot=lambda:{cache:now}), patch.object(Path,"write_bytes",autospec=True) as write, patch.object(Path,"unlink",autospec=True) as delete:
        restore({}, {cache:b"build"})
        print(now,write.call_count,delete.call_args)
