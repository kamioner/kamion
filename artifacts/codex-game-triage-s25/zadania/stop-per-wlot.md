# B-239 · STOP przypisany do właściwego wlotu

Rozmiar M (WORKING_VALUE). Odbiór obejmuje pytest, VQA High po imporcie. Baza triage’u `1fae0ade2`. Zacznij od SHA wskazanego przez lidera po zwolnieniu zamrożenia #12 i odtwórz problem.

## Cel

Przypisz B-20 i P-12 do tego samego wlotu, którego dotyczy źródłowy STOP na skrzyżowaniu z różną kontrolą wlotów.

`junctions.py:480`, `approach_line_kind`, `furniture.junction_signs`, ADR 0279. Wspólna flaga `j.stop` przenosi informację na kwalifikujące się drogi podporządkowane.

## Zamknięta lista zapisu

- `tools/worldgen/roads/junctions.py`
- `tools/worldgen/roads/markings.py`
- `tools/worldgen/streetscape/furniture.py`
- `tests/gis/test_junction_paint.py`
- `tests/gis/test_furniture_signs_0120.py`
- `artifacts/codex-game-triage-s25/s25-stop-per-wlot/STATUS.md`, `artifacts/codex-game-triage-s25/s25-stop-per-wlot/WYNIKI.md` oraz logi i PNG w tym samym katalogu. Kopia dowodów do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-stop-per-wlot/`.

Zakaz edycji i commitowania plików spoza tej listy. Pracuj wyłącznie na swojej gałęzi we własnym worktree, bez pushowania i scalania. Zachowaj `.meta`, ProjectSettings, Packages, asmdef, wspólne sceny i prefaby. Wyjściami prób są dane tymczasowe albo dowody w powyższym katalogu. Obowiązuje zakaz zapisu do `Data/raw/derived` i `Data/Regions/*/generated`. Korzystaj z zaimportowanych danych. Gdy generator wymaga przebudowy i importu, przekaż delta i listę kafli liderowi do osobnego przebiegu po #12. Używaj OSM/GUGiK i licencjonowanych referencji, bez Google Maps/Street View/Earth i cudzych marek. Ewentualne ręczne poprawki danych to jawne `authored_overrides` w obrębie listy. Braki oznacz `UNVERIFIED`.

## Wykonanie i kryterium odbioru

1. Odtwórz błąd w próbie bazowej i zapisz wejścia, wynik oraz SHA. Jeśli nowszy kod już spełnia kryterium, podaj dowód.
2. Użyj tożsamości wlotu i kierunku najazdu. Gdy przyporządkowanie jest wieloznaczne, zachowaj dotychczasowe zachowanie i odnotuj niepewność. Zinwentaryzuj trafienia w C i Dojlidach na przypiętych danych, z lokalnym ID OSM i dowodem dla każdego zmienionego wlotu.
3. Pytest na dwóch bocznych wlotach daje jedną parę B-20/P-12 po właściwej stronie, zachowuje kontrolę drugiego wlotu i dotychczasowe wyniki ronda oraz sygnalizacji. Powtórz po odwróceniu kierunku way. Zapisz liczbę par przed i po.
4. C lub Dojlidy, potwierdzony przypadek mieszany i sąsiedni wlot kontrolny z wysokości kierowcy. Jeśli lokalnego trafienia brak, zapisz to i użyj deterministycznej sceny testowej lub zostaw odbiór obrazu UNVERIFIED.

## Uruchomienie i raport

Unity potrzebne do odbioru wizualnego po imporcie. Pytest działa bez Unity. Testy uruchom poleceniem `pwsh scripts/test.ps1 -BuildTarget Win64 -Platform EditMode -Filter <klasa>` (lub `-Platform PlayMode` dla klas PlayMode) albo `& $wg -m pytest -q <pliki-testow-z-listy>` dla Pythona. We wszystkich zadaniach cztery bramki budżetowe muszą być zielone.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity lub `build_world` sprawdź `C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN` (gdy blokada istnieje, sprawdzaj co 60 s). Zajmij slot `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-stop-per-wlot`. Zwalniaj w `finally` przez `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-stop-per-wlot`. Jeden proces Unity na projekt. Długie komendy uruchamiaj na pierwszym planie. Generator i pytest wywołuj przez `wgpy.cmd`. Jeżeli Unity zapisze niezamówiony plik ustawień, przywróć wersję bazową przed commitem.

Visual QA przed i po przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <clear|overcast> -OutputDir <katalog-fazy-i-pogody>`. Dobierz ten sam kadr, FOV i rozdzielczość. Otwórz PNG i zapisz obserwację. Pole manewru, UI i dźwięk oceniaj dodatkowo w podanej próbie czynnościowej, z logiem lub zrzutem playera. Przy braku właściwego importu lider wykonuje porównanie na identycznych konfiguracjach przed/po. Zapisz status integracji jako `UNVERIFIED` do czasu wykonania próby.

Po każdym kroku commit WIP i wpis do indywidualnego `STATUS.md` z następną komendą. W raporcie podaj wynik, pliki, liczby przed/po, dowody, czynności pozostające do odbioru i następny krok dla lidera.
