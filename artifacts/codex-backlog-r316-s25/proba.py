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
        for desc in ("opis", "opis,druga czesc", '"opis,druga czesc"'):
            menu.write_text(f"id,stage,label,description\n{rid},0,A,{desc}\n")
            cat = dict(regions=[])
            sync(cat,dict(regions=[], candidates=[rid]),[])
            print("B-1023",repr(desc),"->",repr(cat["candidates"][0]["description"]))
    import json
    build = corridor.__globals__["build"]
    cfg = root / "probe.yaml"
    with patch.object(build.__globals__["TG"], "load_tiles",return_value=[dict(id=rid)]):
        for ids in (["a","b"],["a","a"]):
            cfg.write_text(json.dumps(dict(links=[],corridors=[dict(id=i,tiles=[rid]) for i in ids])))
            keys = [c["id"] for c in build(cfg,root)["corridors"]]
            print("B-1024",keys,len(set(keys)))
    plan = Path("Data/build_regions.bialystok-full.json").read_text(encoding="utf8").rstrip()
    output = root / "out.csv"
    for extra in ("", ', "candidates":[]'):
        data = plan[:-1]+extra+"}"
        checked.__globals__["export_csv"](json.loads(data),output)
        print("B-1025",data.count('"candidates"'),len(output.read_text().splitlines())-1)
sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
restore = roads["_restore"]
for before,after in [({}, {cache:b"new"}),({cache:b"old"}, {})]:
    with patch.dict(restore.__globals__, _snapshot=lambda:after), patch.object(Path,"write_bytes",autospec=True) as write, patch.object(Path,"unlink",autospec=True) as delete, patch.object(Path,"mkdir") as mkdir:
        restore(before, after)
        print("B-1002",cache.resolve(), "mkdir/write/unlink",mkdir.call_count,write.call_count,delete.call_count)
