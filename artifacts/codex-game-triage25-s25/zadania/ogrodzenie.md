# g25-ogrodzenie-s25 · B-620 · Wykryć ogrodzenie przecinające dojazd po uproszczeniu obrysu działki

Fala 25 · M (WORKING_VALUE). Cel gracza — Sprawdź, czy po uproszczeniu da się wjechać na plac.
Start od 625905a21. Bez zależności od innych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji i domykania regionów.

## Zakres
Tylko odczyt — `tools/worldgen/ktl/parcels.py`.
Przyjmij obrysy przed i po, otwór bramy i korytarz przejazdu zestawu w jednym lokalnym układzie metrycznym. Odejmij bramę od odcinków ogrodzenia. Porównaj przecięcia z wnętrzem korytarza, oddziel styczność.


Do zapisu poza własnym STATUS.md i dowodami
- `tools/tilelab/wave25_b620.py`
- `tests/gis/test_wave25_b620.py`

## Odbiór
Podaj ID działki, odcinek, pozycję i długość nowego wtargnięcia. Testy obejmują ścięty wklęsły narożnik, przejazd przez bramę, wcześniejszą kolizję i odwrotny porządek wierzchołków.


Uruchom z worktree `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave25_b620.py`. Bez Unity i tworzenia venv.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-620 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-ogrodzenie-s25/WYNIKI.md.
