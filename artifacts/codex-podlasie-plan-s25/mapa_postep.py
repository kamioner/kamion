"""Mapa postępu Podlasia (lider s25, 19.12): zbudowane kafle vs plan. Na bazie mapa.py."""
from pathlib import Path
import numpy as np, shapely as s, pyogrio.raw as raw, csv, datetime
from PIL import Image, ImageDraw, ImageFont
D = Path(__file__).parent
R = D.parents[1]
rows = list(csv.DictReader((D / 'plan.csv').open(encoding='utf-8-sig')))
osm = np.load(D / 'osm.npz', allow_pickle=True) if (D / 'osm.npz').exists() else None
im = Image.new('RGB', (1690, 2000), '#faf8f1')
g = ImageDraw.Draw(im)
def pt(x, y): return round((x - 672000) * .0074) + 65, round((735000 - y) * .0074) + 140
def label(x, y, t, z=22, b=False):
    g.text((x, y), t, font=ImageFont.truetype('arialbd.ttf' if b else 'arial.ttf', z), fill='#142f39', stroke_width=2, stroke_fill='#faf8f1')
def built(i):
    return (R / 'Data' / 'Regions' / i / 'build_manifest.json').exists()
C = {'zrobione': '#238673', 'etap12_brak': '#fa6551', 'etap3': '#e5e6df', 'ktl': '#99bed9'}
ktl = R.parent / 'nonexistent'
ktl_dir = Path('F:/kamion-archiwum/ktl-podlasie')
n = {'zrobione': 0, 'etap12_brak': 0, 'etap3': 0, 'ktl': 0}
for r in rows:
    a, b, c, d = map(int, r['bbox'].split())
    if built(r['id']): k = 'zrobione'
    elif ktl_dir.exists() and (ktl_dir / (r['id'] + '.ktl')).exists(): k = 'ktl'
    elif int(r['etap']) in (0, 1, 2): k = 'etap12_brak'
    else: k = 'etap3'
    n[k] += 1
    g.rectangle([pt(a, d), pt(c, b)], C[k])
for line, t in (zip(s.from_wkb(osm['lines']), osm['tags']) if osm is not None else []):
    if t[1] in ('motorway', 'primary', 'trunk', 'secondary'):
        g.line([pt(*p) for p in line.coords], '#293c47' if t[0] else '#929896', 2 if t[0] and len(t[0]) < 3 else 1)
for name in [x for x in ['pow', 'woj'] if (D / (x + '.xml')).exists()]:
    a = raw.read(D / (name + '.xml'))
    for code, geom in zip(a[3][1], a[2]):
        if code.startswith('20'):
            for poly in s.get_parts(s.from_wkb(geom)):
                g.line([pt(*p) for p in poly.exterior.coords], '#536871' if name == 'pow' else '#102d3a', 1 if name == 'pow' else 4)
cent = {}
for r in rows:
    if r['centrum'] and r['centrum'] not in cent:
        a, b, c, d = map(int, r['bbox'].split()); cent[r['centrum']] = ((a + c) / 2, (b + d) / 2)
for nm, (x, y) in cent.items():
    if True:
        u, v = pt(float(x), float(y))
        g.ellipse((u - 6, v - 6, u + 6, v + 6), '#132537', 'white')
        label(u + 9, v - 26, nm, 23, True)
tot = len(rows)
label(55, 28, 'Podlaskie   /   postęp świata gry', 44, True)
label(56, 88, f'stan {datetime.datetime.now():%d.%m.%Y %H:%M}    •    pole 2048 × 2048 m    •    zbudowane {n["zrobione"]} z {tot} pól ({100*n["zrobione"]/tot:.1f}%)')
leg = [('zrobione', f'Zbudowane ({n["zrobione"]})'), ('etap12_brak', f'Etap 1–2, brak ({n["etap12_brak"]})'),
       ('ktl', f'Etap 3 KTL gotowy ({n["ktl"]})'), ('etap3', f'Etap 3 do zrobienia ({n["etap3"]})')]
for i, (k, t) in enumerate(leg):
    g.rectangle((1240, 480 + i * 55, 1274, 514 + i * 55), C[k])
    label(1290, 484 + i * 55, t)
g.line((1240, 740, 1388, 740), 'black', 5)
label(1240, 757, '20 km')
label(55, 1950, '© OpenStreetMap contributors (ODbL)   •   GUGiK, Państwowy Rejestr Granic   •   lider s25')
out = R / 'artifacts' / 'lead-s25' / 'mapa-postep.png'
im.save(out)
print(out, n, tot)
