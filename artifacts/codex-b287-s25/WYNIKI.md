# B-287 · odbiór offline

**Wynik: PASS.** Gałąź `codex-b287-s25`, baza `f6acd79f1`, wdrożenie `3259737fd`. W HANDOVER i wcześniejszych raportach znaleziono zgłoszenie z rundy 13. Kod bazowy odtworzył usterkę.

| Próba syntetyczna | Przed | Po |
|---|---|---|
| High, jeden `INVALID` | 3 użyte, ranga 2/3, opublikowane 3 współczynniki | 2 użyte, 1 wykluczona (`invalid_verdict`), ranga 2/3, `insufficient_samples` |
| Medium, współliniowość | 3 użyte, ranga 2/3, opublikowane 3 współczynniki | 3 użyte, 0 wykluczonych, ranga 2/3, `rank_deficient` |
| Low, pełna ranga | 5 użytych, współczynniki 2 / 3 / 4 | 5 użytych, 0 wykluczonych, ranga 3/3, współczynniki 2 ms / 3 ms na mln trójkątów / 4 ms na tys. draw calls, 1805/2000 losowań bootstrap o pełnej randze |
| Brak Ultra | Exit 1, wyjątek, brak `fit.json` | Exit 0, Ultra `no_candidates`, 0 użytych, ranga 0/3, wyniki pozostałych tierów zapisane |

**Zmienione pliki** · `tools/pcperf/sweep/analyze.py`, `tools/pcperf/tests/test_sweep_analyze.py`, `tools/pcperf/README.md`, `STATUS.md` oraz ten katalog dowodowy. Podstawy doboru to protokół D83 (tier potwierdzony przez player, 1000 FPS, VSync 0) i semantyka werdyktów ADR 0266. Flaga obciążenia pozostaje informacją z D83. Filtr dat jest objęty B-286. [Runda 13](../codex-backlog-r13-s25/WYNIKI.md) · [Raport D83](../../docs/reports/PC-BUDGET-2026-11-16.md) · [ADR 0266](../../docs/adr/0266-bramki-budzety-pc.md).

**Dowody** · 172/172 pytest przez `wgpy.cmd` (95 PC i 77 GIS, w tym cztery wymagane bramki). Obejrzano oba PNG z próby High. [Log pytest](pytest.log) · [JSON przed](fit-before.json) · [JSON po](fit-after.json) · [Brak tieru przed](missing-before.log) · [Brak tieru po](fit-missing-after.json) · [CSV po](summary-after.csv) · [Generator dowodów](dowody.py).
![High przed zmianą](high-before.png)
![High po zmianie](high-after.png)

**Zakres odbioru** · Próby dotyczą wyłącznie analizy offline. Aktualny pomiar playera, Unity oraz sceny High clear i overcast pozostają poza wykonanym odbiorem. Surowe archiwum D83 nie było dostępne pod ścieżką z raportu. Kafle do odświeżenia: brak. Kontrola Unity dla tej zmiany: brak, analizator czyta gotowe pliki JSON poza grą. Po publikacji #12 lider może potwierdzić integrację na kopii pomiarów playera z tego samego buildu i API przez `cmd /c C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd -B tools/pcperf/sweep/analyze.py <katalog-kopii-serii>`. Przegląd gałęzi: `git log --first-parent --oneline f6acd79f1..codex-b287-s25`.

Propozycja wiersza do backlogu · **B-287 | PASS offline | Regresja D83: walidacja próbek, liczby wykluczeń i wymóg pełnej rangi | 172/172 pytest | Do integracji po #12**.
