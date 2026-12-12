from photos import *
import csv
rows=json.loads((D/'summary.json').read_text('utf8'))
gallery=['''<!doctype html><html lang="pl"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Podlasie • kontrola referencji</title>
<style>body{font:16px/1.45 system-ui;background:#14222a;color:#edf5fa;max-width:1280px;margin:auto;padding:20px}a{color:#8fddf7}summary{cursor:pointer;padding:12px;border-top:1px solid #456}summary:hover{background:#234}div{display:grid;grid-template-columns:repeat(auto-fit,minmax(210px,1fr));gap:12px}figure{margin:0;background:#21323d;padding:8px;font-size:13px;overflow-wrap:anywhere}img{width:100%;height:160px;object-fit:contain}img.map{height:auto;max-width:850px;display:block;margin:auto}strong{color:#ffc86b}button{padding:9px;margin:6px;cursor:pointer}</style>
<h1>Podlasie • 183 regiony</h1><p>© OpenStreetMap contributors (ODbL) i GUGiK. Różowe punkty oznaczają osie głównych dróg, turkusowe kwadraty bramy, żółte przejazdy kolejowe, zielone okręgi miejsca wykonania zdjęć. Kliknij mapę, by otworzyć pełny rozmiar.</p>
<button onclick="filterRows(16)">Wszystkie</button><button onclick="filterRows(15)">Braki lokalne</button><button onclick="filterRows(1)">Bez zdjęć lokalnych</button>
<script>function filterRows(n){document.querySelectorAll('details').forEach(e=>e.hidden=Number(e.dataset.count)>=n)}</script>''']
report=['''# research-regiony-s25 · 12.12.2026

**Wynik częściowy.** W zakresie było 199 plików region.yaml. Wyłączono 13 bialystok-* i istniejące dw676-suprasl-01, -02 oraz -03. Przed badaniem pozostałe 183 regiony nie miały kart. Po badaniu mają 183 README, 183 manifesty i 183 mapy porównawcze.

[Galeria lokalna z filtrem braków](galeria.html) wymaga dostępu do Data/raw/refs/refs-*/. Kliknięcie zdjęcia otwiera źródło. Mapy kontrola.jpg są w tych samych katalogach co zdjęcia. Arkusze sheet0–5.jpg i edge.jpg można obejrzeć bez archiwum danych.

## Pokrycie i decyzje

- 2745 wpisów po 15 w każdym manifeście. Otworzono programowo wszystkie pliki i sprawdzono SHA-256. W obrębie każdego kafla jest 15 różnych sum. Łącznie 1974 unikatowe pliki, gdyż sąsiednie regiony korzystają też z tych samych ujęć kontekstowych.
- 1702 wpisy z pozycją w granicach kafla i 1043 spoza granic. 99 kafli ma 15 lokalnych zdjęć, 46 ma od 1 do 14, a 38 nie ma żadnego lokalnego zdjęcia. Brak zdjęć w próbie nie przesądza o braku pokrycia w serwisach. Pozycja z metadanych nie potwierdza kierunku ani tematu. Selekcja przestrzenna uwzględnia też detale, roślinność i wnętrza. Obejrzano próbkę 36 zdjęć, bez oceny wszystkich ujęć. Nie przenosić znaków firmowych do gry.
- 127 regionów ma obrys potencjalnego celu, 37 ma lokalną parę obiekt–brama. Odległość do geometrii obrysu przyciętej granicą kafla do 40 m jest WORKING_VALUE. Bliskość nie dowodzi połączenia. W pozostałych 146 kartach pokazano przykład poza kaflem. Ładunki są propozycjami do gry.
- **Dla lidera** — w galerii wybrać „Bez zdjęć lokalnych”, zacząć od luk DK65 i DW670. Potem uzupełnić 46 niepełnych kompletów, sprawdzić wjazdy zestawu i aktualność organizacji ruchu przy robotach S19. Nie traktować kart jako potwierdzenia gotowości do budowy tras.

## Metoda i granice porównania

© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright), ODbL 1.0, Data/raw/osm/podlaskie-261108.osm.pbf. Przycięto 15 912 rekordów do prostokątów EPSG:2180. Tabela grupuje odcinki według tagów, sumuje długości osi osobno dla obu jezdni. Kreska oznacza brak tagu. Pasy według lanes, maxspeed według surowego tagu. Węzły liczone po wspólnych współrzędnych bez analizy relacji zakazów skrętu. Rondo lub most może być podzielone na kilka rekordów. Listy pokazują do 6 przykładów skrzyżowań i do 10 obiektów na kategorię. Filtr OSM nie obejmuje wszystkich klas dróg, zależności czasowych ani całej sygnalizacji. Zero oznacza brak w wyciągu.

Źródło ortofotomap — [Główny Urząd Geodezji i Kartografii](https://www.geoportal.gov.pl/). 71 lokalnych rastrów i 112 odpowiedzi WMS, w tym 6 z warstwy StandardResolution. Daty nalotów UNVERIFIED. Na 179 kaflach próbkowano przekroje co 40 m od 12. metra linii, pomijając granice i krótkie fragmenty. Dla każdej strony w odległości 2–10 m szukano największej różnicy jasności na odcinku 2 m, po uśrednieniu wzdłuż drogi na 11 pozycjach. Progi WORKING_VALUE — kontrast ≥20/255 po obu stronach, asymetria ≥5 m różnicy odległości. Nie jest to pomiar szerokości ani błędu OSM. Wybrano przekrój o najwyższym słabszym kontraście z preferencją asymetrycznych. W 4 narożnikach oceniono fragment bez profilu.

Obejrzano po jednym kadrze 160 × 160 m na kafel. Na arkuszach różowe punkty pokazują wybraną linię OSM, czarne pola otoczenie poza kaflem. Opis rozbieżności dotyczy kadru, nie całej sieci. Ortofoto nie weryfikuje prawnych ograniczeń ani liczby pasów pod koronami drzew. Pełne mapy kontrola.jpg pokazują osie od tertiary wzwyż, łącznice i roboty, bramy, przejazdy i pozycje lokalnych zdjęć.

## Źródła i dowody

1505 wpisów Wikimedia Commons z licencją na stronie pliku, 1178 [KartaView](https://kartaview.org/landing/open-imagery), 54 z lokalnego archiwum Mapillary oraz 8 Panoramax. Użyto publicznych metadanych i archiwum projektu. Atrybucję oraz linki do warunków podano w każdym CSV. To materiał referencyjny. Zdjęcia i rastry pozostają poza Git. Pliki pośrednie wyszukiwania i roads.json pozostają lokalnie. Skrypty dokumentują pozyskanie i analizę. Weryfikacja gotowych danych nie wymaga ponownego pobrania.

[77 testów przeszło](testy.txt) — test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge. [Kontrola manifestów](kontrola.txt). Bez zmian w grze, bez Unity, build_world i renderów High clear/overcast. Nie kopiowano raportu poza dozwolony worktree.

## Lista regionów

W kolumnie „Brama” podano lokalną parę według kryterium odległości. Pozostałe zdjęcia do 15 są kontekstowe.

|Region|Zdjęcia lokalne|Brakuje|Obrysy celów|Brama|
|---|---:|---:|---:|---|''']
for k,n,g,c in rows:
 base='../../Data/raw/refs/refs-'+k+'/'
 path=Path('research/refs-'+k)
 assert (D/base/'kontrola.jpg').is_file()
 report.append(f"|[{k}](../../{path.as_posix()}/README.md)|{n}|{15-n}|{c}|{'tak' if g else '—'}|")
 gallery.append(f'<details data-count="{n}"><summary>{k} · {n}/15 lokalnych</summary><a href="{base}kontrola.jpg"><img class="map" loading="lazy" src="{base}kontrola.jpg" alt="{k}"></a><div>')
 for r in csv.DictReader((path/'manifest.csv').open(encoding='utf8')):
  r={key:html.escape(v) for key,v in r.items()}
  gallery.append(f"""<figure><a href="{r['strona']}"><img loading="lazy" src="{base}{r['plik']}" alt="{r['id']}"></a><figcaption><strong>{r['zakres']} · {r['od_środka_m']} m od środka</strong><br>{r['autor']} · {r['źródło']} · <a href="{r['warunki']}">{r['licencja']}</a></figcaption></figure>""")
 gallery.append('</div></details>')
(D/'galeria.html').write_text('\n'.join(gallery)+'</html>','utf8')
(D/'WYNIKI.md').write_text('\n'.join(report)+'\n','utf8')
