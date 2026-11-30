# Wyniki · codex-wave19-prep-s25
Gałąź przygotowawcza: codex-wave19-prep-s25. Pakiet wykonawczy: artifacts/regen-wave-19-s25.
Zakres kolejki: 4 nowe DW669 + 10 nowych S8 W/DW671 + 3 przebudowy. Porosły oraz 14 nowych kafli mają krok build_region.
Pliki: README.md, common.ps1, prepare.ps1, chain.ps1, reimport.ps1, final.ps1, catalog.py, check-corridors.py, shim/uv.cmd i shim/uv-shim.ps1 oraz STATUS.md i niniejsze dowody.
Katalog gry przed/po przygotowaniu: 54 → 54. Test rejestracji na kopii: 54 → 68 unikalnych ID, drugie wywołanie identyczne bajtowo. Zestaw docelowy to istniejący Data/build_regions.d67-etap1.json.
Budżety: 63 passed w 85,44 s na obecnej geometrii. Cztery wejścia -WhatIf przeszły. Brak katalogu run po podglądach i odmowie prepare.
W tej gałęzi 20/106 wierszy arkusze.csv ma LOKALNIE, 86 czeka. Brakuje potwierdzenia 21 powiązań kafel–paczka dla trzech produktów powiatu 2013.
Według raportu codex-gugik-etap1-s25 pobrano 47/47 plików, osiągnięto pokrycie bbox 14/14 i uzupełniono 106/106 wierszy. Start wymaga integracji tej gałęzi, odbioru NoData i roczników na szwach oraz integracji poprawek Porosł/Knyszyńskiej i DDR.
Próba kontroli obecnych linków wykazała brak ciągłego DW669. Docelowe linki trzeba wyprowadzić ze świeżych pasów po pierwszym build_region/build_world, zgodnie z szwy.csv. Finał wykrywa brak korytarza.
Dowody: budgets.log, whatif.log, prepare-blocked.log, catalog-fixture.log, corridors-before.log.
Unity, ingest, build_region, build_world, import, player i VQA nie były uruchamiane. Liczba nowych scen utworzonych w tym zadaniu: 0. Geometria, przejazdy, pary PNG i budżety po regeneracji: UNVERIFIED.
Następny krok lidera: git diff --stat e621891d4^..codex-wave19-prep-s25, następnie po integracji danych i poprawek pwsh artifacts/regen-wave-19-s25/prepare.ps1 -WhatIf. Kolejność wykonania w README.md.
