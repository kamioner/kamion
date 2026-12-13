import json, runpy, tempfile
from pathlib import Path

sync = runpy.run_path("scripts/export-region-catalog.py")["sync_city"]
seams = runpy.run_path("scripts/export-bialystok-seams.py")["seams"]
routes = runpy.run_path("tools/worldgen/streaming/route_links.py")
plan = json.loads(Path("Data/build_regions.bialystok-full.json").read_text("utf8"))
rid = "bialystok-bagnowka"
with tempfile.TemporaryDirectory(dir=Path(__file__).parent) as tmp:
    root = Path(tmp)
    menu = root / "menu.csv"
    sync.__globals__["MENU_TEXT"] = menu
    for line in (f"{rid},A,Opis,0", ""):
        menu.write_text("id,label,description,stage\n"+line+"\n")
        cat = dict(regions=[])
        try:
            sync(cat,dict(regions=[], candidates=[rid]),[])
            print("B-1011 candidates",len(cat["candidates"]))
        except (KeyError,SystemExit) as exc:
            print("B-1011",type(exc).__name__,exc)
    tiles = {k:dict(id=k,xmin=i*10,xmax=i*10+10,ymin=0,ymax=10) for i,k in enumerate("ab")}
    links = [dict(id=k,tile=k,destination="any",replacesRoute="",startX=10,startY=5,endX=10,endY=5) for k in tiles]
    for x in (10,13,float("nan")):
        links[1]["startX"] = x
        j = routes["corridor"](dict(id="probe",tiles=list(tiles)),tiles,links,root)["joins"][0]
        print("B-1012",x,j["gapM"],j.bad_gap_m,"NaN" in routes["dumps"](j))
    seams.__globals__["ROOT"] = root
    graph = root/"Data/Regions"/rid/"roads.graph.json"
    graph.parent.mkdir(parents=True)
    for data in (b"",b"{"):
        graph.write_bytes(data)
        rows = list(seams(plan))
        print("B-1013",data,len(rows),sum(rid in row[-1].split() for row in rows))
