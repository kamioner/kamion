# B-231 · Aktualny dystans i ETA na mapie

Rozmiar S (WORKING_VALUE). Odbiór obejmuje EditMode i smoke mapy. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Aktualizuj widoczne ETA i dystans, gdy zmienia się postęp jazdy przy otwartej pełnej mapie korytarza.

`FullMapView.StateKey/LateUpdate/Relayout` (`b76e4d888`), ADR 0302. Dane są odczytywane przy składaniu etykiety, a postęp nie należy do klucza aktualizacji.

## Zamknięta lista zapisu

- `game/Assets/_Project/UI/Navigation/FullMapView.cs`
- `game/Assets/_Project/Tests/EditMode/FullMapEtaTests.cs`
- `game/Assets/_Project/Tests/EditMode/FullMapEtaTests.cs.meta`
- `artifacts/codex-game-triage-s25/s25-eta-na-mapie/STATUS.md`, `artifacts/codex-game-triage-s25/s25-eta-na-mapie/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-eta-na-mapie/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Powiąż odświeżanie tekstu ze zmianą wartości wyświetlanej. Zachowaj istniejące jednostki i format oraz stan planowania, anulowania, niedostępnego ETA i osiągnięcia celu. Ogranicz odświeżanie przy niezmienionej etykiecie.
3. EditMode `FullMapEtaTests` z dwiema próbkami postępu na tej samej trasie, z identyczną pinezką. Tekst zmienia się wraz z wartością wyświetlaną. Gęste próbki o tym samym wyniku nie wyzwalają ponownego złożenia, a zmiana na stan bez wyniku czyści stare ETA.
4. Zrzuty otwartej mapy w dwóch punktach tej samej trasy przy identycznym powiększeniu; dodatkowo High clear/overcast na odcinku. Zachowaj datę, scenę i moment próby.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-eta-na-mapie`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-eta-na-mapie`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
