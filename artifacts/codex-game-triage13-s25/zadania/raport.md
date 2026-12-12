# g13-raport-s25 · B-081 · Licznik wykonanych prób jazdy

rezerwa regresyjna · S (WORKING_VALUE). Temat obsłużony w kodzie lub dokumentacji. Tylko dodatkowa regresja po decyzji lidera. Nie otwieraj ponownie B-081. Najpierw porównaj istniejące testy. Jeśli pokrywają cały przypadek, zgłoś duplikat z nazwą testu.

## Zakres
Punkt odniesienia w repozytorium `game/Assets/_Project/Tests/PlayMode/VehicleLabTests.cs`.
Dodaj czytnik NUnit XML liczący przypadki VehicleLabTests z nazwą zestawu i statusem. Oddziel pominięte od wykonanych. Nie utrwalaj historycznej liczby prób.

Do zapisu poza własnym STATUS.md i dowodami
- `tests/gis/test_wave13_raport.py`
- `tools/perf/wave13_raport.py`

## Odbiór
Próby parametryzowane liczą się osobno, węzły suite i obce klasy odpadają. Brak klasy daje komunikat o braku wyniku zamiast sukcesu.

Testy na danych syntetycznych w katalogu tymczasowym, bez sieci. Uruchom `cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tests/gis/test_wave13_raport.py`. Dołącz log i przykład wyniku.

Pracuj tylko na własnej gałęzi w osobnym worktree. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06* i wpis B-081. Bez importu świata, zmian ustawień, pakietów, asmdef, zasobów wspólnych i kasowania meta. Polecenia na pierwszym planie. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g13-raport-s25/WYNIKI.md. Bez push i scalania.

