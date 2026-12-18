# ADR 0774 — Kuźnica, podlaskie-115-121

Karta 388, plan 125, siatka ADR 0203 (15,21). Odbiór zablokowany. Zachować blokadę z blocked261-573.csv do decyzji lidera o masce granicy lub dodatkowym źródle. Nie uzupełniać luk wysokością kotwicy.

EPSG:2180 [807691,638207,809739,640255]. Kotwica (808715,639231,179.01 m PL-EVRF2007-NH). GUGiK 2025, NMT bez danych na 1 734 879 z 4 198 401 węzłów rdzenia i 1 852 655 z 4 464 769 z buforem. Audyt prep5 remaining.log podaje lukę PRG/BDOT 2 384 426 m². Orto 2024 ma pełną maskę, lecz czarny obszar na wschodzie. Widać roboty na łuku zachodnim. Osie OSM z 2026 nie mają tu tagu construction. Stan bieżący UNVERIFIED.

## Szew z ADR 0613

W na X 807691. OSM Geofabrik podlaskie-261108 © OpenStreetMap contributors ODbL. Siedem przecięć grafu 114-121 zgodnych do 0,001 m w XY. Cztery dodatkowe track w PBF. DK19 wjazd 1271826150 Y 639393.049, powrót 1271826148 Y 639407.135, po dwa pasy jednokierunkowe, 100 km/h wg tagów. Brak innych przecięć ref=19 z ramką. Drogi 248353378 i 778116275 przecinają W przy Y 638719.398 i 638741.083 i są połączone w obu kierunkach. Problem zamknięcia 0,39 m z ADR 0613 pozostaje otwarty.

Diagnostyka pełnych ways przecinających pole, bez przycinania węzłów i bez walidacji manewrów, wykazała połączenia 1271826150 → 248348550 → 1271826148 oraz 248353378 → 1271826148. Nie znalazła 1271826150 → 248353378. To nie dowodzi zakazu. 248348550 ma hgv=designated. Na innych pasach po stronie M6/P6 m.in. 274707177 i 274707195 mają hgv=no i maxweight=3.5. Nie zatwierdzać trasy ciężarowej bez kontroli dostępu i organizacji przejścia.

Po decyzji o zakresie przygranicznym powtórzyć staging i sprawdzić oba kierunki w generatorze oraz w playerze z 114-121. Szwy N/S i wysokości UNVERIFIED. E poza planem.
