import csv,json,math
from pathlib import Path
from PIL import Image,ImageDraw
out=Path(__file__).parent
tile="bialystok-dojlidy-gorne"
refs=Path("research")/("refs-"+tile)
region=Path("Data/Regions")/tile
def read(name):
    return json.loads((region/name).read_text(encoding="utf8"))
edges=read("roads.graph.json")["edges"]
rows=list(csv.DictReader((refs/"manifest.csv").open(encoding="utf-8-sig")))
cams=read("control_cameras_place.authored.json")["cameras"]
sheet=Image.new("RGB",(960,4*266),"#101e29")
for i,row in enumerate(rows[:32]):
    x,y=i%4*240,i%8//4*240
    ref=Image.open(refs/f"kadry-{1+i//8}.jpg").crop((x,y,x+240,y+240))
    def xy(e,n):
        return (120+(e-float(row["E"]))*240/128,120-(n-float(row["N"]))*240/128)
    overlay=ref.copy()
    draw=ImageDraw.Draw(overlay)
    for edge in edges:
        draw.line([xy(*p) for p in edge["geometry"]],"cyan",2)
    for camera in cams:
        e,n=camera["pos_en"]
        u,v=xy(e+782091,n+588031)
        angle=math.radians(camera["heading_deg"])
        draw.line((u,v,u+34*math.sin(angle),v-34*math.cos(angle)),"yellow",4)
        draw.ellipse((u-5,v-5,u+5,v+5),"red","white")
    x,y=i%2*480,i%8//2*266
    sheet.paste(ref,(x,y+24))
    sheet.paste(overlay,(x+240,y+24))
    ImageDraw.Draw(sheet).text((x+5,y+5),row["id"]+"   GUGiK ORTO                                      + OSM / kamera",fill="white")
    if i%8==7:
        sheet.save(out/f"pary-{1+i//8}.png")
from shapely.geometry import LineString,Point
for cam in cams:
    e,n=cam["pos_en"]
    p=Point(e+782091,n+588031)
    dist,way,line=min((l.distance(p),edge["osm_way"],l) for edge in edges for l in [LineString(edge["geometry"])])
    q=line.interpolate(line.project(p))
    print(cam["id"],way,round(dist,2),round(q.x-782091,2),round(q.y-588031,2))
