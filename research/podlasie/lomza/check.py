import csv, hashlib
from pathlib import Path
from PIL import Image, ImageDraw

d = Path(__file__).parent
a = Path('artifacts/research-podlasie-lomza-s25')
a.mkdir(parents=True, exist_ok=True)
def table(name):
    with (d/name).open(encoding='utf8') as f:
        return list(csv.DictReader(f))

rows = table('attribution.csv')
assert len(rows) == len({r['sha256'] for r in rows}) == 25
assert {r['file'] for r in rows} == {f.name for f in d.glob('*.jpg')}
sheet = Image.new('RGB',(950,850),'#152735')
for i,r in enumerate(rows):
    f = d/r['file']
    assert hashlib.sha256(f.read_bytes()).hexdigest() == r['sha256']
    assert r['author'] and r['source_url'].startswith('https://')
    assert r['license'] in ('CC BY 3.0','CC BY-SA 2.5','CC BY-SA 3.0','CC BY-SA 4.0') or r['license'].startswith('GUGiK open data')
    with Image.open(f) as im:
        im.thumbnail((186,148))
        x,y = i%5*190,i//5*170
        sheet.paste(im,(x,y))
        ImageDraw.Draw(sheet).text((x+4,y+149),f.stem,fill='white')
sheet.save(a/'przeglad.jpg',quality=90)
assert len(table('limits.csv')) == 21
for row in table('typologia.csv'):
    for ref in row['reference'].split('|'):
        assert (d/(ref+'.jpg')).exists()
print('OK: 25 JPEG, SHA-256, licencje, 21 odcinków, odnośniki typologii')
