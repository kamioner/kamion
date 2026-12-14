"""Run from repository root. Coordinates transcribed from GUGiK foto.jpg labels."""
import json
from pathlib import Path
from PIL import Image, ImageDraw

out = Path(__file__).parent
tile = Path("Data/Regions/bialystok-antoniuk")
photo = Image.open("research/refs-bialystok-antoniuk/foto.jpg")
edges = json.loads((tile/"roads.graph.json").read_bytes())["edges"]
route = json.loads((tile/"route_start.json").read_bytes())["points_en"]
centres = [(775430,593195),(775080,593190),(775335,593340),
           (775546,593620),(776732,593728),(776462,593485),
           (775472,594837),(775836,594153),(776378,594413),
           (776533,594939),(775422,593740),(776780,593575)]
for i,(e,n) in enumerate(centres):
    if i%3 == 0:
        page = Image.new("RGB",(640,960))
    x,y = i%3*320,i//3*320
    a = photo.crop((x,y,x+320,y+320))
    b = a.convert("L").convert("RGB").point(lambda v:v*.58)
    d = ImageDraw.Draw(b)
    def draw_line(points,color,width):
        d.line([(160+(p[0]-e)*320/120,160-(p[1]-n)*320/120) for p in points],
               fill=color,width=width)
    for edge in edges:
        draw_line(edge["geometry"],"#64e6ff",2)
    draw_line([(775947+x,594175+y) for x,y in route],"#ffaf23",4)
    d.rectangle((0,0,180,18),fill="black")
    d.text((4,2),"GIS / OSM + route_start",fill="white")
    page.paste(a,(0,i%3*320))
    page.paste(b,(320,i%3*320))
    if i%3 == 2:
        page.save(out/f"gis-{i//3}.png")
