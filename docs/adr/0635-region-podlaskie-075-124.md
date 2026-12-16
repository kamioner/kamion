# ADR 0635 — Grajewo, podlaskie-075-124

16.12.2026 • karta 249 • WORKING_ASSUMPTION • ADR 0166, 0203

## Decyzja

Trasa kontrolna DW665 W–N prowadzi od [725771, 645935.846] do [726328.593, 646399] w EPSG:2180. Zachowujemy przebieg OSM 261108 bez korekt. Na orto GUGiK 2024 oś przebiega po jezdni, przy W widać poszerzenie. Trzy wjazdy service dzieli wzdłuż osi 184,951 i 106,689 m. Orto pokazuje też inne zjazdy polne. Nie ma podstaw do odtwarzania pierzei ani drugiego rzędu domów. BDOT10k 2004 identyfikuje 71,8 m² stacji transformatorowej obok turbiny. Bryła shed i widoczność turbiny wymagają oceny w playerze.

## Konsekwencje

NMT 2025, kotwica [726795, 645375, 134.32]. Graf ma pięć składowych silnie spójnych. DW665 działa w obu kierunkach, 7 węzłów, OSM maxaxleload 11,5 t, przy W układ 2+1 ze skrętem w prawo w kierunku W. Brak tagów budowy i zakazu HGV na trzech drogach DW665 oraz relacji zakazu skrętu w kaflu. Aktualna organizacja ruchu UNVERIFIED.

Szwy N i E bez FAIL. W i S wymagają par. Na S osobno sprawdzić w playerze ResolveClosures dla 1162758581 i 263552675, x 727320,417 i 727324,757 na y 644351. Poza trasą lane_blind_end na 263552675. Bez ręcznej zmiany grafu do weryfikacji z 075-123.

## Odtworzenie

Prywatny staging według manifestów prep4, wgpy.cmd, KAMION_OFFLINE=1, PYTHONUTF8=1. build_region.py --region podlaskie-075-124 --offline-index, następnie pod heavy roads/build_world.py --region podlaskie-075-124 --check-route i powtórzenie z --context --refresh-restrictions zamiast --check-route. scripts/export-route.py --region podlaskie-075-124. Dowody w artifacts/tile-podlaskie-075-124-s25/WYNIKI.md.
