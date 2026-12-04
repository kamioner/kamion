# B-285 · katalog pomiaru PC

**Status: PASS offline.** Gałąź `codex-b285-s25`, commit poprawki `7763d28c0`. Źródła zadania: `artifacts/codex-backlog-r13-s25/WYNIKI.md` (runda 13, TOP-20 poz. 2), ADR 0266 i ADR 0333. W kodzie i wcześniejszych raportach brak wdrożenia B-285.

- **Przed:** 0/8 prób. Powtórny start zmieniał `pc-metrics-meta.json`. Zastany `run.json` wystarczył do uruchomienia parsera, gdy atrapa playera niczego nie zapisała. [Log](przed.log)
- **Po:** 8/8 tych samych prób oraz 1/1 dodatkowa próba z nawiasami w ścieżce. Start w nowym lub pustym katalogu zwraca 0 na atrapach. Powtórne użycie zachowuje każdy plik poprzedniej próby bajt w bajt. Przerwanie przed pierwszym zapisem playera pozostawia sam znacznik rezerwacji i blokuje ponowny start. Przy braku `run.json` wrapper zwraca 2 także wtedy, gdy istnieje pasujący do wzorca katalog obok. [Próby B-285](przypadki-po.log)
- `.pc-metrics-run` powstaje atomowo przed uruchomieniem playera. `-OutDir` wskazuje wspólny katalog danych playera, próbek procesu i raportu. Wywołania seryjne przenoszą poprzednie próby do `previous-attempts`, a stdout zapisują obok katalogów pomiaru.
- **Testy:** 102/102 PC i dystrybucja, w tym test wznowienia buildu #11. Cztery bramki GIS 77/77. Pięć zmienionych skryptów PowerShell przeszło analizę składni. [PC](po.log) · [GIS](gis.log)
- **Zmienione pliki:** `scripts/pc-metrics.ps1`, `scripts/pc-metrics-run.ps1`, `scripts/sysload-sampler.ps1`, `artifacts/build11-s25/measure.ps1`, `tools/pcperf/sweep/run.ps1`, `tools/pcperf/README.md`, `tests/dist/test_pc_metrics_outdir.py`, `STATUS.md` oraz ten raport i dowody.

![Przed — log prób offline](przed.png)
![Po — log prób offline](po.png)

- **Zakres odbioru:** obie plansze obejrzane. Unity, visual-qa High clear/overcast, pełne serie i pomiar rzeczywistego playera pozostają `UNVERIFIED`. Zmiana dotyczy zapisu pomiaru PC. Kafle do odświeżenia: brak.
- **Dla lidera po publikacji #12:** przejrzeć `git log --first-parent --oneline f6acd79f1..codex-b285-s25`. W projekcie integracyjnym uruchomić gotowy build: `pwsh scripts/pc-metrics.ps1 -Exe $exe -Scene knyszyn-w -Tier High -Fps 60 -VSync 0 -Class zalecany -OutDir $fresh`. Sprawdzić `exeSha256`, `contentHash`, `Player.log`, pliki rejestratora i sondy oraz `screen.png`. Powtórzyć polecenie z tą samą ścieżką i potwierdzić błąd przed uruchomieniem playera oraz zachowanie SHA-256 wszystkich plików. Visual-qa High clear/overcast wykonać w odbiorze #12 według BUILD-12, z blokadą PHONE_RUN i slotem heavy.

| ID | Obszar | Propozycja statusu |
|---|---|---|
| B-285 | PC / ponowne użycie katalogu | PASS offline. Nowy lub pusty `-OutDir` rezerwowany przed startem, poprzednie dane zachowane. 9/9 prób. Odbiór na gotowym playerze #12 po integracji. |
