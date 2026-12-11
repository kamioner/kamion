# B-175 · Powrót do menu podczas doczytywania

Rozmiar M (WORKING_VALUE). Odbiór obejmuje EditMode i PlayMode, VQA High. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Powrót do menu podczas aktywacji sąsiada ma pozostawić Boot responsywny i pozwolić rozpocząć następną jazdę.

WorldStreamer.StartLoad/ProgressLoads/OnDestroy (`2bdb2ef41`), ADR 0235 i 0273. Sprzątanie dzierżaw istnieje, a `allowSceneActivation` zależy od żywego streamera.

## Zamknięta lista zapisu

- `game/Assets/_Project/World/Runtime/Streaming/WorldStreamer.cs`
- `game/Assets/_Project/Tests/EditMode/StreamingWorkSchedulingTests.cs`
- `game/Assets/_Project/Tests/PlayMode/WorldStreamingPlayModeTests.cs`
- `artifacts/codex-game-triage-s25/s25-streaming-powrot/STATUS.md`, `artifacts/codex-game-triage-s25/s25-streaming-powrot/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-streaming-powrot/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Odtwórz wyjście przed 90%, po dojściu do 90% i po aktywacji. Zapewnij odblokowanie kolejki Unity, rozliczenie późnego ukończenia i sprzątanie wyłącznie scen oraz dzierżaw tej sesji. Zostaw normalną kolejność aktywacji podczas jazdy.
3. EditMode `StreamingWorkSchedulingTests` pokrywa jednokrotne zwolnienie dzierżawy, w tym ponowne sprzątanie. PlayMode `WorldStreamingPlayModeTests` potwierdza brak pozostawionej sceny i ukończenie kolejnego ładowania, również przy ponownym starcie tego samego regionu.
4. Para scen z istniejącego testu szwu i powrót do Boot. Zapisz liczbę pozostawionych scen, dzierżaw i spóźnionych callbacków oraz widok po ponownym starcie.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-streaming-powrot`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-streaming-powrot`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
