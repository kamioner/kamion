from PIL import Image,ImageOps,ImageDraw
import pathlib,csv,hashlib
a=pathlib.Path(__file__).parent
out=Image.new('RGB',(960,9*100))
files=set()
for k,f in enumerate(sorted(pathlib.Path('research/podlasie/miasteczka').glob('*/attribution.csv'))):
 rows=list(csv.DictReader(f.open(encoding='utf8')))
 print(f.parent.name,len(rows))
 for r in rows:
  p=f.parent/r['file']
  assert hashlib.sha256(p.read_bytes()).hexdigest()==r['sha256'] and r['sha256'] not in files
  i=len(files);files.add(r['sha256'])
  x=i%6*160;y=i//6*125
  out.paste(ImageOps.contain(Image.open(p),(160,105)),(x,y))
  ImageDraw.Draw(out).text((x,y+105),p.parent.name[:3]+p.stem)
out.save(a/'proof.jpg')
