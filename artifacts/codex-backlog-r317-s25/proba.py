import json
import runpy
import sys
import tempfile
from pathlib import Path
from unittest.mock import patch

sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
build = runpy.run_path("tools/worldgen/streaming/route_links.py")["build"]
rid = "bialystok-bagnowka"
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    root = Path(tmp)
    menu = root / "menu.csv"
    with patch.dict(sync.__globals__, MENU_TEXT=menu):
        for desc in ('"opis"', '"opis'):
            menu.write_text(f'id,stage,label,description\n{rid},0,A,{desc}\ninny,0,B,tekst\n')
            cat = dict(regions=[])
            sync(cat, dict(regions=[], candidates=[rid]), [])
            print("B-1027", desc, repr(cat["candidates"][0]["description"]))

    cfg = root / "probe.yaml"
    def lane(tile, node, start, end, *args):
        return dict(origin=[0,0], points=[start,end], length=end[0], maxspeed=[30,30], nodes=[])
    with patch.object(build.__globals__["TG"], "load_tiles", return_value=[dict(id=rid,anchorX=0,anchorY=0)]), patch.dict(build.__globals__, lane_path=lane):
        for ids in (["a","b"], ["a","a"]):
            links = [dict(id=k,tile=rid,start_epsg2180=[0,0],end_epsg2180=[x,0]) for k,x in zip(ids,[10,20])]
            cfg.write_text(json.dumps(dict(links=links)))
            print("B-1028", [(s["id"],s["endX"]) for s in build(cfg,root)["links"]])

    plan = json.loads(Path("Data/build_regions.bialystok-full.json").read_text(encoding="utf8"))
    graph = root / "Data/Regions" / rid / "roads.graph.json"
    graph.parent.mkdir(parents=True)
    with patch.dict(seams.__globals__, ROOT=root):
        for content in ("", "null", "{}", "[]"):
            graph.write_text(content)
            rows = list(seams(plan))
            print("B-1029", repr(content), len(rows), sum(rid in row[-1].split() for row in rows))

sys.path.insert(0,str(Path("tests/gis").resolve()))
roads = runpy.run_path("tests/gis/test_world_roads.py")
cache = roads["_side_effect_paths"]()[-1]
restore = roads["_restore"]
for now in (b"build", b"other"):
    with patch.dict(restore.__globals__, _snapshot=lambda:{cache:now}), patch.object(Path,"write_bytes",autospec=True) as write, patch.object(Path,"unlink",autospec=True) as delete:
        restore({cache:b"old"}, {cache:b"build"})
        print("B-1002",cache.resolve(),now,"write/unlink",write.call_count,delete.call_count)
