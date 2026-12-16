import csv,sys
from pathlib import Path
from PIL import Image
import numpy as np
p=Path(sys.argv[1])
b=p/"archive"
for mode, path in [("scene", b/"before.csv"), ("before", p/"before.csv"), ("cold", p/"cold.csv"), ("warm", p/"warm.csv"), ("after", p/"after.csv")]:
    rows=list(csv.DictReader(path.open()))
    assert len(rows)==1080
    for cam in ["all","polna","fields","above"]:
        x=[float(r["ms"]) for r in rows if cam=="all" or r["camera"]==cam]
        print(mode,cam,len(x),*np.round(np.percentile(x,[50,95,99]),4))
for weather in ["clear","overcast"]:
    sheet=Image.new("RGB",(960,540))
    for j,c in enumerate(["polna","fields","above"]):
        for i,(folder,mode) in enumerate([(b,"before"),(p,"before"),(p,"after")]):
            with Image.open(folder/f"{mode}-{weather}-{c}.png") as im:
                sheet.paste(im.resize((320,180),Image.Resampling.LANCZOS),(320*i,180*j))
    sheet.save(p/(weather+".png"))
