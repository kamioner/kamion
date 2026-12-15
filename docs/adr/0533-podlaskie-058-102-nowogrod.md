# ADR 0533 — Nowogród, podlaskie-058-102

## Decyzja robocza

Karta 148, siatka ADR 0203 (-42, 2). Przyjmujemy przejazd DW648 od W [690955, 600237.731] do N [692258.909, 601343] jako WORKING_VALUE do zatwierdzenia przez lidera. To ciągła trasa w rdzeniu po 442099866, 442099865 i 230814635. Wspólny odcinek DW645 i DW648 przez most ma osobny wlot W [690955, 600020.977] i S [691367.308, 599295]. Nie łączymy wlotów przez fikcyjny skrót. Na wschodzie DW645 ma rozdzielone jezdnie. Kontrole grafu w obu kierunkach nie potwierdzają legalności dla konkretnej ciężarówki.

## Źródła i odtworzenie

Zachować indeks prep3 dla 2007, NMT 2025 PL-EVRF2007-NH, orto 2024 i OSM podlaskie-261108. Prywatne katalogi stagingu według ADR 0166 i recepty. Przez wgpy.cmd z KAMION_OFFLINE=1 uruchomić tools/worldgen/build_region.py --region podlaskie-058-102 --offline-index, potem tools/worldgen/roads/build_world.py --region podlaskie-058-102 --check-route. Pod slotem heavy powtórzyć build_world z --context --refresh-restrictions zamiast --check-route, następnie scripts/export-route.py --region podlaskie-058-102. KRTG odtworzyć przed importem.

## Konsekwencje

Przejazd startowy ma 876 punktów, bez przeszkód w próbkach GIS. Brak produktów sąsiadów do porównania. Na dw_1 i dw_13 przekroczono porównawczy próg High regionu C. Sprawdzić most, lokalny wlot DW648 i rozdzielenie jezdni DW645 w playerze. Bez ręcznego przypisywania typologii na podstawie granic ADMS_A. Odbiór wizualny i wydajnościowy pozostaje otwarty. Dowody w artifacts/tile-podlaskie-058-102-s25/WYNIKI.md.
