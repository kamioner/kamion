"""Odtwarza lokalne plansze z manifestu. Bez argumentów działa offline."""
import csv
import html
import subprocess
import sys
import time
from pathlib import Path

base = Path('Data/raw/refs/refs-pojazdy')
base.mkdir(parents=True, exist_ok=True)
manifest = Path(__file__).with_name('manifest.csv')
with manifest.open(encoding='utf-8-sig') as source:
    rows = list(csv.DictReader(source))
assert len({r['sha1_oryginału'] for r in rows}) == len(rows)
assert len({r['id'] for r in rows}) == len(rows)
cards = ['<meta charset="utf-8"><title>Referencje pojazdów</title>',
         '<style>body{background:#eee;font:14px system-ui}figure{display:inline-block;vertical-align:top;width:250px;margin:6px;padding:8px;background:white;overflow-wrap:anywhere}img{width:100%;height:170px;object-fit:contain}</style>']
last = None
for row in rows:
    assert all(row[k] for k in ('autor','licencja','url','temat','licencja_url'))
    key = row['id']
    assert key.isalnum()
    path = base / (key+'.jpg')
    if not path.exists() and '--fetch' in sys.argv:
        assert row['miniatura'].startswith('https://thumb.wikimedia.org/')
        time.sleep(1)
        data = subprocess.check_output(['curl.exe','-fsS','--retry','3','--max-time','40',
            '-A','KamionReferenceStudy/1.0 (Wikimedia Commons research)',row['miniatura']])
        assert data.startswith(b'\xff\xd8')
        path.write_bytes(data)
    assert path.read_bytes().startswith(b'\xff\xd8'), key
    r = {k: html.escape(v) for k,v in row.items()}
    if last != r['detal']:
        last = r['detal']
        cards.append(f"<h2>{r['temat']} · {last}</h2>")
    cards.append(f"""<figure><a href="{r['url']}"><img src="{key}.jpg" alt="{key}">{key}</a>
        {r['autor']} <a href="{r['licencja_url']}">{r['licencja']}</a> {r['atrybucja']}</figure>""")
(base/'index.html').write_text('\n'.join(cards),encoding='utf-8')
for group,minimum in [('ciągnik',40),('kabina',30),('naczepa',30),('Białystok',30)]:
    count = sum(r['temat']==group for r in rows)
    print(group,count)
    assert count >= minimum
