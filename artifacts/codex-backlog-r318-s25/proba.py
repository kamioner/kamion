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
        for header, tail in [(",description",",opis"), ("","")]:
            menu.write_text(f'id,stage,label{header}\n{rid},0,A{tail}\n')
            cat = dict(regions=[])
            try:
                sync(cat, dict(regions=[], candidates=[rid]), [])
                print("B-1031", cat["candidates"][0]["description"])
            except KeyError as exc:
                print("B-1031",repr(exc),cat)
    cfg = root / "probe.yaml"
    def lane(tile, node, start, end, *args):
        return dict(origin=[0,0], points=[start,end], length=end[0], maxspeed=[30,30], nodes=[])
    with patch.object(build.__globals__["TG"], "load_tiles", return_value=[dict(id=rid,anchorX=0,anchorY=0)]), patch.dict(build.__globals__, lane_path=lane):
        for ids in (["a","b"], ["a",None], ["a","  "]):
            links = [dict(id=k,tile=rid,start_epsg2180=[0,0],end_epsg2180=[x,0]) for k,x in zip(ids,[10,20])]
            cfg.write_text(json.dumps(dict(links=links)))
            print("B-1032", [(s["id"],s["endX"]) for s in build(cfg,root)["links"]])

    plan = json.loads(Path("Data/build_regions.bialystok-full.json").read_text(encoding="utf8"))
    graph = root / "Data/Regions" / rid / "roads.graph.json"
    graph.parent.mkdir(parents=True)
    with patch.dict(seams.__globals__, ROOT=root):
        for content in ('{"nodes":[],"edges":[]}', '{"nodes":null,"nodes":[],"edges":[]}', '{"nodes":[],"nodes":null,"edges":[]}'):
            graph.write_text(content)
            try:
                rows = list(seams(plan))
            except ValueError:
                print("B-1033", content, "ValueError")
                continue
            print("B-1033", repr(content), len(rows), sum(rid in row[-1].split() for row in rows))


