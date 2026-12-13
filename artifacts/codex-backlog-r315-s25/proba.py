import runpy, sys, tempfile
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch
sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
checked = runpy.run_path("scripts/export-bialystok-seams.py")["checked_tile"]
corridor = runpy.run_path("tools/worldgen/streaming/route_links.py")["corridor"]
rid = "bialystok-bagnowka"
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    root = Path(tmp)
    menu = root / "menu.csv"
    with patch.dict(sync.__globals__, MENU_TEXT=menu):
        for extra in ("", ",label"):
            menu.write_text("id,stage,label,description"+extra+"\n"+rid+",0,A,opis"+(",B" if extra else "")+"\n")
            cat = dict(regions=[])
            sync(cat,dict(regions=[], candidates=[rid]),[])
            print("B-1019",1+bool(extra),cat["candidates"][0]["label"])
    for tile in (rid,None):
        print("B-1020",tile,corridor(dict(id="probe",tiles=[tile]),{rid:{}},[],root))
    for x in (0,False):
        with patch.dict(checked.__globals__["REGIONS"],{rid:SimpleNamespace(bbox=(x,0,2,2))}):
            print("B-1021",checked(rid))
sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
print("B-1002",cache.resolve(), "outside",not cache.resolve().is_relative_to(Path.cwd()))
restore = roads["_restore"]
for now in (b"build",b"concurrent"):
    with patch.dict(restore.__globals__, _snapshot=lambda:{cache:now}), patch.object(Path,"write_bytes",autospec=True) as write, patch.object(Path,"unlink",autospec=True) as delete:
        restore({cache:b"old"}, {cache:b"build"})
        print(now,write.call_args,delete.call_count)
