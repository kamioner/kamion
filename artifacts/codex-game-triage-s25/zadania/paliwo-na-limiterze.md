# B-142 · Licznik paliwa przy odcięciu na limiterze

Rozmiar S (WORKING_VALUE). Odbiór obejmuje EditMode i smoke kabiny. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Wyświetlacz przestaje naliczać paliwo w ruchu, gdy istniejący ogranicznik wymusza pełne odcięcie zasilania w potwierdzonym stanie napędu.

`CabDisplaySource.Sample` obcina moc, a `FuelFlowModel` narzuca podłogę jałową. `VehicleModel.SpeedLimiterFactor` ma udokumentowaną wartość 0 przy odcięciu. Kod produkcyjny `32f4291b2` i `59ebf603c`.

## Zamknięta lista zapisu

- `game/Assets/_Project/UI/CabDisplays/CabDisplaySource.cs`
- `game/Assets/_Project/Input/CabInstrumentModels.cs`
- `game/Assets/_Project/Tests/EditMode/TurnSignalAndInstrumentTests.cs`
- `artifacts/codex-game-triage-s25/s25-paliwo-na-limiterze/STATUS.md`, `artifacts/codex-game-triage-s25/s25-paliwo-na-limiterze/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-paliwo-na-limiterze/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Ogranicz zmianę do jawnie potwierdzonego odcięcia, na biegu i przy połączonym napędzie. Rozróżnij bieg jałowy, rozłączone sprzęgło i pracujący silnik. Zachowaj obecny model BSFC poza tym przypadkiem. Z ogólnym odcięciem po odjęciu gazu poczekaj na dane.
3. EditMode `TurnSignalAndInstrumentTests`: na identycznym oknie czasu porównaj zużycie przy pełnym odcięciu, aktywnej częściowej interwencji, postoju na jałowym i wyłączonym silniku. Podaj przepływ i przyrost licznika. Trakcja i wartości fizyki zostają bez zmian.
4. High clear/overcast w kabinie, zrzuty komputera pokładowego. Przejazd z rejestrowanym `SpeedLimiterFactor` i tym samym trybem wyświetlacza.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-paliwo-na-limiterze`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-paliwo-na-limiterze`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
