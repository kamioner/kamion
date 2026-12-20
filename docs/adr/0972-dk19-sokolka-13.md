# ADR 0972 — DK19 Wasilków – Sokółka, kafel 13

Odbiór Win64 oczekuje. Zachowujemy definition_only do akceptacji przez lidera.
Po build_region z --offline-index uruchamiamy wgpy.cmd Data/Regions/dk19-sokolka-13/authored_overrides/pending.py.
Generator usuwa flagę i zapisuje standardowe komendy online. Nakładka odtwarza flagę i instrukcje offline oraz przelicza SHA region.yaml. Po odbiorze pominąć nakładkę.

## Decyzja o trasie

Punkt via wewnątrz krawędzi powodował powtórzenie n130740553 → n5476342305 mimo pozytywnego check-route.
Wybieramy n5476342305 na tej samej osi. Po ponownej generacji długość spadła z 2369,11 do 1930,74 m,
liczba próbek z 1185 do 966, węzłów z 9 do 7 bez powtórzeń. Bez zmian geometrii i punktów granicznych.

## Pomiary i granice odbioru

- EPSG:2180, kotwica 790283 / 616703 / 148,02 m PL-EVRF2007-NH. NMT 2025 jak piny 12 i 14, brak luk NMT i orto 2024. Bez porównania rastrów sąsiadów.
- Oś wspólna dla obu kierunków, rozstaw 0 m. Południe 789616,446 / 615679, kąt 44,37°, wschód 791307 / 616320,758, kąt 17,17°. Odchylenia od końców tras 12 i 14 odpowiednio 0,19 i 0,27 mm. Graf kierunkowy ma jedną silnie spójną składową.
- OSM podlaskie-261108, © OpenStreetMap contributors, ODbL. Wszystkie 7 dróg grafu znalezione w PBF. Na DK19 brak tagów budowy i zakazu HGV oraz relacji zakazów skrętu. Stan rzeczywisty UNVERIFIED. Na wszystkich trzech ways DK19 maxaxleload 11,5 t i maxspeed:hgv oraz maxspeed:trailer 70 km/h. Eksport ma ogólne 90 km/h. Obsługę limitu pojazdu sprawdzić w playerze.
- Most 211148001, długość osi 109,913 m. Woda ADR 0210 włączona. Na sześciu porównaniach GUGiK 2024 z rzutem drogi osie dochodzą do szwów. Przy 1119822651 wlot wygląda szerzej, przy 1041483722 brakuje północnego śladu leśnego. Do oceny w playerze także oznakowanie, bariera południowa, woda, podpory i kolizja mostu.
