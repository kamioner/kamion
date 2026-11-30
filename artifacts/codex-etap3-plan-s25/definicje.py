"""Materialize the audited DK65 axis in the ADR 0203 grid. Run from the worktree."""
import csv
import json
import sys
from pathlib import Path

import yaml
from shapely.geometry import LineString, box
sys.path.insert(0, "tools/worldgen")
from powiaty import powiaty_for_bbox

SRC = Path(sys.argv[1])
PLAN = Path("Data/Plans/d67-etap3")
audit = json.loads((SRC / "pomiary.json").read_text("utf8"))["routes"]["DK65 północ"]
with (SRC / "odcinki.csv").open(encoding="utf-8-sig", newline="") as stream:
    edges = [r for r in csv.DictReader(stream) if r["trasa"] == "DK65 północ"]
def point(row, suffix):
    return tuple(float(row[key + suffix]) for key in ("E_", "N_"))
axis = LineString([point(edges[0], "od")] + [point(row, "do") for row in edges])
assert all(point(a, "do") == point(b, "od") for a, b in zip(edges, edges[1:]))
def dump(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", "utf8")
def table(name, fields, rows):
    with (PLAN / name).open("w", newline="", encoding="utf8") as f:
        w = csv.writer(f, lineterminator="\n")
        w.writerow(fields.split(","))
        w.writerows(rows)
bdot = json.loads((SRC / "bdot-lod2.json").read_text("utf8"))["tiles"]
queue, seams, entries, ids = [], [], [], []
prev = "monki"
for n, (i,j,length,_) in enumerate(audit["new_tiles"], 1):
    rid = f"dk65-grajewo-{n:02d}"
    ids.append(rid)
    x,y = 776971+2048*i, 595199+2048*j
    bounds = (x,y,x+2048,y+2048)
    fragment = axis.intersection(box(*bounds))
    assert fragment.geom_type == "LineString" and abs(fragment.length-length)<0.06
    start, end = fragment.coords[0], fragment.coords[-1]
    if n > 1:
        assert start == previous_end
    previous_end = end
    try:
        counties = powiaty_for_bbox(bounds)
        source = "PRG"
    except ValueError:
        share = bdot[str((i,j))]["bdot_pct"]["2008"]
        counties = tuple(c for c,amount in sorted([("2008",share),("2004",100-share)],key=lambda p:-p[1]) if amount>0)
        source = "UNVERIFIED — udział BDOT 2008 i przebieg w powiecie grajewskim; potwierdzić w pełnym PRG"
    region = yaml.safe_load(Path("Data/Regions/dw669-bacieczki/region.yaml").read_text("utf8"))
    title = f"DK65 Mońki – Grajewo, odcinek {n:02d}"
    status = f"WORKING_ASSUMPTION (etap 3, komórka ({i},{j}), powiaty: {source})"
    region.update(id=rid, title=title, status=status, candidate="M_dk65_grajewo", teryt_powiat=counties[0])
    if counties[1:]:
        region["teryt_powiat_extra"] = list(counties[1:])
    region["bbox"].update(dict(zip(("xmin","ymin","xmax","ymax"),bounds)))
    region["origin"].update(x=x+1024,y=y+1024)
    region["rebuild"] = [f"wgpy.cmd tools/worldgen/{tool}.py --region {rid}" for tool in ("ingest","build_region")]
    directory = Path("Data/Regions") / rid
    directory.mkdir(exist_ok=True)
    (directory/"region.yaml").write_text(yaml.safe_dump(region,allow_unicode=True,sort_keys=False),"utf8")
    route = dict(provenance="authored_override; OSM 2026-11-08, © OpenStreetMap contributors, ODbL 1.0",
                 start_epsg2180=start,end_epsg2180=end,confidence="UNVERIFIED — odbiór po imporcie")
    if length < 173:
        route["no_standalone_start"] = True
        route["no_standalone_start_note"] = f"ADR 0231, odcinek {length} m; tylko streaming"
    dump(directory/"route_endpoints.json",route)
    entries.append(f'    "{rid}": Region(\n        id="{rid}", title="{title}", candidate="M_dk65_grajewo",\n'
                   f'        bbox={bounds}, origin={(x+1024,y+1024)},\n'
                   f'        teryt_powiat="{counties[0]}", teryt_powiat_extra={counties[1:]!r},\n'
                   f'        status="{status}",\n    ),\n')
    way = min(edges,key=lambda e:LineString([point(e,"od"),point(e,"do")]).distance(fragment.interpolate(0)))["way"]
    seams.append(["DK65 N",prev,rid,"%.3f %.3f"%start,way])
    queue.append(["DK65 N",rid,"","","","pilot" if n<=9 else "Grajewo","",prev,"czeka_na_dane"])
    prev=rid
table("szwy.csv","korytarz,z,do,przecięcia_EPSG2180,osm_way",seams)
table("queue.csv","chain,tile,build_s,total_s,source_wave,fala,odsloniete_przy_plocie,depends_on,status",queue)
table("hgv.csv","way,od_m,do_m,maxweight,maxheight,hgv,maxaxleload,pozostałe_tagi_HGV",[
    [r["way"],r["od_m"],r["do_m"],*(t.get(k,"") for k in ("maxweight","maxheight","hgv","maxaxleload")),
     " ".join(f"{k}={v}" for k,v in t.items() if ":" in k and k.split(":")[0] in ("maxweight","maxheight","hgv","maxaxleload"))]
    for r in edges for t in [json.loads(r["tagi"])]])
dump(Path("Data/build_regions.d67-etap3.json"),dict(schema="truck-sim-pl/build-regions/1",regions=["d67-full",*ids]))
registry=Path("tools/worldgen/regions.py")
s=registry.read_text("utf8")
if f'    "{ids[0]}": Region(' not in s:
    marker='    "dw669-bacieczki": Region('
    registry.write_text(s.replace(marker,"".join(entries)+marker),"utf8")

