# Wyniki · codex-preflight-25-27-s25

Gałąź `codex-preflight-25-27-s25`, baza `5c95cd8e4`. Commity danych i testów `343bb1f73`, `9c915004c`. Pełny [raport preflight](../lead-s25/w25-27-preflight.md).

- **Fala 25.** Komplet wejść i 7 kotwic z `d67-full`. Strict KRTG zatrzyma `chain` na zapisanych grafach `s8-01` i Jeronik.
- **Fala 26.** Kotwica `s8-12` z etapu 1 ma cztery lokalne via-way. Warunek katalogu etapu 7 wciąż niespełniony. Raport wskazuje ryzyka strict w nowych kaflach i trzy wspólne boki ciętych mostów S8.
- **Fala 27.** Spójny pilot 01–03 z `dk8-wasilkow-03`. Odbiór wiaduktu `269075493` przed rozszerzeniem. Ryzyko strict w Sokółce przez wykluczoną alejkę w relacji `18943487`.
- **Zmiany.** Dodano 46 plików `overrides.yaml` z pustą listą (0/46 → 46/46). Zakazy OSM 46/46. Cache 238/238 wierszy. Uzupełniono dwa testy regresji i `STATUS.md`.
- **Weryfikacja.** 188 kontroli wejść, 88 testów planu i czterech budżetów, 2 testy definicji/noStart, 11 wywołań `-WhatIf`, 3 bramki `inputs` w trybie odczytu. Obejrzano archiwalne PNG kotwic i ortofoto wiaduktu. Logi i PNG są obok tego pliku.
- **Do wykonania w falach.** Unity, generatory, nowe kadry High clear/overcast i jazda odbiorowa. Preflight użył lokalnych danych. Wynikowe IDW i rzędne jezdni mają status `UNVERIFIED`.

**Dla lidera** — przenieść commity danych przed przygotowaniem fal, rozwiązać strict KRTG na kotwicach fali 25, potem w jej worktree wykonać `pwsh -File artifacts/regen-wave-25-s25/prepare.ps1`. Publikacja etapu 7 odblokuje `prepare` fali 26.
