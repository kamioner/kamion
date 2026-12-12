"""Run from repository root with wgpy.cmd."""
import csv
import hashlib
import sys
from collections import defaultdict
from pathlib import Path

import osmium
import yaml
from shapely import LineString, box, from_wkb, transform, union_all
from shapely.geometry import shape
from pyproj import Transformer

out = Path(__file__).resolve().parent
first = out.with_name("codex-bialystok-plan-s25")
sys.path.insert(0, str(first))
from pokrycie import bbox, read_json

project = Transformer.from_crs(4326, 2180, always_xy=True).transform
prg = first / "prg-bialystok.geojson"
pbf = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
for path in [prg, pbf]:
    with path.open("rb") as f:
        print(path.name, hashlib.file_digest(f, "sha256").hexdigest())
city = transform(shape(read_json(prg)["geometry"]), project, interleaved=False)
regions = {}
for path in sorted(Path("Data/Regions").glob("*/region.yaml")):
    d = yaml.safe_load(path.read_text(encoding="utf-8-sig"))
    assert d["crs"]["horizontal"].startswith("EPSG:2180") and d["id"] == path.parent.name
    regions[d["id"]] = box(*(d["bbox"][k] for k in ("xmin","ymin","xmax","ymax")))
gap = city.difference(union_all(list(regions.values())))
pending = {}
for row in csv.DictReader((first/"plan.csv").read_text(encoding="utf-8-sig").splitlines()):
    rid = row["region"]
    tile = box(*bbox(int(row["i"]), int(row["j"])))
    if rid in regions:
        assert tile.equals(regions[rid])
    else:
        pending[rid] = tile
assert gap.difference(union_all(list(pending.values()))).area == 0
print(len(regions), sum(city.intersection(t).area > 0 for t in regions.values()), city.area, gap.area)
for rid, tile in pending.items():
    print(rid, gap.intersection(tile).area)

areas = {}
roads = []
streets = defaultdict(lambda: defaultdict(float))
factory = osmium.geom.WKBFactory()
major = {"trunk","motorway","primary","secondary","tertiary"}
classes = major | {"unclassified","residential","living_street","service","road","pedestrian","track","busway"}
extent = box(769000,583000,787000,603000)
for obj in osmium.FileProcessor(pbf).with_areas(osmium.filter.KeyFilter("boundary","place")).with_filter(
        osmium.filter.KeyFilter("boundary","place","highway")):
    name = obj.tags.get("name")
    if obj.is_area() and name and obj.tags.get("boundary") == "administrative" and (obj.tags.get("admin_level") in {"9","10","11"} or
                                    obj.tags.get("place") in {"suburb","quarter","neighbourhood"}):
        try:
            poly = transform(from_wkb(factory.create_multipolygon(obj)), project, interleaved=False)
        except RuntimeError:
            print("invalid area",obj.id,name)
            continue
        if poly.is_valid and poly.intersects(city):
            areas[name] = poly.intersection(city)
    kind = obj.tags.get("highway","").removesuffix("_link")
    if not obj.is_way() or kind not in classes or obj.tags.get("area") == "yes":
        continue
    pts = [(n.lon,n.lat) for n in obj.nodes if n.location.valid()]
    if len(pts)<2 or not any(22.9<x<23.4 and 52.96<y<53.26 for x,y in pts):
        continue
    line = LineString([project(*pt) for pt in pts])
    if not line.intersects(extent):
        continue
    roads.append((kind in major, line))
    if name and line.intersects(city):
        inside = line.intersection(city)
        if inside.length:
            streets[name]["city"] += inside.length
            for rid,tile in pending.items():
                streets[name][rid] += inside.intersection(tile).intersection(gap).length
print(len(roads),len(streets),len(areas),union_all(list(areas.values())).area)
for rid,tile in pending.items():
    print(rid, [n for n,p in areas.items() if p.intersection(tile).area],sum(v[rid]>0 for v in streets.values()))



def save(filename, rows):
    with (out/filename).open("w", newline="", encoding="utf-8-sig") as f:
        csv.writer(f,lineterminator="\n").writerows(rows)

def inventory(filename, values, unit):
    rows = [["nazwa","w_PRG_"+unit,"brak_"+unit,"status",*pending]]
    for n,v in sorted(values.items()):
        missing = sum(v[r] for r in pending)
        if missing > 0:
            status = "całość" if abs(v["city"]-missing)<1e-6 else "część"
            rows.append([n,round(v["city"],3),round(missing,3),status,*[round(v[r],3) for r in pending]])
    save(filename, rows)
    print(filename,len(rows)-1,sum(row[3]=="całość" for row in rows))
    return rows[1:]

districts = inventory("osiedla.csv",{
    n:dict(city=p.area,**{r:p.intersection(gap).intersection(t).area for r,t in pending.items()})
    for n,p in areas.items()}, "m2")
inventory("ulice.csv",streets,"m")
print("outside districts",gap.difference(union_all(list(areas.values()))).area)
print(sorted(areas))
save("pola.csv",[["rid","stan","xmin","ymin","xmax","ymax","PRG_m2"]]+[
    [r,"YAML" if r in regions else "plan 1",*t.bounds,round(city.intersection(t).area,3)]
    for r,t in (regions|pending).items() if city.intersection(t).area])

links = list(csv.DictReader(Path("Data/Streaming/route_links.bialystok-candidates.csv").read_text().splitlines()))
for i,(rid,tile) in enumerate(pending.items()):
    edges = [l for l in links if rid in (l["tile"],l["neighbor"])]
    neighbors = [l["tile"] if rid==l["neighbor"] else l["neighbor"] for l in edges]
    assert set(neighbors)=={r for r,t in (regions|pending).items() if r!=rid and tile.intersection(t).length>0}
    names = [row[0] for row in districts if row[4+i]]
    lines = [f"# {rid} — odbiór {i+1} z 5", "",
             "Kontynuacja planu 1. Sprawdź stan u właściciela pola przed wznowieniem. Nie zakładaj drugiego zlecenia.",
             "", "Osiedla OSM w luce PRG — "+", ".join(names)+".",
             f"Ulice w luce — {sum(v[rid]>0 for v in streets.values())} nazw. Długości w kolumnie tego ID w [wykazie](../ulice.csv).",
             "", "## route_links", "",
             "Pary z Data/Streaming/route_links.bialystok-candidates.csv. Bok dotyczy pierwszego ID. Sprawdź końce tras i legalność przejazdu przed wpisem lidera do route_links.yaml.", ""]
    lines += ["- {tile} ({side}) ↔ {neighbor} — {route_status}".format(**l) for l in edges]
    card = (first/"zadania"/(rid+".md")).read_text(encoding="utf-8-sig").split("\n",1)[1]
    card = card.replace("../PRZEPIS.md","../../"+first.name+"/PRZEPIS.md").replace("na mapie.","na mapie planu 1.")
    (out/"zadania"/(rid+".md")).write_text("\n".join(lines)+"\n"+card,encoding="utf-8")

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import LineCollection
from shapely import get_parts
from PIL import Image

fig = plt.figure(figsize=(12,10),facecolor="#fbfaf6")
ax = fig.add_axes([.025,.085,.745,.79])
ax.set_aspect("equal")
ax.axis("off")
active = {r:t for r,t in regions.items() if t.intersection(city).area}
frame = union_all(list(active.values())+list(pending.values())).bounds
ax.set_xlim(frame[0]-200,frame[2]+200)
ax.set_ylim(frame[1]-200,frame[3]+200)
for poly in get_parts(city):
    ax.fill(*poly.exterior.xy,color="#bde1da")
    ax.plot(*poly.exterior.xy,color="#102f43",lw=1.6,zorder=4)
for poly in get_parts(gap):
    ax.fill(*poly.exterior.xy,color="#ffbd77")
for main in [False,True]:
    ax.add_collection(LineCollection([line.coords for m,line in roads if m==main],
                      colors="#536473",linewidths=.65 if main else .25,alpha=.72 if main else .42))
for r,t in (active|pending).items():
    ax.plot(*t.exterior.xy,color="#547879",lw=.65)
for i,t in enumerate(pending.values(),1):
    ax.plot(*t.exterior.xy,color="#ac4117",lw=1.5,zorder=5)
    ax.text(t.centroid.x,t.centroid.y,str(i),ha="center",va="center",color="white",weight="bold",
            fontsize=14,bbox=dict(boxstyle="circle",fc="#a63612",ec="white"),zorder=6)

def label(x,y,s,size=12,c="#102f43",weight="normal"):
    fig.text(x,y,s,fontsize=size,color=c,weight=weight)

label(.045,.94,"Białystok   /   granice regionów",24,weight="bold")
label(.045,.903,"Plan 2     •     EPSG:2180     /     bok pola 2048 m     /     północ u góry     /     baza 8fd142d30")
label(.775,.81,"Granica miasta",14,weight="bold")
label(.775,.77,"■  36 pól z YAML",13,"#20756c","bold")
label(.775,.735,"■  5 pól planu 1",13,"#ac4117","bold")
label(.775,.705,"     bez YAML w bazie",11)
label(.775,.62,"Kolejność odbioru",14,weight="bold")
for i,name in enumerate(["Antoniuk","Piaski","Dojlidy Górne","Dojlidy–Solniczki","Starosielce–Klepacze"]):
    label(.775,.575-i*.042,f"{i+1}   {name}",12,"#923211")
label(.775,.294,"Luka w YAML",12)
label(.775,.25,"12,183 km²",19,weight="bold")
label(.775,.19,"Po planie 1",12)
label(.775,.146,"0 m²",19,weight="bold")
label(.045,.048,"Granica PRG © GUGiK     •     drogi © OpenStreetMap contributors, ODbL 1.0     •     Geofabrik 261108",10)
fig.savefig(out/"mapa-pokrycia.png",dpi=180)
with Image.open(out/"mapa-pokrycia.png") as im:
    im.resize((960,800),Image.Resampling.LANCZOS).save(out/"podglad.png")
