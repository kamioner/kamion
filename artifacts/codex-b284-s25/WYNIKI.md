# B-284 · Zakończenie procesu playera PC

**PASS offline** na gałęzi `codex-b284-s25`. Baza `95d0da7d5`, implementacja `18b1380f1`. Sprawdzenie kodu, HANDOVER i raportów wykazało, że B-224 i B-249 dotyczą śladu. B-284 dotyczy zakończenia procesu. [Zgłoszenie i kryterium odbioru z rundy 13](../codex-backlog-r13-s25/WYNIKI.md)

| Metadane jednego śladu | Przed · kod / werdykt / bramka | Po · kod / werdykt / bramka |
|---|---|---|
| Kod 0 | 0 / PASS / tak | 0 / PASS / tak |
| Kod 3 | 0 / PASS / tak | 2 / INVALID / nie |
| Kod −1, proces zakończył się sam | 0 / PASS / tak | 2 / INVALID / nie |
| Timeout wrappera, jawna flaga | 0 / PASS / tak | 2 / INVALID / nie |
| Historyczny kod −1 bez flagi | 0 / PASS / tak | 2 / INVALID / nie |
| Archiwum bez metadanych | 0 / PASS / tak | 0 / PASS / nie |

- **Dowody.** Identyczne SHA-256 `run.json`, `frames.csv`, `memory.csv` i `process.csv` przed i po. Ślad syntetyczny ma 6000 klatek, 5666 po rozgrzewce i p99 15 ms. Zgodność śladu potwierdzona we wszystkich wariantach. Obejrzano obie plansze PNG. [Log przed](parser-przed.log) · [Log po](parser-po.log) · [Raport kodu 3](po/exit-3.md) · [Raport timeoutu](po/timeout.md) · [Raport archiwum](po/archiwum.md)
- **Wrapper.** 10/10 prób na atrapach w PowerShell. Dla kodu 0 z `run.json` zwrócił 0. Kod 3, kod −1, timeout i brak `run.json` dały po 2, zarówno z parserem, jak i z `-NoParse`. Uszkodzony lub niepoprawny typ metadanych parser zgłasza z kodem 2. [Log wrappera](wrapper.log) · [Próba wrappera](proba-wrappera.ps1) · [Próba parsera](proba-parsera.py)
- **Regresje.** 182/182 w `tools/pcperf/tests` i czterech bramkach GIS (`test_budget_0221.py`, `test_typology_0238.py`, `test_world_v31.py`, `test_hero_bridge.py`). Wznawianie pomiarów PC 1/1. [Pytest PC i GIS](pytest.log) · [Pytest wznawiania](pytest-resume.log)
- **Zmienione pliki.** `scripts/pc-metrics.ps1`, `tools/pcperf/pc_metrics.py`, `tools/pcperf/tests/test_pc_metrics.py`, `tools/pcperf/README.md`, `docs/adr/0266-bramki-budzety-pc.md`, `STATUS.md` oraz ten raport w `artifacts/codex-b284-s25`.
- **Odbiór live.** Player #12, pomiary na rzeczywistym PC i nowe ujęcia Unity High clear/overcast są `UNVERIFIED`. Próby offline nie uruchamiały Unity ani przebudowy świata. Kafle do odświeżenia: brak.
- **Następny krok lidera po publikacji #12.** Przejrzeć `git log --first-parent --oneline 95d0da7d5..codex-b284-s25`. Na gotowym playerze wykonać `pwsh scripts/pc-metrics.ps1 -Exe <Kamion.exe> -Scene DrivingLab -Tier High -Fps 60 -VSync 0 -Class zalecany -OutDir <nowy-katalog>`. Zachować SHA EXE, `contentHash` i komplet raportów. W kopiach tego samego pomiaru podmienić wyłącznie metadane na kod 3, kod −1 i timeout oraz usunąć metadane w kopii archiwalnej. Uruchomić parser z `--class zalecany` i porównać kod, werdykt, powód i bramkę z tabelą. Jeśli ten odbiór obejmuje ujęcia mapy, lider po sprawdzeniu `PHONE_RUN` zajmuje slot heavy, wykonuje `scripts/visual-qa.ps1 -Scene DrivingLab -Tier High -BuildTarget Win64 -Pc -Lighting clear` i odpowiednik `overcast` w osobnych katalogach, ogląda PNG i zwalnia slot.

Propozycja wiersza do statusu lidera

| ID | Status | Dowód i pozostały odbiór |
|---|---|---|
| B-284 | PASS offline | Kody 3 i −1 oraz timeout dają exit 2 z powodem i wykluczają bramkę. Archiwum zachowuje wynik budżetu bez zaliczenia bramki. 183/183 pytest, 10/10 prób wrappera. Potwierdzić na playerze #12. Kafle: brak. |

![Przed poprawką](przed.png)
![Po poprawce](po.png)
