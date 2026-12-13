# DW676 przez Nowodworce • pole (2,1)

**Wniosek dla generatora** — zachować obie jezdnie i trzy osobne ronda. Warsztat przy Niemeńskiej pozostawić jako kontekst do próby manewru. Kierunkowa ciągłość W↔E w danych jest potwierdzona, przejazd zestawu pozostaje UNVERIFIED.

## Źródła i odtworzenie

- SOURCED [O] — [osm.json](osm.json), geometrie EPSG:2180 E/N z atrybutami, pełne odcinki przecinające prostokąt 781067–783115 × 597247–599295. © OpenStreetMap contributors, [ODbL 1.0](https://www.openstreetmap.org/copyright), Geofabrik 08.11.2026. [Relacje i SHA źródła](../../Data/Regions/dw676-suprasl-02/turn_restrictions.json). Skrypt osm.py uruchamiany z korzenia przez wgpy.cmd wybiera obiekty po tagach i oknie pierwszego węzła. To wycinek tematyczny, bez pełnych relacji i identyfikatorów węzłów geometrii. Łączność liczy bezpośrednio na węzłach PBF.
- SOURCED [G] — GUGiK, ortofotomapa RGB 25 cm z Data/raw/gugik, zachód Wygoda 2022 (76751_1151576, 1151748), wschód etap 4 i południe Bojary 2024 (81427_1393379, 1393451, 1393450). Daty wg katalogów. [Nakładka](../../artifacts/research-dw676-suprasl-02-s25/map.png) pokazuje na turkusowo wybrane klasy dróg OSM, północ u góry. [Detale](../../artifacts/research-dw676-suprasl-02-s25/detail.png) od lewej — place, rondo Niemeńskiej, rondo 3 Maja. [Zestawienie](../../artifacts/research-dw676-suprasl-02-s25/tiles.png) wierszami — Kochana, Niemeńska, 3 Maja, warsztat, Gwiazdkowa, dojazd do Nowodworców, łuk E, Niemeńska. Czarne pola poza zasięgiem wycinka. Skrypty check.py, crop.py, detail.py kolejno przez wgpy.cmd z korzenia. Materiał analityczny wg docs/LICENSES.md.
- SOURCED [numery] — [35 obejrzanych miniatur](manifest.csv), Rakoon, Wikimedia Commons, [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). Identyfikatory zachowują luki z selekcji. Pozycje geosearch przeliczone do 1 m, dokładność GPS UNVERIFIED. Powtórne geotagi np. 12–13 nie rozróżniają bram. Azymuty zdjęć nieustalone. Oryginały pod linkami w CSV. Bez przenoszenia reklam, napisów firm ani tablic do gry.
- Rejestr regions.py podaje 2002 + 2061, karta 2061 + 2002. Analiza obejmuje cały prostokąt. Brak pliku ADR 0384 w tej rewizji.

## Przejazd i organizacja ruchu

SOURCED [O] — kolejne way ID w kierunku jazdy, bez testu wyboru pasa. Każdy ciąg ma 14 odcinków. Test topologiczny respektuje oneway i kierunek ronda. Żadna z dwóch poniższych relacji nie leży na tych ciągach.

- W (781067,597297.56) → E (783115,598880.29) — 1328547583 1324881301 1216802048 1279869086 640897810 939390994 513377576 939390993 672186808 513377584 809219475 623402551 672186806 518601635.
- E (783115,598895.08) → W (781067,597313.22) — 674080046 518601634 674080045 513377583 672186807 674080044 513377581 674080043 641948583 513377579 350968548 1328547584 1324881305 249686131.
- Na E jest też lokalna Supraślska 518628309, N 598912.96, 30 km/h. Oddzielić ją od DW. Na N m.in. 3 Maja E 782834, na S Niemeńska E 782140 i Wiślana E 781560. Sadzawki przecinają W jako track N 598900, dalej residential compacted 199912540 i 241617761. Way 755592694 to service. W samych przecięciach DW na W/E nie znaleziono osobnych secondary_link.
- Raginisa 2×2, 50 km/h. Przed Kochana 1328547583 i 1328547584 lewy prosto/lewo, prawy prosto/prawo. Rondo dwupasowe. Osobne jednokierunkowe ramiona Uśmiechu 1225165129/1225165150 i Baśniowej 1216802044/1225165151.
- Przed Niemeńską 640897810 lewy prosto, prawy prosto/prawo. Łuki 641948581 i 641948582 jednopasowe, 513377576 i 641948583 dwa pasy prosto | prawo. Niemeńska wyjazd 671106596, wjazd 671106594, dalej 671106595 i 29315420 dwukierunkowe, dwa pasy asfalt 50. Nie rozszerzać na odnogi jednopasowe i piasek 755860726. Pętla 314135302, 513377578, 630175248 ma access=no.
- Między rondami 513377584/581 mają 70 km/h, na dojazdach 50. Do 3 Maja od SW 809219475 prosto/prawo | prawo, od E 674080045 lewo/prosto | prosto/prawo. Łuki 623402549 i 623402550 po jednym pasie. Dalej ku E 2×2, 70. Łącznice północne 703416322 → 703416321 zakaz zawracania przez 5018571178, południowe 703416324 → 815051540 zakaz lewoskrętu przez 6605745672. Nie spinać ramion skrótem.
- 55 węzłów crossing (w tym odrębne części przejść), 13 bus_stop, 0 highway=traffic_signals i 0 highway=stop. Zachować azyle i zebry [G,40], np. 781313/597519 i 781317/597536 oraz 782497/598685. Sprawdzić zatoki przy Gwiazdkowej 781247/597474, Ogródkach 781406/597607 i 781535/597676 oraz przy Leszczynowej 782403/598640 i Zacisznej 782529/598673. UNVERIFIED — granice zatok, sygnalizacja w terenie, B-16, B-18, B-20, skrajnia i legalność dla HGV. Nie wyprowadzać zgody z braku tagów.

## Różnice i wygląd

1. SOURCED [G,O,41–46] — na styku arkuszy zachodnich geometria Kochana zmienia się skokowo, na północnym fragmencie starszego obrazu droga biegnie prosto przez obszar obecnego ronda. W maju 2024 trwały roboty. Zachować nowszy graf, pominąć tymczasowe zapory i zakaz z 42. Nie interpolować krawężnika przez szew rastra.
2. SOURCED [G,O] — obie większe wyspy mają nieregularne jasne opaski i wysepki rozdzielające. Linie osi nie oddają ich obrysu. Na północnym wschodzie ronda Niemeńskiej widoczne oddzielne zebry. Brak podstaw do korekty osi W/E na podstawie samego podglądu 1 m. Nie wyznaczono błędu metrycznego.
3. SOURCED [G,12–13,O] — dwa utwardzone wjazdy po wschodniej stronie Niemeńskiej widoczne na obrazie nie mają odpowiadających osi service przy punkcie zdjęć. 985270439 leży na północy posesji. Nie przedłużać go przez halę.
4. SOURCED [1–9,14–16,22–23,38–40] — przy DW trawa i niskie wygrodzenia z linami, za nimi pasy domów, biel i krem, grafitowe lub ceglaste dachy, lukarny, balkony. Przy Niemeńskiej kostka czerwono-szara i murowane słupki. ESTIMATED — parter z poddaszem lub dwie kondygnacje. Rozdzielić zwartą zieleń działek na NW od otwartych łąk i lasu na SE [G]. Iglaki przy posesjach, miejscami liściaste zagajniki, żółte krzewy przy wyspie, smukłe lampy pojedyncze i dwuramienne [8,11,21,28,40]. Gatunki UNVERIFIED. Nie powielać jednego szpaleru na całej trasie.

## Zlecenia i kamery

- „Serwis Strumień” (fikcyjny) — od ronda przez 671106596 i Niemeńską do 782025/597480. ESTIMATED [G,12–13] dwa wloty około 782010/597508 i 782030/597477. Hala 314135167, auta ograniczają plac, na zdjęciu ciężarówka. Brak potwierdzenia miejsca na zawrócenie naczepy.
- „Skład pod Lasem” (fikcyjny) — magazyny 1470061759/60 około 781344/597576. Sprawdzić od Gwiazdkowej 1177031801 → 227401243. Od strony DW droga 671106589 ma oneway=yes i access=destination. Brama UNVERIFIED. Dla obu miejsc bez aktywnego zlecenia do pomiaru szerokości bram, promienia skrętu, dostępu i symulacji obwiedni.

Kamery ESTIMATED, E/N w metrach, azymut od północy siatki zgodnie z ruchem wskazówek. To ustawienia kontrolne niezależne od EXIF.

|E|N|°|Kontrola|
|---:|---:|---:|---|
|781067|597298|45|W, wlot Kochana|
|781139|597361|225|wyjazd W|
|781406|597607|65|przystanek i wyspa|
|781505|597649|225|przejście na rondzie|
|782025|597480|55|bramy|
|782404|598606|32|podział pasów przed 3 Maja|
|782476|598752|200|łącznice północne|
|782483|598648|335|łącznice południowe|
|783115|598895|225|wjazd E|
|783075|598840|45|wyjazd E|
