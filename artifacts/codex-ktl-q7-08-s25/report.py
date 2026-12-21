import csv
from pathlib import Path
from PIL import Image,ImageChops,ImageStat
here=Path(__file__).resolve().parent
base=Path("../../../artifacts/codex-ktl-q6-odbior-s25")
for p in [base/"drive",here/"before/drive",here/"cold",here/"drive",here/"repeat1",here/"repeat2"]:
 def rows(name):return list(csv.DictReader((p/(name+".csv")).open()))
 frames=rows("frames")
 ms=sorted(float(f["ms"]) for f in frames)
 print(p,len(ms),[ms[int((len(ms)-1)*q)] for q in [.5,.95,.99,1]],max(int(f["allocated_bytes"]) for f in frames)/2**20)
 print((p/"gate.txt").read_text(),(p/"stream.txt").read_text())
 if (p/"steps.csv").exists():
  steps=rows("steps")
  for phase in sorted(set(f["phase"] for f in steps)):
   costs=[float(f["ms"]) for f in steps if f["phase"]==phase]
   print(phase,len(costs),max(costs),sum(t>4 for t in costs),round(sum(costs),2))
with (here/"visual.csv").open("w",newline="") as out:
 w=csv.writer(out)
 w.writerow(["file","camera_equal","mean_abs_rgb_8bit"])
 for name,old in [("photos",base/"fixed/photos"),("seams",base/"seams")]:
  new=here/name
  paths=sorted(new.glob("*.png"))
  def cameras(p):return {s.split()[0]:s for file in ("cameras.txt","road.txt") if (p/file).exists() for s in (p/file).read_text().splitlines() if s.strip()}
  a,b=cameras(old),cameras(new)
  print(name,len(paths),len(a),len(b),a==b)
  for weather in ("clear","overcast"):
   subset=[p for p in paths if weather in p.name]
   sheet=Image.new("RGB",(960,135*((len(subset)+1)//2)))
   for i,p in enumerate(subset):
    pair=[Image.open(f).convert("RGB") for f in (old/p.name,p)]
    delta=ImageStat.Stat(ImageChops.difference(*pair))
    w.writerow([p.name,p.name in a and a[p.name]==b.get(p.name),sum(delta.mean)/3])
    for j,img in enumerate(pair):
     sheet.paste(img.resize((240,135)),((2*(i%2)+j)*240,(i//2)*135))
   sheet.save(here/(name+"-"+weather+".png"))
