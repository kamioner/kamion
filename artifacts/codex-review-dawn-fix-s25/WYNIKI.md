# Poranny przegląd 01.12 — wynik poprawek
Gałąź `codex-review-dawn-fix-s25`, ostatni commit kodu `b94e2ba17`. Wszystkie trzy usterki poprawione.
- P1. Sekcja OSM musi zawierać widoczną nazwę ZIP. Pakowarka sprawdza też nazwę w wyrenderowanym THIRD_PARTY_NOTICES. Przypadek z samym komentarzem przechodził przed poprawką, teraz go odrzuca.
- P2. Via można przypisać do wnętrza skierowanej krawędzi. Przy przeciwnej jezdni oddalonej o 6 m poprawna trasa przechodzi, a odwrócona kolejność via nadal blokuje przejazd. Punkty zaokrąglone do centymetrów zachowują przypisanie do węzła.
- P2. Generator sprawdza SHA-256 z manifestu Podlaskiego przed odczytem relacji. Pusty ekstrakt lub utrata wszystkich zakazów wcześniej niepustego kafla blokują zapis całej kolejki.
- Reprodukcje przed/po — 4 nieudane → 4 zaliczone. W obu wariantach pustego PBF zachowano 6/6 istniejących plików.
- Testy dystrybucji, tras, zakazów i czterech bramek budżetowych — 261 zaliczonych, 0 pominiętych. Dodatkowe testy grafów — 19 zaliczonych. Po końcowej korekcie tolerancji ponowiono testy spójności trasy (4/4) i reprodukcje (4/4).
- Kontrola rzeczywistych danych — 53/53 dostępnych tras zachowały dokładnie tę samą sekwencję węzłów co przed zmianami.
- Zmienione pliki produkcyjne — `scripts/package-windows.py`, `tools/worldgen/roads/build_world.py`, `tools/worldgen/navgraph/build_stage_restrictions.py`.
- Testy i zapis prac — `tests/dist/test_package_windows.py`, `tests/gis/test_route_connectivity.py`, `tests/gis/test_stage_turn_restrictions.py`, `STATUS.md`, niniejszy raport.
- Dowody w tym katalogu — `przed.txt`, `regresje-po.txt`, `po.txt`, `grafy.txt`, `trasy.txt` (region, wynik, liczba węzłów przed i po, zgodność), `trasy-przed-tolerancja.txt`.
- Zgodnie z zakresem pominięto Unity, build_world i visual QA High clear/overcast. Nie wygenerowano PNG ani nowego świata. Nie wykonano push ani scalenia.
- Następny krok lidera — przegląd zmian poleceniem `git diff main...codex-review-dawn-fix-s25`, następnie integracja gałęzi.
