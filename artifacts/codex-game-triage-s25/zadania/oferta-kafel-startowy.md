# B-154 · Dostępność przewozu na kaflu startowym

Rozmiar S (WORKING_VALUE). Odbiór obejmuje EditMode i PlayMode, smoke mapy. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Użyj rzeczywistej dostępności regionów streamingu w kwalifikacji przewozów. Aktywny kafel startowy liczy się jako dostępny w tej sesji.

`CanStartJob` sprawdza globalną nazwę sceny `_Tile`, a `WorldStreamer.Init` przyjmuje start i dla pozostałych używa `source.IsAvailable` (`d2665df6e`, ADR 0235/0273). Raport B-161 opisuje katalog bez odebranych placów.

## Zamknięta lista zapisu

- `game/Assets/_Project/Gameplay/NavStreamFollower.cs`
- `game/Assets/_Project/Tests/EditMode/CargoOfferAvailabilityTests.cs`
- `game/Assets/_Project/Tests/EditMode/CargoOfferAvailabilityTests.cs.meta`
- `game/Assets/_Project/Tests/PlayMode/NavTripTests.cs`
- `artifacts/codex-game-triage-s25/s25-oferta-kafel-startowy/STATUS.md`, `artifacts/codex-game-triage-s25/s25-oferta-kafel-startowy/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-oferta-kafel-startowy/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Użyj już udostępnionego `Graph` i `Policy`; zapytaj o to samo przy wyszukiwaniu i przyjęciu. Zachowaj kwalifikację po potwierdzonym placu, położeniu, przyczepie i legalności trasy. W testach podaj syntetyczny odebrany przewóz. Katalog produkcyjny pozostaw do odbioru właściciela.
3. EditMode `CargoOfferAvailabilityTests` sprawdza dostępny start bez `_Tile`, brak odległego sąsiada, region spoza grafu i źródło scen inne niż globalny player. PlayMode `NavTripTests` potwierdza dostępność w mapie oraz odmowę po utracie prawidłowej naczepy albo opuszczeniu obszaru odbioru.
4. Smoke mapy z testową ofertą i zapisem wyboru. Dodatkowo obejrzyj High clear/overcast na podejściu do placu z tej samej kamery. Wartości przed/po zapisz osobno dla syntetycznej oferty i katalogu wydania.

## Uruchomienie i raport

Unity wymagane do wskazanych testów i odbioru. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-oferta-kafel-startowy`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-oferta-kafel-startowy`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
