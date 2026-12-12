"""Kadry do odbioru tras. Uruchom z korzenia repo przez wgpy.cmd."""
import json
from pathlib import Path
from contextlib import ExitStack
import yaml
import rasterio
from rasterio.merge import merge
from PIL import Image

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def collect(path):
    tile = path.parent.name
    origin = yaml.safe_load((path.parent / "region.yaml").read_text("utf8"))["origin"]
    route = read(path)
    graph = read(path.parent / "roads.graph.json")
    edges = {e["id"]: e for e in graph["edges"]}
    degree = {n["id"]: n["degree"] for n in graph["nodes"]}
    ids = route["edge"]
    points = route["points_en"]
    def rank(i, center):
        e = edges[ids[i]]
        a = e["attrs"]
        score = 0
        if ids[i] != ids[i-1]:
            score = max(degree[e["from"]],degree[e["to"]])
        if "bridge" in a or a.get("junction",{}).get("v") == "roundabout":
            score += 5
        return score - 5 * abs(i-center)/len(points)
    manifest = sorted(Path("Data/SourceManifests").glob("*orto*"+tile+".json"))[0]
    out = Path("research") / ("refs-"+tile) / "extra"
    out.mkdir(parents=True,exist_ok=True)
    lines = [f"# {tile} — zdjęcia lotnicze w kolejności przejazdu","",
        "Północ u góry. Środek w EPSG:2180, indeks od zera w `route_start.json`. Kadry mogą obejmować sąsiedni kafel. Przejezdność zestawem i treść znaków UNVERIFIED.",
        "", "Źródło danych: Główny Urząd Geodezji i Kartografii ([Geoportal, ORTO](https://www.geoportal.gov.pl/pl/dane/ortofotomapa-orto/)). Bezpłatne pobieranie i dowolne wykorzystanie. Wycięcie RGB, zapis JPEG. Tylko do porównań poza grą.",
        f"Arkusze i SHA-256 źródeł w [manifeście](../../../{manifest.as_posix()}). Nazwy i geometria dróg © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0.",
        ""]
    with ExitStack() as stack:
        sheets = [(stack.enter_context(rasterio.open(f["local_path"])),f) for f in read(manifest)["files"]]
        sheets = [(stack.enter_context(rasterio.vrt.WarpedVRT(s,src_crs="EPSG:2180",crs="EPSG:2180")),f) if s.crs.to_epsg()!=2180 else (s,f) for s,f in sheets]
        for j,frac in enumerate([.17,.5,.83],1):
            c = len(points)*frac
            w = len(points)*.135
            i = max(range(max(1,round(c-w)),round(c+w)),key=lambda k:rank(k,c))
            x,y = [round((v+origin[key])*4)/4 for v,key in zip(points[i],"xy")]
            half = [30,60,24][j-1] if route["length_m"]<100 else 96
            bounds = x-half,y-half,x+half,y+half
            used = [(s,f) for s,f in sheets if not rasterio.coords.disjoint_bounds(bounds,s.bounds)]
            arr,_ = merge([s for s,f in used],bounds=bounds,res=.25,indexes=[1,2,3],nodata=0)
            img = Image.fromarray(arr.transpose(1,2,0))
            file = f"{j:02}.jpg"
            img.save(out/file,quality=91)
            e = edges[ids[i]]
            a = e["attrs"]
            name = a.get("name",a.get("ref",a["highway"]))["v"]
            lines += [f"## [{file}]({file}) — {name}", "", f"Punkt {i} · E {x} · N {y} · bok {2*half} m · [OSM {e['osm_way']}](https://www.openstreetmap.org/way/{e['osm_way']})", ""]
            lines += [f"- [{f['godlo']}]({f['url']}) · {f['akt_data']}" for s,f in used]+[""]
    (out/"SOURCES.md").write_text("\n".join(lines),encoding="utf8")

if __name__ == "__main__":
    for p in sorted(Path("Data/Regions").glob("*/route_start.json")):
        if p.parent.name.startswith(("bialystok-","dw676-")):
            collect(p)

