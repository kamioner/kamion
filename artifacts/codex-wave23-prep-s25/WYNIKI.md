# Wyniki · fala 23, etap 5 DK8 N

Gałąź `codex-wave23-prep-s25`. Pakiet wykonawczy w commicie `a7c276e00`.
Przed → po przygotowaniu: 0 → 1 pakiet fali 23, 0 → 6 sprawdzonych wywołań -WhatIf. Świat: 0 nowych wygenerowanych kafli.
Plan: 17 kafli 02–18, 17 szwów od kotwicy 01. Pilot obejmuje 02–03.
Pliki pakietu w artifacts/regen-wave-23-s25: README.md, common.ps1, prepare.ps1, chain.ps1, reimport.ps1, final.ps1, catalog.py i check-corridors.py. Przebieg prac zapisano w STATUS.md.
Dowody: whatif.log (prepare, pilot, pełny chain, reimport jednego i wszystkich kafli, final), budgets.log (63/63), offline.log (11/11), restrictions.log (17/17 dla etapu 5).
Assert-Inputs prawidłowo odmówił odbioru obecnego cache: dk8-korycin-02, NMT N-34-107-A-c-2-2 (cache.log). Po scaleniu danych trzeba ponowić weryfikację rzeczywistych plików i SHA.
Odbiór trasy po build_region, pomiar szwów, graf po eksporcie, porównanie PNG High clear/overcast oraz pomiar playera czekają na przebieg lidera. Unity, ingest i build_world nie były uruchamiane.
Następny krok lidera po integracji danych i odbiorze fali 22: w worktree regen-wave-23-s25 wykonać `pwsh artifacts/regen-wave-23-s25/prepare.ps1 -Wave22Accepted`, następnie `pwsh artifacts/regen-wave-23-s25/chain.ps1 -Pilot`.
