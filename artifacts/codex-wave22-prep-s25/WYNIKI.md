# Fala 22 · przygotowanie DW676 do Supraśla

Gałąź `codex-wave22-prep-s25`. Pakiet obejmuje 8 kafli etapu 4.
- Skrypty wykonawcze 0 → 4. Podglądy prepare, chain, reimport i final zakończone kodem 0 (whatif.txt).
- Cache 0 → 36 rastrów. 28 rekordów sprawdzono względem weryfikacja.csv pobrania etapu 4, osiem uzupełniono z lokalnych manifestów. Potwierdzono SHA-256 wszystkich rastrów i sześciu paczek (wejscia.txt).
- NMT 2025 obejmuje 18 godeł. ORTO obejmuje 17 godeł z 2024 i jedno z 2022 (N-34-107-A-d-4-3). Przy odbiorze obejrzeć zmianę rocznika.
- Pomiar bboxów dał 9 wspólnych boków: 7 między nowymi kaflami, 1 z Wygodą i 1 boczny z dk8-wasilkow-01. Brak dodatkowych boków z etapami 1–3. Pary w pliku wspolne-boki.csv.
- Cztery zestawy budżetowe GIS i test etapu 4: 74 zaliczone w 59,60 s (testy.txt).
- Zmiany: Data/Plans/d67-etap4/cache.csv, STATUS.md, artifacts/regen-wave-22-s25/{prepare,chain,reimport,final,common}.ps1, catalog.py, check-corridors.py, README.md oraz niniejsze dowody.
- Zgodnie z zakresem przygotowawczym Unity, ingest i build_world nie były uruchamiane. NoData, fizyczne przejazdy i porównanie PNG High clear/overcast przed i po czekają na przebieg wykonawczy.
- Lider: po integracji i odbiorze fali 21, na gałęzi wykonawczej regen-wave-22-s25 wykonać `pwsh artifacts/regen-wave-22-s25/prepare.ps1 -Wave21Accepted`. Kolejne polecenia zawiera README.md pakietu.
