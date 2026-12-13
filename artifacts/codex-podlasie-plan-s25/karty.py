from pathlib import Path
import numpy as np,shapely as s,csv
D=Path(__file__).parent
rows=list(csv.DictReader((D/'plan.csv').open(encoding='utf-8-sig')))
osm=np.load(D/'osm.npz',allow_pickle=True)
lines=s.from_wkb(osm['lines'][np.isin(osm['tags'][:,0],['19','S19'])])
prev=next(r for r in rows if r['id']=='bialystok-dojlidy-zabludowska')
def geom(r):return s.box(*map(int,r['bbox'].split()))
index=[]
for r in rows:
    n=int(r['priorytet'])
    if not 1<=n<=20:continue
    edge=geom(prev).intersection(geom(r))
    cross=s.get_coordinates(s.intersection(lines[s.intersects(lines,edge)],edge))
    assert edge.length==2048 and len(cross),r
    points=' / '.join(f'{x:.1f} {y:.1f}' for x,y in cross)
    rid=r['id']
    folder=D/'zadania'/f'{n:02}-tile-{rid}-s25'
    folder.mkdir(exist_ok=True,parents=True)
    x,y=geom(r).centroid.coords[0]
    index.append(f"{n}. [{rid}](zadania/{folder.name}/task.md) ← {prev['id']} · {r['osie_m']} m")
    (folder/'task.md').write_text(fr"""# tile-{rid}-s25 — Podlaskie, pole {n}/20

Przedłuż korytarz Białystok – Zabłudów – Bielsk Podlaski od szwu z {prev['id']}. Sprawdź każdy kierunek ruchu, ograniczenia ciężarowe i włączenia. {'Sprawdź połączenie z DW685.' if 'DW685' in r['osie_m'] else 'Sprawdź rozdział jezdni i łącznice S19.' if 'S19' in r['osie_m'] else 'Zachowaj ciągłość DK19 i dojazdy lokalne.'}

- Ustaw `$rid = '{rid}'`. Siatka ADR 0203 ({r['i']}, {r['j']}), EPSG:2180 bbox [{r['bbox']}], kotwica {x:g} {y:g}, wysokość z NMT PL-EVRF2007-NH. TERYT powiatów {r['powiat']}, gmin {r['gminy']}.
- OSM podlaskie-261108, przecięcia osi na szwie wejściowym E N [m] {points}. To miejsca kontroli, kierunek oraz legalność trasy sprawdź w grafie. Odcinki [m] {r['osie_m']}. Przykładowe ref/way {r['way']}.
- Drogi {r['km']} km, budynki około {r['budynki']} ({r['zrodlo']}, WORKING_VALUE). Wcześniejsze pola {r['wczesniej']}. Wszystkie szwy do odbioru {r['szwy']}.

## Wykonanie

1. Tylko własny worktree i gałąź od lidera. Czytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, ADR 0203 i 0166 oraz receptę artifacts/codex-bialystok-plan-s25/PRZEPIS.md jako wzór. Przed startem lider przydziela ADR, wpis rejestru, przypięte wejścia i prywatny staging. Potwierdź izolację derived i generated, komplet BDOT10k, NMT, orto i SHA. W razie braków zgłoś je liderowi. Bez zapisu do wspólnych cache.
2. Przez C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd wykonaj ingest z manifestem, build_region, pin NMT, route_endpoints.json, punkty QA i --check-route. Korzystaj z generatorów i authored_overrides. Bez Google Maps, Street View, Earth, marek i sekretów. Porównaj geometrię z ortofoto. Przy braku legalnego przebiegu oddaj log do decyzji o kaflu kontekstowym.
3. Przed build_world lub Unity wykonaj `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner tile-{rid}-s25`, w finally powtórz z -Release zamiast -Acquire. Wszystko na pierwszym planie. Wykonaj build_world --context --refresh-restrictions i export-route wg recepty. Sprawdź GIS, szwy, trasę bez kolizji, bbox, raster 8192², heightmapę 2049² i 64 chunki/tier. Uruchom przez wgpy.cmd -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py.
4. Import Win64 po uzgodnieniu z liderem, po sprawdzeniu PHONE_RUN, jeden proces Unity na projekt. High clear i overcast, przed jeśli istnieje baza i po, obejrzyj PNG. Zmierz przejazd przez szew wg docs/PERFORMANCE_BUDGETS.md (WORKING_VALUE High 5 GB VRAM, 256 MB tekstur). Bez importu oznacz odbiór playera jako oczekujący.

## Zakres oddania

Tylko Data/Regions/{rid}/, prywatne produkty tego ID, Data/SourceManifests/*{rid}*.json, przydzielony ADR i STATUS.md. Pliki wspólne integruje lider. Bez zmian ProjectSettings, Packages, asmdef, kasowania .meta, merge i push. Po każdym kroku WIP i STATUS.md z następną komendą. Oddaj artifacts/tile-{rid}-s25/WYNIKI.md z SHA, czasem, rozmiarami, pomiarami, logami testów, szwami, wyjątkami i dowodami QA.
""",encoding='utf8')
    prev=r
assert len(index)==20
(D/'zadania.md').write_text('# Kolejność zleceń i długości osi OSM\n\n'+'\n'.join(index)+'\n',encoding='utf8')


