# B-055 — wspólny styk pasa 09R/27L i łąki Krywlany

Status: propozycja do integracji po fali 20. Kontrola offline wykonana. Odbiór High w Unity po odtworzeniu obu kafli.

## Podstawa

ADR 0196 i 0202 opisują istniejące oznakowanie, zielony płot i wcześniejszą weryfikację wałów. Recenzje s19-0179 i s20-0196 wskazują słabą czytelność pasa i powtarzalne plamy trawy w kadrze. ADR 0242 pozostawia elementy lotniska otwarte. K64 w `research/krywlany-airfield-s21` zawiera ortofoto GUGiK 2025, pomiary NMPT, kadry z drogi i analizę widoczności. Zgodność bieżących plików NMT obu kafli z zapisanymi sumami SHA-256 potwierdzono przed odczytem przekrojów.

## Decyzja

- Zachować rzeźbę NMT. W 131 przekrojach w pasmach dawnych wałów, 35–85 m na S i 45–95 m na N, brak grzbietu o wyniosłości powyżej 0,8 m według metody ADR 0202. Grzbiet o wyniosłości 1,95 m po stronie południowej Dojlid leży w zaroślach, w pasie przesunięć 150–220 m.
- Obie strony łączą się na E 779019 od N 589846,6 do 589877,4. Paving z `tile_edge` zachowuje końce obrysu przy czyszczeniu poligonów i pomija kołnierz w poprzek styku. Wysokości blendują do wspólnych próbek NMT na ostatnich 8 m. To `WORKING_VALUE`. Wspólny układ UV utrzymuje fazę tekstury po obu stronach.
- `runway_asphalt` używa istniejącego `asphalt_sma_fresh` na pasie i zachodniej drodze kołowania A. Tint jest `WORKING_VALUE`. Źródło skanu CC0 to `asphalt_pit_lane`, z atrybucją w `docs/LICENSES.md`. Geometria 27 L, szerokości linii, piąta kreska osi i dane ogrodzenia pochodzą z ADR 0202.
- `mown_meadow` ma wspólny poligon EPSG:2180 dla obu kafli. Obrzeże trawy wtapia się przez 22 m, a pole zmienności koloru jest liczone we współrzędnych świata. Zasięg koszenia to estymacja K64-015, a parametry mieszania to `WORKING_VALUE`. Wpis modyfikuje maski B/A na miękkim podłożu.
- W `bialystok-krywlany` stary hangar ma ciemne pokrycie, ściany i dachy oparte o LoD2 osobno dla bryły głównej i skrzydła. Hangar aeroklubu ma uproszczoną bryłę z płaskim dachem na 8,8 m wg K64-027. Kolor i detale elewacji aeroklubu do potwierdzenia aktualnym zdjęciem. Kamera K64 przy północno-wschodnim płocie dostaje dodatkowy kadr z teleobiektywem. Główna kamera 0196 służy do porównania A/B.

## Integracja

Odtworzyć `bialystok-krywlany` i `bialystok-dojlidy`. Po imporcie obu kafli zbadać styk z sąsiadem oraz kadry `krywlany_runway`, `krywlany_runway_alt`, `krywlany_runway_paint` i `krywlany_road_p11_080` w PC High clear i overcast. W podglądzie offline po ujednoliceniu styku różnica wysokości powierzchni spadła z 11,32 mm do 0,31 mm. Układ 27 L ma nadal 2796 trójkątów farby łącznie z pozostałym oznakowaniem pasa. Dowody i ograniczenia podglądu opisuje `artifacts/codex-b055-krywlany-s25/WYNIKI.md`.
