# B-147 · Migracja zapisanych przypisań

Rozmiar S (WORKING_VALUE). Odbiór obejmuje EditMode, smoke ustawień. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Odczytaj i zmigruj starsze przypisania z poprawnego JSON niezależnie od białych znaków.

`InputBindingsStore.RenameActions` (`bee7a6cb7`) szuka dwóch układów odstępów po dwukropku. ADR 0264 §4.

## Zamknięta lista zapisu

- `game/Assets/_Project/Input/InputBindingsStore.cs`
- `game/Assets/_Project/Tests/EditMode/StartupPersistenceTests.cs`
- `artifacts/codex-game-triage-s25/s25-zapis-przypisan/STATUS.md`, `artifacts/codex-game-triage-s25/s25-zapis-przypisan/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-zapis-przypisan/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Ogranicz migrację nazw do pola akcji w odpowiednim obiekcie wiązania, z zachowaniem starszych dokumentów i odzyskiwania uszkodzonego pliku.
3. EditMode `StartupPersistenceTests` na kopiach: schemat 0, bieżący i przyszły ze strukturą zagnieżdżoną, LF/tab/spacje, literały z nazwą akcji poza jej polem, uszkodzony JSON. Porównaj znaczenie wszystkich wartości poza polem akcji i skuteczność naciśnięcia zmigrowanego przycisku w grze.
4. Smoke menu przypisań z tymczasowym profilem i kontrolna para High clear/overcast po uruchomieniu jazdy tym samym urządzeniem.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-zapis-przypisan`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-zapis-przypisan`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
