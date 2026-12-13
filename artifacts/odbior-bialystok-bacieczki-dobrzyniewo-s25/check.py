from pathlib import Path
import json,csv,hashlib
from tools.worldgen.terrain import mosaic_nodes,encode_u16
from PIL import Image,ImageDraw
a=Path(__file__).parent
tile="bialystok-bacieczki-dobrzyniewo"
r=Path("Data/Regions")/tile
ref=Path("research/refs-"+tile)
read=lambda p:json.loads(p.read_bytes())
g=read(r/"roads.graph.json")
t=read(r/"terrain.json")
x,y,X,Y=t["bbox"]
sheets=[]
for f in Path("Data/raw/gugik/").glob("*/**/*.asc"):
 if "nmt" not in str(f).lower() or "2025" not in str(f):continue
 with f.open() as stream:
  w,h,u,v=[float(next(stream).split()[1]) for _ in range(4)]
 if u<=X and v<=Y and u+w>x and v+h>y:sheets.append(f)
print([f.name for f in sheets])
z=encode_u16(mosaic_nodes(sheets,t["bbox"]))[0].tobytes()
print("NMT",len(z),hashlib.sha256(z).hexdigest())
if hashlib.sha256(z).hexdigest()==t["sha256_r16"]:(a/"heightmap_2049.r16").write_bytes(z)
route=read(r/"route_start.json")
print("route",route["length_m"],len(route["points_en"]),list(dict.fromkeys(route["edge"])))
for side,other in zip("SEWN",["bialystok-knyszynska","bialystok-bacieczki-polnoc","dk65-02",None]):
 ns=read(r.parent/other/"roads.graph.json")["nodes"] if other else []
 for n in g["nodes"]:
  if not n.get("boundary") or dict(S=n["y"]==y,E=n["x"]==X,W=n["x"]==x,N=n["y"]==Y)[side]==False:continue
  matches=[m for m in ns if (n["x"],n["y"])==(m["x"],m["y"])]
  print(side,n["id"],n["x"],n["y"],other,[(m["id"],round(n["z_terrain"]-m["z_terrain"],3) if m.get("z_terrain")!=None else None) for m in matches])
for row in csv.DictReader((ref/"manifest.csv").open(encoding="utf-8-sig")):
 if not row["id"].startswith("O"):continue
 im=Image.open(ref/row["plik"]).convert("RGB").resize((480,480))
 pair=Image.new("RGB",(960,480));pair.paste(im)
 d=ImageDraw.Draw(im)
 def pt(p):return (240+4*(p[0]-float(row["E"])),240-4*(p[1]-float(row["N"])))
 for e in g["edges"]:d.line([pt(p) for p in e["geometry"]],"cyan",2)
 d.line([pt((u+771851,v+598271)) for u,v in route["points_en"]],"yellow",3)
 pair.paste(im,(480,0));pair.save(a/(row["id"]+".png"))

