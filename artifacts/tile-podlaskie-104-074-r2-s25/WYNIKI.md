# Karta 294 • podlaskie-104-074 • ADR 0680

GIS offline gotowy do integracji. Odbiór Win64 oczekuje. Baza 5084f5f0ae, git merge main bez zmian. GIS 76e63b4e69, świat 44685d68f8, QA d282111ef7. Lista zmian w pliki.txt. Produkty i logi w tym worktree, na gałęzi tile-podlaskie-104-074-r2-s25.

## Odtworzenie i pomiary

- CheckOnly prep6 i staging 9 plików po SHA, exit 0. Pierwszy DetachDerived odrzucony przez walidator ścieżki (stage.log). Po potwierdzeniu samefile użyto zarejestrowanej ścieżki C:/kamion-wt/tile-podlaskie-104-074-r2-s25 (stage2.log). Lokalne derived i generated. Gotowe manifesty zamiast ponownego ingest sieciowego. KAMION_OFFLINE=1, wgpy.cmd, build_region --offline-index exit 0. Piny i końce trasy zachowane.
- Bbox EPSG:2180 [785163,541951,787211,543999], kotwica [786187,542975,150.47]. NMT 2025 PL-EVRF2007-NH 2049², 8 396 802 B, 0 braków. Orto 2024 8192², 15 870 532 B. SHA256.txt podaje skróty i bajty produktów, build_manifest.json i region.yaml wiążą GIS ze źródłami.
- Plan 7030,9 m → graf 7030,859 m, 19 węzłów i 16 krawędzi. OSM 487 budynków WORKING_VALUE → 504 z generatora (+17, różne źródła). Brak poprzedniego świata lokalnie. Build z kontekstem i odświeżeniem zakazów exit 0, 635,52 s czasu ściennego. Chunks High 64 / 425 050 128 B, Low 64 / 150 885 456 B bez far field. Slot heavy zwolniony. KRTG przeniesiony z Nav do katalogu dowodów.
- Testy czterech wskazanych modułów exit 0, 75 zaliczonych, 2 pominięte, 83 s (tests.log). Logi region.log, check-route.log, world.log, export.log, qa.log, audit.log, obs.json. Raporty szwów 105-074.md i 104-075.md z JSON. Po błędzie wypisywania Δ na cp1250 oba powtórzono w UTF-8 z exit 0.

## Szwy i ryzyko

DK66 plan 195,7 m → oś 195,741 m, eksport 98 punktów, test obwiedni 195,5 m. Końce zgadzają się z trasami sąsiadów. E (787211,543833.445) Z 149,96 m, N (787106.931,543999) Z 149,47 m. E 2 drogi, N 3, wszystkie ΔZ 0 m, 0 FAIL i 0 UWAGA. E 2 wiersze przejścia, DK66 8,5 → 7,75 ← 7 m. N 3 wiersze przejścia, DK66 przesunięcie osi 0,25 m, brak potwierdzenia szerokości z ostatniego buildu sąsiada N. W i S bez DK66, brak lokalnych grafów sąsiadów do porównania.

OSM podlaskie-261108, trzy way wg ADR. W grafie ścieżka w obie strony przez te same 4 węzły, 0 relacji zakazu. Brak wskazania budowy lub zakazu HGV na tym odcinku w przypiętych danych. DK66 oddzielona od sieci wsi w granicach pola. Dopuszczalność zestawu UNVERIFIED z uwagi na 8 t/oś na 497934776 i 827738184. E→N 0 kolizji i 0 przeszkód wizualnych. Wszystkie braki nawierzchni poza ±1024 m, E o 1,462 i 0,283 m, N o 0,883 m. Potrzebny przejazd łączony.

## Orto i dalszy odbiór

Obejrzano DK66.png, pole.png, wjazdy.png i zestawienie qa.png. Oś podąża po jezdni obok równoległego dojazdu. Na orto przy N widać poszerzenie z oznakowaniem, przy E krótkie zjazdy. Sprawdzić odwzorowanie w playerze. Zabudowa przy lokalnych drogach poza odcinkiem DK66. W kadrze skrzyżowania T widoczne wjazdy od podwórek, korony drzew ograniczają pomiar. Generator 135 działek, 125 obniżeń, 2 przesunięte i 2 usunięte dojazdy przy skrzyżowaniach. Bramy modelowe 114 × 3,5 m i 11 × 4 m wg plots.py i streetscape_qa.json, WORKING_VALUE. gates.log dotyczy tylko osobnych zapór drogowych. Rzeczywiste światła bram i funkcje zagród UNVERIFIED. Bez ręcznych nadpisań.

Lider powinien uzgodnić import Win64, sprawdzić PHONE_RUN i naciski osi, załadować E i N, przejechać oba kierunki oraz ocenić wjazdy, przystanki, dominanty, oznakowanie i kolizje z kabiny. Bez uzgodnienia nie uruchamiano Unity. Brak renderów High clear/overcast i pomiarów streamingu, VRAM oraz tekstur. Progi 5 GB i 256 MB to WORKING_VALUE.
