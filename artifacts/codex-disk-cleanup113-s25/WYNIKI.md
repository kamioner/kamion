# Porządki na dyskach 25.12.2026 — codex-disk-cleanup113-s25

| Dysk | Przed (B) | Po (B) | Zmiana (GB) |
|---|---:|---:|---:|
| C | 66752020480 | 66742640640 | -0.00938 |
| D | 48332541952 | 48332541952 | 0 |
| E | 59680284672 | 72471224320 | 12.79094 |

Bezpośrednio odzyskano 0 B. D pozostaje poniżej 50 GB. Podczas pomiaru z E zniknęły codex-disk-cleanup112-s25 i codex-podlasie-produkty88-s25 wraz z cache pytest. Zmiany wolnego miejsca dotyczą całej maszyny.

Przy main cb3edaecec jedyne scalone gałęzie w innych zarejestrowanych worktree należały do dwóch chronionych agentów. Brak kandydatów do rmwt.ps1. Po pustej próbie wykonano git worktree prune. Nie usunięto żadnej gałęzi ani worktree.

Na C pozostawiono dwa katalogi bez rejestracji. tile-bialystok-dojlidy-gorne-s25 jest chroniony. codex-game-triage126-s25 (483 346 342 B, exit=0) ma niescalony commit 50264e17dd. Przed usunięciem lider powinien porównać STATUS.md, HANDOVER.md i scripts/cli-jobs/start-job.ps1 wskazane w raporcie cleanup112.

W badanym zakresie brak głównych game/Library, Temp, obj, __pycache__ i cli-try*.log powyżej 50 MB. Sześć zagnieżdżonych game/Library zawiera tylko .meta (po 6 882 529 B). W kafle-ogon pozostał pusty .pytest_cache. uv cache prune nie znalazł zbędnych wpisów. D:\kamion-archive i D:\kamion-backup nie istnieją.

Na D lider może najpierw sprawdzić prywatne wyniki codex-publikacja13-s25 i codex-ktl-q15-ladowanie-s25. Razem 38,61 GB logicznie. Przed usunięciem potrzebne są odbiór produktów, scalenie i ponowna kontrola ochrony. Bez zmian gry, Unity, visual-qa i testów GIS.

## Pomiar przed sprzątaniem

Rozmiary logiczne w bajtach, bez punktów ponownej analizy. Pominięto zadania aktywne, kolejki i wyłączenia ochronne. Aliasy na C policzono według lokalizacji fizycznej. Katalogi artifacts w tabeli pochodzą ze wspólnego repozytorium.

### 30 największych worktree

| Dysk | Katalog | B |
|---|---|---:|
| D | codex-publikacja13-s25 | 27148010786 |
| C | codex-kafle-ogon-s25 | 26394291124 |
| E | codex-ktl-q13-player-s25 | 17610071335 |
| E | codex-grajewo-build-s25 | 13514791240 |
| E | codex-ktl-q16-zimny-start-s25 | 13182723510 |
| D | codex-ktl-q15-ladowanie-s25 | 11464600980 |
| E | codex-ktl-q14-knyszyn-s25 | 11462648331 |
| D | codex-ktl-odbior-unity-s25 | 11281089181 |
| C | mistral-runnery-net-s25 | 10313738798 |
| D | codex-siatki-pomiar-s25 | 10201688213 |
| D | codex-ktl-q5-19-s25 | 9395793987 |
| E | codex-ktl-q12-obraz-s25 | 8768774499 |
| C | codex-ktl-profile-drog-s25 | 8353264366 |
| C | tile-dk65-grajewo-22-s25 | 7385309905 |
| C | tile-dk65-grajewo-23-s25 | 6894482705 |
| C | mistral-waskie-drogi-pomiar-s25 | 6802019936 |
| C | mistral-domy-na-drodze-s25 | 6765896867 |
| C | codex-petla-fix-01-s25 | 6736592310 |
| C | mistral-place-odbioru-s25 | 6343105924 |
| C | codex-ktl-q11-las-szwy-s25 | 6317332236 |
| C | helium-starty-ofert-s25 | 6316810319 |
| E | codex-siatki-wspolne-s25 | 6314508493 |
| D | mistral-zdjecia-kafli-b-s25 | 6311821126 |
| D | mistral-zdjecia-kafli-c-s25 | 6308798793 |
| E | codex-slepe-pasy-s25 | 6307422712 |
| C | helium-ktl-droga-teren-s25 | 6304150616 |
| C | mistral-limity-tras-s25 | 6303297753 |
| C | helium-strzalki-pasow-s25 | 6302649931 |
| C | helium-tor-naczepy-s25 | 6302204881 |
| D | codex-podlasie-produkty89-s25 | 6302203711 |

### 30 największych katalogów artifacts

| Dysk | Katalog | B |
|---|---|---:|
| C | codex-kafle-przebudowa12-s25 | 13501689189 |
| C | codex-dw669-publikacja-s25 | 4934759050 |
| C | codex-main-unity-s25 | 4586379175 |
| C | codex-przeglad-szerokosci3-s25 | 3157478954 |
| C | codex-siatki-integracja-s25 | 2880471309 |
| C | codex-main-unity4-s25 | 2761734775 |
| C | codex-bramy-dw669-s25 | 2428900286 |
| C | codex-main-unity2-s25 | 2418450573 |
| C | codex-petla-odbior3-s25 | 2224296065 |
| C | codex-limity-predkosci-s25 | 1825286419 |
| C | codex-tekstury-wspolne-s25 | 1074990269 |
| C | codex-ktl-q5-02-s25 | 756773313 |
| C | codex-dojazd-do-doku-s25 | 755179880 |
| C | codex-siatki-pomiar-s25 | 723663019 |
| C | codex-ktl-q4-05-s25 | 366550408 |
| C | lead-s25 | 354370247 |
| C | codex-grajewo-naprawa-s25 | 314141204 |
| C | codex-ktl-q15-ladowanie-s25 | 233356927 |
| C | codex-disk-cleanup73-s25 | 214013621 |
| C | codex-truck-merge-s25 | 208673016 |
| C | neon-paving-s24-out | 206379960 |
| C | fields2-s24 | 206299015 |
| C | codex-odbior-g39-g41-s25 | 202977956 |
| C | neon-farfield-s24 | 198531550 |
| C | codex-b268-s25 | 197774293 |
| C | codex-odbior-g45-g47-s25 | 195728315 |
| C | codex-b975-s25 | 192484708 |
| C | codex-odbior-g42-g44-s25 | 188812201 |
| C | grok-zp-21-s25 | 188120326 |
| C | codex-odbior-g48-g50-s25 | 187588295 |

## Niescalone gałęzie zarejestrowanych worktree ze statusem exit (107)

Uwzględniono także chronione. Kod różny od zera wymaga sprawdzenia wyniku.

| Dysk | Gałąź | exit |
|---|---|---:|
| C | codex-etap3-plan-s25 | 0 |
| E | codex-g11-polskie-nazwy-s25 | 0 |
| C | codex-g121-b9712-s25 | 0 |
| C | codex-g50-b2609-s25 | 0 |
| C | codex-g51-b2701-s25 | 0 |
| C | codex-g51-b2702-s25 | 0 |
| C | codex-g51-b2715-s25 | 0 |
| C | codex-g54-b3001-s25 | 0 |
| D | codex-g56-b3201-s25 | 0 |
| C | codex-g56-b3207-s25 | 0 |
| C | codex-g56-b3210-s25 | 0 |
| C | codex-g56-b3214-s25 | 0 |
| C | codex-g63-b3903-s25 | 0 |
| C | codex-g63-b3907-s25 | 0 |
| C | codex-g70-b4614-s25 | 0 |
| E | codex-g71-b4703-s25 | 0 |
| C | codex-g80-b5601-s25 | 0 |
| D | codex-g91-b6703-s25 | 0 |
| E | codex-grajewo-build-s25 | 0 |
| E | codex-kafle-komplet-s25 | 130 |
| C | codex-kafle-ogon-s25 | 0 |
| D | codex-kafle-poprawki-s25 | 0 |
| D | codex-ktl-eksport-001-s25 | 0 |
| C | codex-ktl-eksport-002-s25 | 0 |
| C | codex-ktl-eksport-004-s25 | 0 |
| C | codex-ktl-eksport-007-s25 | 0 |
| C | codex-ktl-eksport-008-s25 | 0 |
| C | codex-ktl-eksport-010-s25 | 0 |
| C | codex-ktl-eksport-012-s25 | 0 |
| C | codex-ktl-eksport-014-s25 | 0 |
| C | codex-ktl-eksport-016-s25 | 0 |
| C | codex-ktl-eksport-018-s25 | 0 |
| C | codex-ktl-eksport-020-s25 | 0 |
| E | codex-ktl-eksport-027-s25 | 0 |
| C | codex-ktl-eksport-030-s25 | 0 |
| C | codex-ktl-eksport-031-s25 | 0 |
| C | codex-ktl-eksport-032-s25 | 0 |
| C | codex-ktl-eksport-033-s25 | 0 |
| C | codex-ktl-eksport-034-s25 | 0 |
| C | codex-ktl-eksport-035-s25 | 0 |
| C | codex-ktl-eksport-036-s25 | 0 |
| C | codex-ktl-eksport-037-s25 | 0 |
| C | codex-ktl-eksport-038-s25 | 0 |
| C | codex-ktl-eksport-039-s25 | 0 |
| C | codex-ktl-eksport-040-s25 | 0 |
| C | codex-ktl-eksport-042-s25 | 0 |
| E | codex-ktl-luki-naprawa-s25 | 1 |
| D | codex-ktl-odbior-unity-s25 | 0 |
| C | codex-ktl-profile-drog-s25 | 0 |
| C | codex-ktl-q11-las-szwy-s25 | 0 |
| E | codex-ktl-q12-obraz-s25 | 0 |
| E | codex-ktl-q13-player-s25 | 0 |
| E | codex-ktl-q14-knyszyn-s25 | 0 |
| D | codex-ktl-q15-ladowanie-s25 | 0 |
| E | codex-ktl-q16-zimny-start-s25 | 0 |
| D | codex-ktl-q5-19-s25 | 0 |
| C | codex-odbior-kursow-s25 | 0 |
| E | codex-odbior-nowe-kafle-s25 | 0 |
| C | codex-petla-fix-01-s25 | 0 |
| D | codex-podlasie-produkty89-s25 | 0 |
| D | codex-post12-integ3-s25 | 0 |
| D | codex-post12-integ4-s25 | 0 |
| D | codex-publikacja13-s25 | 0 |
| D | codex-siatki-pomiar-s25 | 0 |
| E | codex-siatki-wspolne-s25 | 0 |
| E | codex-slepe-pasy-s25 | 0 |
| C | helium-budynki-na-jezdni-s25 | 0 |
| C | helium-dzialki-szybkosc-s25 | 0 |
| C | helium-kafle-obrazy-s25 | 0 |
| C | helium-ktl-092-092-s25 | 0 |
| C | helium-ktl-droga-teren-s25 | 0 |
| C | helium-przyciecia-kod-s25 | 0 |
| C | helium-publikacja-przeglad-s25 | 0 |
| C | helium-starty-ofert-s25 | 0 |
| C | helium-strzalki-pasow-s25 | 0 |
| C | helium-tor-naczepy-s25 | 0 |
| C | helium-znaki-miejsca-s25 | 0 |
| C | helium-znaki-naprawa-s25 | 0 |
| C | mistral-backlog-stan-s25 | 0 |
| C | mistral-domy-na-drodze-s25 | 0 |
| C | mistral-limity-tras-s25 | 0 |
| C | mistral-place-odbioru-s25 | 0 |
| C | mistral-runnery-net-s25 | 0 |
| C | mistral-start-kursu-przeglad-s25 | 0 |
| C | mistral-szerokosc-poprawki-s25 | 0 |
| C | mistral-szerokosc-poprawki2-s25 | 0 |
| C | mistral-waskie-drogi-pomiar-s25 | 0 |
| C | mistral-zatrzymania-obrazu-s25 | 0 |
| D | mistral-zdjecia-kafli-a-s25 | 0 |
| D | mistral-zdjecia-kafli-b-s25 | 0 |
| D | mistral-zdjecia-kafli-c-s25 | 0 |
| C | mistral-znaki-oferty-s25 | 3 |
| C | mistral-znaki-poprawki-s25 | 0 |
| C | opus-przeglad-dzialki-s25 | 3 |
| C | tile-dk65-grajewo-22-s25 | 0 |
| C | tile-dk65-grajewo-23-s25 | 3 |
| C | tile-podlaskie-062-099-r2-s25 | 0 |
| C | tile-podlaskie-062-099-s25 | 0 |
| D | tile-podlaskie-063-107-r2-s25 | 0 |
| D | tile-podlaskie-067-106-r2-s25 | 0 |
| C | tile-podlaskie-069-118-s25 | 0 |
| D | tile-podlaskie-079-085-r2-s25 | 0 |
| C | tile-podlaskie-088-151-s25 | 0 |
| E | tile-podlaskie-089-153-s25 | 0 |
| C | tile-podlaskie-090-138-s25 | 0 |
| E | tile-podlaskie-091-136-s25 | 0 |
| C | tile-podlaskie-104-151-r2-s25 | 0 |
