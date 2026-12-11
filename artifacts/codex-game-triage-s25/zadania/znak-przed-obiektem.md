# B-240 · Znak skrajni przed przeszkodą

Rozmiar S (WORKING_VALUE). Odbiór obejmuje pytest, VQA High po imporcie. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

B-16/B-18 mają ostrzegać przed wjazdem na obiekt w danym kierunku, także przy krótkim łańcuchu drogi.

`limit_signs` (`f8791df9f`) przycina stację do zakresu łańcucha; bezwzględna różnica ukrywa stronę granicy. ADR 0307 §2 i ADR 0358.

## Zamknięta lista zapisu

- `tools/worldgen/streetscape/limit_signs.py`
- `tests/gis/test_limit_signs_0307.py`
- `artifacts/codex-game-triage-s25/s25-znak-przed-obiektem/STATUS.md`, `artifacts/codex-game-triage-s25/s25-znak-przed-obiektem/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-znak-przed-obiektem/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Mierz odległość wzdłuż kierunku dojazdu od wejścia na obiekt. Kiedy na łańcuchu brak miejsca na poprawny znak, podaj w raporcie przyczynę i nie emituj znaku za granicą. Zachowaj istniejące progi oraz stronę montażu.
3. Pytest: łańcuch krótki w obu kierunkach, obiekt częściowo przed początkiem, normalny dojazd, współrzędne lica i podpisana odległość. Każdy emitowany znak ma pomiar przed obiektem w zadanym kierunku, a normalny przypadek zachowuje geometrię.
4. Zachowaj kadr dojazdu do mostu w Tykocinie i sprawdź oba kierunki High. Jeśli poprawka dotyczy wyłącznie fixture, dopisz brak potwierdzonego odpowiednika w danych i zachowaj kadr kontrolny istniejącego mostu.

## Uruchomienie i raport

Unity potrzebne do odbioru wizualnego po imporcie. Pytest działa bez Unity. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-znak-przed-obiektem`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-znak-przed-obiektem`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
