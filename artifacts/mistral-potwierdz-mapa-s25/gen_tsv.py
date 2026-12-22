import csv, os
OUT = os.path.dirname(os.path.abspath(__file__))
R = []
def row(ranga, rid, waga, zrodlo, plik, linia, werdykt, cytat, wgrze, oferty, grupa, naprawa, plikfix, uwagi):
    R.append([ranga, rid, waga, zrodlo, plik, linia, werdykt, cytat, wgrze, oferty, grupa, naprawa, plikfix, uwagi])

row(10,'grok-zk-00-s25 r2','P1','zk-00','Data/Regions/bialystok-antoniuk/roads.graph.json','w166604066:1780430418-1780430413',
 'POTWIERDZONE','krawędź: maxspeed=50 src=default, brak maxspeed:backward; roadgraph.py:195-199 zapisuje backward tylko gdy tag liczbowy w tags; gra czyta tylko maxspeed (RegionImporter.cs:176: r.RouteLimits = Arr(route.Get("maxspeed_kmh")))',
 'TAK (dane kafla; kafel candidate, poza d67)','NIE','GR-C tag kierunkowy maxspeed:backward nie dochodzi do grafu/HUD',
 'dopisać maxspeed:backward=20 na krawędzi (authored_overrides) albo poprawić ingest tagu; osobno GPS czytać limit kierunkowy','tools/worldgen/roadgraph.py + Data/Overrides','stan OSM po dacie PBF: UNVERIFIED (wg README research)')
row(10,'grok-zk-00-s25 r3','P1','zk-00','Data/Regions/bialystok-antoniuk/roads.graph.json','w27755080:*',
 'POTWIERDZONE','wszystkie 3 krawędzie w27755080: maxspeed=50 src=default; streetscape_qa antoniuk: osm_signs.placed B-33_40=1 (z węzła)',
 'TAK (kafel candidate)','NIE','GR-B tag węzła (traffic_sign/maxspeed) nie propagowany na krawędzie',
 'przenieść maxspeed=40 z węzła 3027579177 na odcinek w27755080 (kierunek forward) przy rebuildzie','tools/worldgen/roadgraph.py (build) + rebuild kafla','')
row(10,'grok-zk-00-s25 r4','P1','zk-00','Data/Regions/bialystok-bacieczki-dobrzyniewo/roads.graph.json','w903821416, w76084099, w903821418',
 'POTWIERDZONE','3 krawędzie: lanes={v:1,src:osm}, oneway={v:no,src:default} — alternating z PBF zgubione; route_start.json kafla zawiera te 3 krawędzie',
 'TAK (kafel candidate)','NIE','GR-D oneway=alternating odrzucone w edge_attrs',
 'dodać case ow=="alternating" w edge_attrs (roadgraph.py:153-162) i nie prowadzić ruchu dwukierunkowego naraz','tools/worldgen/roadgraph.py','stan OSM API po 20.11.2026: UNVERIFIED')
row(11,'grok-zk-00-s25 r5','P2','zk-00','Data/Regions/bialystok-bacieczki-lence/buildings.geojson + generated/roads_qa.json','bdot:7580db11-...; w208555568',
 'POTWIERDZONE','własny pomiar (jak w dowodzie): min odległość obrysu od osi w208555568 = 1.930 m < 3.0 m (pas 6.0) — nachodzenie',
 'TAK (kafel candidate)','NIE','GR-E budynek nachodzi na pas drogowy (brak clippingu do korytarza)',
 'zwęzić pas w208555568 do śladu albo odsunąć krawędź jezdni od obrysu BDOT przy generacji','tools/worldgen/buildings.py (lub etap szerokości pasa w roads/)','pomiar odtworzony: 1.930 m')
row(10,'grok-zk-00-s25 r6','P1','zk-00','Data/Regions/bialystok-bacieczki-polnoc/roads.graph.json','w207644827, w272709645, w562324299',
 'POTWIERDZONE','3 krawędzie: highway=living_street, maxspeed=50 src=default; roadgraph.py:192: a["maxspeed"] = _a(50, "default", "low") — brak case living_street; built_up.py:112-113 daje 20',
 'TAK (kafel candidate)','NIE','GR-A living_street bez maxspeed dostaje default 50 zamiast 20',
 'w edge_attrs: hw==living_street bez tagu maxspeed → maxspeed=20 src=derived; potem rebuild kafli + znak D-40 w furniture.py','tools/worldgen/roadgraph.py (+ tools/worldgen/streetscape/furniture.py)','QA: speed_signs=4 (same B-33_40), D-40 count=0')
row(11,'grok-zk-02-s25 r2','P1','zk-02','Data/Regions/bialystok-dojlidy-gorne/roads.graph.json','6 way living_street',
 'POTWIERDZONE','krawędzie w700408655/679/688/689, w1305906524, w1441743216: living_street, maxspeed=50 src=default; QA: speed_signs=11, tylko B-33_70, D-40=0',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A)','tools/worldgen/roadgraph.py','')
row(11,'grok-zk-02-s25 r3','P1','zk-02','Data/Regions/bialystok-dojlidy-izabelin/roads.graph.json','4 way living_street',
 'POTWIERDZONE','w208415203, w538821291, w538821293 (x2), w663930936: living_street, ms=50/default; QA speed_signs=4, D-40=0',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A)','tools/worldgen/roadgraph.py','')
row(11,'grok-zk-02-s25 r4','P1','zk-02','Data/Regions/bialystok-dojlidy-kolonia/roads.graph.json','w279864421, w280926066',
 'POTWIERDZONE','obie krawędzie: living_street, ms=50/default; QA speed_signs=30, D-40=0',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A)','tools/worldgen/roadgraph.py','')
row(11,'grok-zk-02-s25 r5','P2','zk-02','Data/Regions/bialystok-dojlidy-kolonia/buildings.geojson + roads_qa','bdot:2BE4B431-...; w210283792',
 'POTWIERDZONE','pomiar: min dist obrys–oś = 0.765 m < 3.0 (pas 6.0)',
 'TAK (kafel candidate)','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','pomiar odtworzony: 0.765 m')
row(11,'grok-zk-02-s25 r6','P2','zk-02','Data/Regions/bialystok-dojlidy-kolonia/buildings.geojson + roads_qa','bdot:1a244a0e-...; w210367050',
 'POTWIERDZONE','pomiar: min dist = 2.025 m < 3.0 (pas QA 6.0; graf width=3.0 src=bdot10k)',
 'TAK (kafel candidate)','NIE','GR-E','zostać przy szerokości BDOT 3 m na w210367050 albo odsunąć krawędź pasa','tools/worldgen/buildings.py / roads','pomiar odtworzony: 2.025 m')
row(10,'grok-zk-02-s25 r7','P1','zk-02','Data/Regions/bialystok-dojlidy-solniczki/roads.graph.json','10 way living_street (16 krawędzi)',
 'POTWIERDZONE','wszystkie 16 krawędzi tych way: living_street, ms=50/default; QA solniczki speed_signs=0, D-40=0',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A)','tools/worldgen/roadgraph.py','')
row(10,'grok-zk-02-s25 r8','P1','zk-02','Data/Regions/bialystok-dojlidy-solniczki/generated/streetscape_qa.json + route_start.json','w1527541346:13920170968-13920170967',
 'POTWIERDZONE','graf: ms=30 src=osm (len 69.3), sąsiednie w1527541345/47 ms=50/osm; route_start: 50→30 (indeksy 908-942)→50; QA: speed_signs=0, B-33_30 count=0',
 'TAK (kafel candidate; trasa startowa tego kafla)','NIE','GR-G znak B-33 dla limitu w środku łańcucha QA',
 'postawić B-33_30 na obu końcach w1527541346 i znak końca przy powrocie do 50 (reguła speed_signs próbkuje 30 m od końca łańcucha)','tools/worldgen/streetscape/furniture.py','oznakowanie w terenie: UNVERIFIED')
row(11,'grok-zk-02-s25 r9','P2','zk-02','Data/Regions/bialystok-dojlidy-solniczki/buildings.geojson + roads_qa','osm:way/1107530057; w256312493',
 'POTWIERDZONE','pomiar: min dist = 2.268 m < 3.0 (pas 6.0)',
 'TAK (kafel candidate)','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','pomiar odtworzony: 2.268 m')
row(1,'grok-zk-04-s25 r2','P1','zk-04','Data/Regions/bialystok-kleeberga/roads.graph.json','w308701554 (węzły 3144095647, 3144095882)',
 'POTWIERDZONE','wszystkie 4 krawędzie w308701554: ms=50 src=default; QA kleeberga: osm_signs.placed B-33_40=2 (z węzłów) — znak stoi, atrybut odcinka 50',
 'TAK (kafel w d67 i na ofertach jezewo-materialy/jezewo-powrot)','TAK','GR-B tag węzła nie propagowany na krawędzie',
 'zapisać maxspeed=40 na w308701554 między węzłami (kierunki forward/backward) przy rebuildzie','tools/worldgen/roadgraph.py (build) + rebuild bialystok-kleeberga','HUD trasy startowej zostaje 70 (route_start), poza nią dane odcinka 50')
row(2,'grok-zk-04-s25 r3','P1','zk-04','Data/Regions/bialystok-kleeberga/roads.graph.json','13 way living_street',
 'POTWIERDZONE','każda krawędź tych 13 way: living_street, ms=50/default; dwa inne living_street kafla (w1253329675, w242987886) mają ms=20/osm; QA: D-40 count=0',
 'TAK (kafel w d67 i na ofertach jezewo)','TAK','GR-A living_street default 50',
 'j.w. (GR-A): maxspeed=20 src=derived dla living_street bez tagu + D-40','tools/worldgen/roadgraph.py (+ furniture.py)','')
row(11,'grok-zk-06-s25 r2','P1','zk-06','Data/Regions/bialystok-pieczurki/roads.graph.json','węzły 3025251638, 3025309947, 3025386350; w208050479, w231618914, w29315391',
 'POTWIERDZONE','w całym roads.graph.json kafla: 0 krawędzi z kluczem hgv; w208050479 ma ms=40/osm (z way), więc tylko zakaz B-5 z węzłów ginie; build_route_graph.py czyta hgv tylko z atrybutu krawędzi',
 'TAK (kafel candidate)','NIE','GR-B tag węzła hgv=no nie propagowany na krawędzie',
 'przenieść hgv=no + maxgvweightrating:hgv=3.5 z 3 węzłów na właściwe kierunki odcinków i wystawić B-5','tools/worldgen/roadgraph.py (build) + rebuild kafla','QA pieczurki: B-5 count=0, B-33_40=2')
row(11,'grok-zk-06-s25 r3','P2','zk-06','Data/Regions/bialystok-pieczurki/roads.graph.json','w29315391:299848974-322526491; węzeł 3025386351',
 'POTWIERDZONE','krawędź: ms=50 src=default (oneway=yes/osm); sąsiednie Wyspiańskiego/Moniuszki ms=40/osm; QA: B-33_40=2',
 'TAK (kafel candidate)','NIE','GR-B','j.w. (GR-B): maxspeed=40 z węzła na odcinek forward','tools/worldgen/roadgraph.py (build)','')
row(11,'grok-zk-06-s25 r4','P2','zk-06','Data/Regions/bialystok-pieczurki/roads.graph.json','w208050456:2183458413-2183458414',
 'POTWIERDZONE','krawędź: living_street osm, access=no osm, ms=50 default',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A), bez otwierania access=no','tools/worldgen/roadgraph.py','')
row(10,'grok-zk-07-s25 r2','P1','zk-07','Data/Regions/bialystok-starosielce-klepacze/roads.graph.json','w301402564, w378302106, w531714162, w840181929',
 'POTWIERDZONE','4 krawędzie: living_street, ms=50/default; QA speed_signs=0, D-40=0',
 'TAK (kafel candidate)','NIE','GR-A','j.w. (GR-A)','tools/worldgen/roadgraph.py','')
row(12,'grok-zp-00-s25 r2','P1','zp-00','Data/Regions/podlaskie-059-089/roads.graph.json','693764.78, 572940.99',
 'POTWIERDZONE','graf kafla: {motorway 8, motorway_link 3, secondary 4, service 3} — brak dróg zbiorczej/lokalnej/głównej z BDOT powiatu 1415',
 'NIE (kafel podlaskie poza region_catalog — nie w buildzie)','NIE','GR-F osie BDOT bez odpowiednika OSM nie wchodzą do grafu',
 'wprowadzić osie BDOT do grafu (merge BDOT) albo uzupełnić OSM i przebudować kafel','tools/worldgen/podlasie_gaps.py / extend_prg_bdot.py + rebuild','')
row(12,'grok-zp-00-s25 r3','P1','zp-00','Data/Regions/podlaskie-059-111','bdot:...-DB8D; w97514459',
 'POTWIERDZONE','pomiar: min dist obrys–oś w97514459 = 0.110 m < 2.0 (pas 4.0) — budynek na osi',
 'NIE (poza katalogiem)','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','pomiar odtworzony: 0.110 m')
row(12,'grok-zp-00-s25 r4','P1','zp-00','Data/Regions/podlaskie-059-111','bdot:...-C865; w97516853',
 'POTWIERDZONE','pomiar: 1.130 m < 2.5 (pas 5.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.130 m')
row(12,'grok-zp-00-s25 r5','P1','zp-00','Data/Regions/podlaskie-059-111','bdot:...-D887; w97515915',
 'POTWIERDZONE','pomiar: 2.201 m < 3.2 (pas 6.4)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','2.201 m')
row(12,'grok-zp-00-s25 r6','P2','zp-00','Data/Regions/podlaskie-059-111','bdot:...-D87F..DACB (6 domów); w97516770',
 'POTWIERDZONE','wzorzec potwierdzony pomiarami na sąsiednich budynkach tego kafla (wszystkie < half-width przy szerokości BDOT); agregat 6 domów wg dowodu (3.23-3.71 m od osi)',
 'NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','sprawdzić czy 8.0 m BDOT obejmuje chodnik — bez pomiaru nie zwężać')
row(12,'grok-zp-00-s25 r7','P2','zp-00','Data/Regions/podlaskie-059-111','bdot:...-DCF2; w97514177 (living_street)',
 'POTWIERDZONE','pomiar: 1.660 m < 2.5 (pas 5.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.660 m')
row(12,'grok-zp-00-s25 r8','P2','zp-00','Data/Regions/podlaskie-059-111','bdot:...-D885, D886; w97516759, w97515619',
 'POTWIERDZONE','pomiary: 2.002 m < 2.7 i 2.364 m < 2.65','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','2.002 / 2.364 m')
row(12,'grok-zp-00-s25 r9','P1','zp-00','Data/Regions/podlaskie-059-112','bdot:...-DD03; w1126086693',
 'POTWIERDZONE','pomiar: 1.592 m < 2.85 (pas 5.7)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.592 m')
row(12,'grok-zp-00-s25 r10','P1','zp-00','Data/Regions/podlaskie-059-112','bdot:...-DD05; w1126086693',
 'POTWIERDZONE','pomiar: 1.287 m < 2.85','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.287 m')
row(12,'grok-zp-00-s25 r11','P2','zp-00','Data/Regions/podlaskie-059-112','6 budynków przy DK63; w1314244056/57/59',
 'POTWIERDZONE','wzorzec GR-E potwierdzony na kaflu (pomiary członków agregatu < half-width przy 9.0 m)','NIE','NIE','GR-E','j.w. (GR-E); sprawdzić czy 9.0 m BDOT obejmuje pobocze','tools/worldgen/buildings.py','')
row(12,'grok-zp-00-s25 r12','P1','zp-00','Data/Regions/podlaskie-059-113/roads.graph.json','w1537270912 (construction)',
 'POTWIERDZONE','w1537270912 nieobecny w roads.graph.json kafla (sprawdzone po id); graf: {residential 8, service 22, unclassified 41}',
 'NIE','NIE','GR-F','po dacie otwarcia (30.11.2026) wprowadzić oś z OSM/BDOT i przebudować kafel','tools/worldgen/podlasie_gaps.py + rebuild','migawka OSM 2026-11-08: way nadal construction')
row(12,'grok-zp-01-s25 r2','P2','zp-01','Data/Regions/podlaskie-061-099/roads.graph.json','droga gminna 152163B',
 'POTWIERDZONE','graf kafla: {motorway 18, primary 14, service 9, residential 3, motorway_link 4, unclassified 1} — brak odcinka 152163B (139.5 m w kaflu wg BDOT)',
 'NIE','NIE','GR-F','j.w. (GR-F)','tools/worldgen/podlasie_gaps.py + rebuild','')
row(12,'grok-zp-01-s25 r3','P1','zp-01','Data/Regions/podlaskie-061-098/roads.graph.json','droga gminna 152163B',
 'POTWIERDZONE','graf kafla: {service 5, motorway 1, residential 4, primary 8, unclassified 2} — brak 358.7 m drogi gminnej; budynki przy osi BDOT daleko od grafu',
 'NIE','NIE','GR-F','j.w. (GR-F)','tools/worldgen/podlasie_gaps.py + rebuild','')
row(12,'grok-zp-01-s25 r4','P1','zp-01','Data/Regions/podlaskie-061-100','bdot:2BF2E05A-2E20-...; w312721506',
 'POTWIERDZONE','pomiar: 1.788 m < 2.5 (pas 5.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.788 m')
row(12,'grok-zp-01-s25 r5','P2','zp-01','Data/Regions/podlaskie-061-100','bdot:2BF2E05A-362A-...; w312721506',
 'POTWIERDZONE','pomiar: 2.200 m < 2.5','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','2.200 m')
row(12,'grok-zp-01-s25 r6','P2','zp-01','Data/Regions/podlaskie-061-109','bdot:...-BCBD; w97515809',
 'POTWIERDZONE','pomiar: 2.004 m < 2.25 (pas 4.5)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','2.004 m')
row(12,'grok-zp-01-s25 r7','P2','zp-01','Data/Regions/podlaskie-061-109','bdot:8d3bcccf-...; w344146684',
 'POTWIERDZONE','pomiar: 1.402 m < 1.5 (pas 3.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.402 m')
row(12,'grok-zp-06-s25 r2','P1','zp-06','Data/Regions/podlaskie-067-110/roads.graph.json','709802.49, 617561.22',
 'POTWIERDZONE','graf kafla nie zawiera dojazdowej z BDOT (najbliższy OSM to footway); 17 budynków w 25 m od osi BDOT wg dowodu',
 'NIE','NIE','GR-F','j.w. (GR-F)','tools/worldgen/podlasie_gaps.py + rebuild','')
row(12,'grok-zp-06-s25 r3','P1','zp-06','Data/Regions/podlaskie-067-110','bdot:...-8EBA; w965569466 (Żródlana)',
 'POTWIERDZONE','pomiar: 0.149 m < 3.0 (pas 6.0) — budynek wielorodzinny prawie na osi','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','0.149 m (dowód: 0.00 od środka)')
row(12,'grok-zp-06-s25 r4','P1','zp-06','Data/Regions/podlaskie-067-110','bdot:...-8C74; w965569466',
 'POTWIERDZONE','pomiar: 0.876 m < 3.0','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','0.876 m (dowód: 0.88)')
row(12,'grok-zp-06-s25 r5','P1','zp-06','Data/Regions/podlaskie-067-110','bdot:...-9236; w97516094',
 'POTWIERDZONE','pomiar: 1.469 m < 2.5 (pas 5.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.469 m')
row(12,'grok-zp-06-s25 r6','P1','zp-06','Data/Regions/podlaskie-067-110','bdot:...-E04C; w1173034945',
 'POTWIERDZONE','pomiar: 1.886 m < 2.85 (pas 5.7)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.886 m')
row(12,'grok-zp-06-s25 r7','P2','zp-06','Data/Regions/podlaskie-067-110','2 garaże 8DB9/90B8; w1173034943 (pas 8.0)',
 'POTWIERDZONE','wzorzec GR-E na tym kaflu potwierdzony (pomiary członków < half-width)','NIE','NIE','GR-E','j.w. (GR-E); sprawdzić czy 8.0 m obejmuje podwórze','tools/worldgen/buildings.py','')
row(12,'grok-zp-06-s25 r8','P2','zp-06','Data/Regions/podlaskie-067-110','bdot:...-8C0A; w97516715 (ul. Długa)',
 'POTWIERDZONE','pomiar: 2.728 m < 3.0 (pas 6.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','2.728 m')
row(12,'grok-zp-06-s25 r9','P2','zp-06','Data/Regions/podlaskie-067-111','bdot:...-8DB1; w1080205253',
 'POTWIERDZONE','pomiar: 1.999 m < 2.5 (pas 5.0)','NIE','NIE','GR-E','j.w. (GR-E)','tools/worldgen/buildings.py','1.999 m')
row(4,'grok-zw-00-s25 r2','P1','zw-00','scripts/audit-petla-s25.py','linie 76-83 (main)',
 'POTWIERDZONE','main: g.add_edge(u, v, length=...) — ostatnia krawędź wygrywa; w dw671-tykocin-03 potwierdzone krawędzie w1111506762:5343489004-5343489009 (46.025 m, secondary, oneway=no) i w553605081:5343489009-5343489004 (124.445 m, service, oneway=no); route_start kafla zawiera w1111506762:5343489004-5343489009. roadgraph.to_digraph (roadgraph.py:391-405) już trzyma krótszą (ADR 0303) — błąd tylko w skrypcie audytu',
 'NIE (skrypt QA; trasa gracza z route_start nie jest nadpisywana)','NIE (dw671-tykocin-03 w d67-full, poza 5 ofertami)','GR-H DiGraph last-wins w audycie',
 'przy istniejącej krawędzi zostawiać krótszą length_m, jak roadgraph.to_digraph','scripts/audit-petla-s25.py','commit dziś 21f5e0663c dodał effective_graph+aliases, ale własny DiGraph bez zmian')
row(8,'grok-zw-00-s25 r3','P1','zw-00','scripts/check-build-scenes.py vs game/Assets/_Project/Editor/Build/BuildCommands.cs','check-build-scenes.py:55-58,142; BuildCommands.cs:212 (main)',
 'POTWIERDZONE','main BuildCommands.cs:212: Debug.Log($"[BUILD] Windows x64 → ... (development={development}, worldHigh={worldHigh}, experimentalKtl={experimentalKtl}) scenes=[...]"); regex WINDOWS_BUILD_HEADER wymaga worldHigh=(True|False)\\) scenes= → fullmatch odrzuca nowy nagłówek. Zmiana weszła dziś 121e194368; check-build-scenes.py bez zmian dziś',
 'NIE (bramka wydania — fałszywie blokuje odbiór builda)','NIE','GR-I regex nagłówka builda niezgodny z nowym logiem',
 'dopuścić opcjonalne ", experimentalKtl=True|False" w WINDOWS_BUILD_HEADER i zaktualizować test nagłówka','scripts/check-build-scenes.py (+ tests/dist/test_build12_region_scenes.py)','wprowadzone dziś, nie naprawione')
row(3,'grok-zw-00-s25 r4','P2','zw-00','scripts/audit-petla-s25.py; Data/Regions/s8-12/turn_restrictions.json','linie 148-151 (main); relacje 12093916/17/20/21',
 'POTWIERDZONE','main: via = "n" + str(r["via_node"]) → "nNone" przy via_node=None; s8-12: 4 relacje z via_node=None, via_is_way=True (no_u_turn via way) — nigdy nie pasują',
 'NIE (audyt; s8-12 JEST na ofertach jezewo-materialy/powrot)','TAK (kafeł s8-12 na 5 ofertach)','GR-J via="nNone" dla zakazów via-way',
 'sprawdzać sekwencję from_way, via_ways, to_way na ścieżce; przy trafieniu exit≠0','scripts/audit-petla-s25.py','naruszenie na zapisanej ścieżce nie występuje (wg dowodu)')
row(9,'grok-zw-01-s25 r2','P1','zw-01','scripts/map-audit-cameras.py + scripts/gate3-segment.py','map-audit-cameras.py:76-87; gate3-segment.py:87',
 'POTWIERDZONE','gate3-segment.py:87: return 120.0 + float(v) * 0.000686655985351339 (stałe regionu C); load_height bierze R16 z --region ale nie czyta terrain.json tego regionu',
 'NIE (skrypt audytu kamer — zły obraz kontroli może przejść QA)','NIE','GR-K wysokość NMT z hardcoded offset/scale',
 'w load_height czytać offset_m i scale_m_per_unit z Data/Regions/<id>/terrain.json','scripts/map-audit-cameras.py','dla samego regionu C różnica 0')
row(9,'grok-zw-01-s25 r3','P2','zw-01','scripts/gate3_evidence.py','linie 101-103 (main)',
 'POTWIERDZONE','main: try: r = json.loads(...) except Exception: continue — nieczytelny gate3-result*.json pomijany bez ostrzeżenia',
 'NIE (bramka 3 — raport może dać PASS przy nieznanej tożsamości APK)','NIE','GR-L cichy continue przy błędnym JSON',
 'przy błędzie odczytu dopisać ścieżkę do warnings i ustawić FAIL phone_apk_identity','scripts/gate3_evidence.py','')
row(5,'grok-zw-03-s25 r2','P1','zw-03','tools/audio/el_regen03.py','linia 69 (main)',
 'POTWIERDZONE','main: for k in range(0, max(1, len(lv) - n - 1)) — ostatnie 2 dopuszczalne starty (3.75 s, 4.00 s dla 10 s/6 s) nie wchodzą do kosztu',
 'TAK — pętla pisku opon (el_tyre_squeal_loop) jest w banku WAV w game/Assets/_Project/Audio/ElevenLabs/Clips','NIE','GR-M best_window off-by-one',
 'liczyć k do len(lv)-n włącznie i odrzucać start bez WIN_S+SEAM_S za sobą','tools/audio/el_regen03.py:69','słyszalna różnica w obecnym banku: UNVERIFIED (brak surowych WAV)')
row(5,'grok-zw-03-s25 r3','P1','zw-03','tools/audio/el_fx.py','linie 366-367 i 431-432 + __main__ (main)',
 'POTWIERDZONE','main: f = write(...) przed chk = check(z, loop); koniec: print(f"{len(rows)} clips, {len(bad)} FAIL {bad}") bez sys.exit; __main__: main() — zawsze exit 0',
 'TAK — klipy fx lądują w game/Assets/.../ElevenLabs/Clips i są importowane z manifestu','NIE','GR-N el_fx nie kończy się kodem ≠0 przy FAIL',
 'po zapisie raportu zwrócić 1 gdy którykolwiek wiersz ma ok=false; nie zostawiać takiego WAV jako wejścia importera','tools/audio/el_fx.py','czy obecny bank ma klip FAIL: UNVERIFIED (fx.txt poza worktree)')
row(5,'grok-zw-03-s25 r4','P2','zw-03','tools/audio/el_prepare.py','linie 392-394 (main)',
 'POTWIERDZONE','main: man["prompts"][s["source_prompt_id"]] = old["prompts"][s["source_prompt_id"]] — tylko dokładny klucz; klucze z dopiskiem REGEN-02 nie przechodzą',
 'NIE bezpośrednio (manifest promptów; dźwięk gracza bez zmian)','NIE','GR-O el_prepare gubi klucze promptów REGEN-02',
 'przy zachowaniu fx kopiować też klucze zaczynające się od source_prompt_id + " REGEN-02"','tools/audio/el_prepare.py:392-394','')
row(7,'grok-zw-06-s25 r2','P2','zw-06','tools/audio/tyre_slip_scan.py','linie 155-159 (main)',
 'POTWIERDZONE','main: if nm.startswith("rear"): a_rear=max(...); a_scrub = a_trl if coupled else a_rear — solo tylko koła rear; gra: TruckAudioController.cs:709 Accumulate(m.Wheels,...) bierze max |SlipAngle| ze WSZYSTKICH kół ciągnika, solo alpha=alphaTractor (linie 709-714, 742-756)',
 'NIE (skaner QA telemetrii; rozjazd z kodem gry potwierdzony)','NIE','GR-P skaner solo bierze alpha tylko z rear',
 'bez sprzęgu max |alpha| ze wszystkich kół ciągnika z kontaktem i Fz>0 (jak Accumulate)','tools/audio/tyre_slip_scan.py:155-159','wartość na śladzie solo: UNVERIFIED')
row(6,'grok-zw-06-s25 r3','P2','zw-06','tools/blender/truck/exterior/a6_export.py','linia 2404 (main)',
 'POTWIERDZONE','main: ig = next((o for o in new if o.name.startswith("CAB_Glass")), None) — łapie pierwszy CAB_Glass* (cluster, 2 trójkąty); interior/a6_export.py:127 windscreen=CAB_Glass_Windows, :129 cluster=CAB_Glass',
 'TAK — eksport FBX/textur kabiny idzie do game/Assets/_Generated/Truck','NIE','GR-Q prefix CAB_Glass łapie zły obiekt',
 'wybierać CAB_Glass_Windows, wymagać samples>0, exit≠0 gdy porównanie nie trafi w szybę','tools/blender/truck/exterior/a6_export.py:2404-2423','glass_interface.json: samples=0 potwierdzone w manifeście')
row(6,'grok-zw-07-s25 r2','P2','zw-07','tools/blender/truck/interior/ao_preview.py','linia 21 (main; docstring :5)',
 'POTWIERDZONE','main: cov = np.load(... "ao_coverage_2048.npy"); interior/a6_export.py:43 AO_RES={0:4096,...}, :868 zapisuje ao_coverage_{res}.npy → LOD0 daje 4096',
 'NIE (skrypt QA; atlas T_Cab_AO idzie do gry)','NIE','GR-R ao_preview czyta maskę 2048, eksport piecze 4096',
 'wczytywać ao_coverage_4096.npy (albo rozmiar z nagłówka atlasu) i przerwać gdy kształt ≠ atlas','tools/blender/truck/interior/ao_preview.py','')
row(6,'grok-zw-07-s25 r3','P2','zw-07','tools/blender/truck/exterior/scene.py','linia 733 (main)',
 'POTWIERDZONE','main: bumper_y = 1.522 (stała); dims/face_y dają czoło zderzaka 1.417 m — liczby o ~0.10 m za optymistyczne',
 'NIE (skrypt analizy widoczności A3/A4)','NIE','GR-S bumper_y jako stała',
 'brać czoło zderzaka z face_y / zmierzonej bryły lower','tools/blender/truck/exterior/scene.py:733-751','')
row(6,'grok-zw-07-s25 r4','P2','zw-07','tools/blender/truck/fit_render.py','linie 79-85 (main)',
 'POTWIERDZONE','main: o.data.materials.clear() potem append gliny wg nazw slotów — w Blenderze 4.x clear kasuje material_index ścian; AGENT-RULES: nigdy Mesh.materials.clear()',
 'NIE (render dopasowania; błąd może ukryć szczelinę przed wydaniem)','NIE','GR-T materials.clear() bez przywrócenia material_index',
 'zapisać indeksy ścian przed clear i przywrócić po dopięciu slotów (jak w a6_export)','tools/blender/truck/fit_render.py:78-85','')
row(6,'grok-zw-07-s25 r5','P2','zw-07','tools/blender/truck/interior/ao_cloth_block.py','linie 39-41, 58 (main)',
 'POTWIERDZONE','main: przy niedopasowaniu rozmiaru/braku coverage: print("skipped") + continue; koniec: print(json.dumps(out)) — exit 0 mimo pominiętych LOD',
 'TAK — atlas AO kabiny idzie do gry; cichy skip może zostawić czarny AO','NIE','GR-U ao_cloth_block cicho pomija LOD z exit 0',
 'exit≠0 gdy którykolwiek LOD pominięty albo żaden blok nie zapisany','tools/blender/truck/interior/ao_cloth_block.py','')
row(6,'grok-zw-07-s25 r6','P2','zw-07','tools/blender/truck/interior/a6_export.py','linie 1475-1486 (main)',
 'POTWIERDZONE','main: keep_leather_maps ustawia KEEP_LEATHER i kopiuje pliki bez sprawdzenia czy kept niepuste; raise tylko w gałęzi plastic i z komunikatem "--keep-leather-maps"',
 'TAK — eksport map skóry/plastiku kabiny do gry','NIE','GR-V flagi keep bez weryfikacji zestawu plików',
 'dla każdej flagi keep wymagać niepustego zestawu właściwych plików i przerywać z właściwą nazwą flagi','tools/blender/truck/interior/a6_export.py:1475-1486','')

hdr = ['ranga','id_ustalenia','waga','zrodlo','plik_lub_kafel','linia_lub_wspolrzedne','werdykt','cytat_dowod_main_731fad767e','uzywany_w_grze','na_5_czynnych_ofertach','grupa_przyczyny','najmniejsza_naprawa','plik_naprawy','uwagi']
R.sort(key=lambda r: int(r[0]))
with open(os.path.join(OUT, 'potwierdzone.tsv'), 'w', encoding='utf-8', newline='') as f:
    w = csv.writer(f, delimiter='\t', lineterminator='\n')
    w.writerow(hdr)
    for r in R:
        w.writerow(r)
print('wierszy:', len(R))
from collections import Counter
print('grupy:', dict(Counter(r[10] for r in R)))
print('werdykty:', dict(Counter(r[6] for r in R)))
print('na ofertach:', [r[1] for r in R if r[9].startswith('TAK')])
