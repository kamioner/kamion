# g25-bajty-s25 · B-616 · Wskazać obiekty odpowiadające za największą różnicę rozmiaru sceny i danych KTL

Fala 25 · M (WORKING_VALUE). Cel gracza — Wyjaśnij różnicę w miejscu zajętym przez kafel.
Start od 625905a21. Bez zależności od innych kart fali.
D104 · Przeczytaj docs/adr/0546-kafel-runtime.md. Tylko prototyp, bez migracji i domykania regionów.

## Zakres
Tylko odczyt — `tools/tilelab/audit.py`.
Napisz analizator pary GLB i KTL tego samego wycinka według tools/tilelab/pack.py. Zlicz unikalne zakresy buforów i sekcji, osobno nagłówki, wyrównanie i zasoby wspólne. Przypisuj bajty do obiektu tylko przy jednoznacznym ID.


Do zapisu poza własnym STATUS.md i dowodami
- `tools/tilelab/wave25_b616.py`
- `tests/gis/test_wave25_b616.py`

## Odbiór
CSV według malejącej bezwzględnej delty z zachowaniem znaku i resztą bez przypisania. Suma po każdej stronie równa długości pliku. Testuj współdzielony mesh, brak pary i ucięty plik. Przy braku pary rzeczywistej użyj małej pary testowej i oznacz wynik terenowy UNVERIFIED.


Uruchom z worktree `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave25_b616.py`. Bez Unity i tworzenia venv.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-616 w docs/owner/BACKLOG-S25.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane syntetyczne oznacz WORKING_VALUE. Bez zmian ProjectSettings, Packages, asmdef, scen, prefabów, Data/raw/derived i generated, kasowania meta, push i scalania. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g25-bajty-s25/WYNIKI.md.
