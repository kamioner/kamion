# g26-zrodla-s25 · B-730 · Wykryć brak źródeł GUGiK lub OSM przed startem zadania kafla

Fala 26 · M (WORKING_VALUE). Cel gracza — Zatrzymaj start zadania kafla, gdy nie można odczytać wymaganych źródeł.
Start od 24702b62f lub potomka. Bez zależności od innych kart fali.
D106 · Archiwum HDD i junction tylko do odczytu. Nie uruchamiaj migracji, nie przenoś ani nie naprawiaj danych. Testy na własnych fiksturach, bez wchodzenia do innych worktree.

## Zakres
Tylko odczyt — `tools/worldgen/build_region.py`, `tools/worldgen/roads/build_world.py`.
Dodaj samodzielny preflight PowerShell. Przyjmij jawny katalog i listę wymaganych identyfikatorów zestawów według manifest_files dla wybranego kafla. Sprawdź kompletność listy OSM i GUGiK, wpisy manifestu, możliwość otwarcia i niezerową długość każdego wymaganego pliku. Bez pobierania, rozpakowania i wywołania generatora.

Do zapisu poza własnym STATUS.md i dowodami
- `scripts/g26-b730-sources.ps1`
- `tests/scripts/test-g26-b730-sources.ps1`

## Odbiór
Na fiksturach sprawdź komplet, brak OSM, brak arkusza GUGiK, pusty plik i niedostępną ścieżkę. Podaj ID, przyczynę i liczbę braków; tylko komplet daje exit 0. Porównaj drzewo źródeł i sumy przed i po. Nie traktuj braku dostępu jako potwierdzonego usunięcia.

Uruchom `pwsh -NoProfile -File tests/scripts/test-g26-b730-sources.ps1`. Dołącz stdout, kody wyjścia oraz przykładową komendę odczytu.

Tylko własny worktree i gałąź. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, B-730 w docs/owner/BACKLOG-S26.md i docs/11_DECYZJE_WLASCICIELA.md. Generuj próby kodem, dane prób oznacz WORKING_VALUE. Bez importu świata, zmian ProjectSettings, Packages, asmdef, wspólnych scen, prefabów, kasowania meta i zapisu do Data. Bez cudzych marek i usług mapowych Google. Tylko pierwszy plan. Po każdym kroku commit WIP i STATUS.md z następną komendą. Wyniki przed i po do artifacts/g26-zrodla-s25/WYNIKI.md. Bez push i scalania.
