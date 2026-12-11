# B-183 · Przyczepność mokrego asfaltu

Rozmiar M (WORKING_VALUE). Odbiór obejmuje EditMode, VQA High i próba hamowania. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Połącz istniejący stan mokrej drogi z kontaktem kół na asfalcie regionu. To etap przyczepności z kontraktu B-183.

`WorldAtmosphere` publikuje `_KamionWet.x`, a `UnityGroundQuery.Raycast` przepisuje `s.Friction` z cache collidera. Raport B-183 i `tests/weather/fixtures/b183.json` opisują macierz. Skale pochodzą z `SurfaceTable` i mają status WORKING_VALUE.

## Zamknięta lista zapisu

- `game/Assets/_Project/Core/RoadWetness.cs`
- `game/Assets/_Project/Core/RoadWetness.cs.meta`
- `game/Assets/_Project/Rendering/Runtime/Sky/WorldAtmosphere.cs`
- `game/Assets/_Project/Vehicle/Runtime/UnityGroundQuery.cs`
- `game/Assets/_Project/Tests/EditMode/RouteGroundTests.cs`
- `artifacts/codex-game-triage-s25/s25-mokry-asfalt/STATUS.md`, `artifacts/codex-game-triage-s25/s25-mokry-asfalt/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-mokry-asfalt/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Przekaż dotychczasowy sygnał wilgotności drogi przez Game.Core, z domyślną wartością 0 i cyklem życia odpornym na zmianę sceny. Oblicz skalę po odczycie cache dla oznaczonego suchego asfaltu, uwzględniając istniejący identyfikator powierzchni. Zachowaj mokrą płytę, inne materiały, fallback dla collidera bez oznaczenia i istniejące zachowanie szyby oraz audio.
3. EditMode `RouteGroundTests` sprawdza skalę 1,00 → 0,625 i powrót na tym samym colliderze, stan pośredni 0,8125, mokrą płytę 0,625, żwir oraz collider bez znacznika. Ta sama ścieżka dotyczy ciągnika i naczepy. W próbie hamowania ze stałych wejść zapisz drogę i stan kontaktów bez wyznaczania nowej normy.
4. DrivingLab i jeden istniejący region asfaltowy. High clear i overcast, osobno mokry wariant z `-Rq rq_wet=1`. Zestaw obraz drogi z tarciem z kontaktów i sprawdź brak zmian grafiki dla identycznych wejść.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-mokry-asfalt`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-mokry-asfalt`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
