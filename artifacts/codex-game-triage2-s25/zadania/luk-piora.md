# B-141 · Lewe pióro i granica wytarcia szyby

Rozmiar M (WORKING_VALUE) · EditMode · zadanie `s25-g2-luk-piora`. Baza audytu `6de225885`. Zacznij na SHA przydzielonym przez lidera. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, wiersz B-141 w docs/owner/BACKLOG-S21.md oraz wskazane tam ADR-y. Sprawdź najpierw, czy luka nadal występuje.

## Punkt wyjścia

ADR 0341 i 0355. Porównaj authored_overrides k_LeftTip i k_LeftStart z rzutem geometrii body.py na szybę. Zachowaj fazę WiperDrive z B-181.

## Próba przed i po

Zmierz odległość końcówki od granicy mokrej maski w pikselach przy parkowaniu, w połowie ruchu i na nawrocie. Użyj identycznych ujęć kabiny w deszczu i kontrolnie prawego pióra.

## Kryterium odbioru

Na nawrocie końcówka mieści się w obrębie przetartego pasa w granicach udokumentowanej dokładności pomiaru. Bez globalnego rozszerzenia maski, zmiany tempa i utraty historii po zatrzymaniu. Dołącz powiększenia obu piór.

Najpierw utrwal przypadek w teście lub pomiarze. Jeśli zachowanie już spełnia kryterium, dostarcz regresję i dowód. Zmieniaj kod gry wyłącznie w zakresie wykazanej usterki.

## Zamknięta lista zapisu

- `game/Assets/_Project/Vehicle/Runtime/WindscreenWipe.cs`
- `game/Assets/_Project/Rendering/Shaders/TruckGlass.shader`
- `game/Assets/_Project/Tests/EditMode/TruckCabGlassTierTests.cs`
- Własny katalog `artifacts/s25-g2-luk-piora/` na STATUS.md, WYNIKI.md i dowody. Kopia wyników do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-g2-luk-piora/`.

## Wykonanie

Pracuj wyłącznie w przydzielonym worktree na własnej gałęzi. Bez pushowania, scalania, edycji ProjectSettings, Packages, asmdef, scen, Data/raw/derived i Data/Regions/*/generated. Nie kasuj .meta. Bez cudzych marek, Google Maps/Street View/Earth i danych poufnych. Używaj generatorów, ręczne korekty zapisuj jako authored_overrides. Po każdym kroku dopisz do własnego STATUS.md wynik i następną komendę, zrób commit WIP. Wszystkie komendy na pierwszym planie.

Generator Python i pytest wyłącznie przez wgpy.cmd, bez venv. Uruchom EditMode dla `game/Assets/_Project/Tests/EditMode/TruckCabGlassTierTests.cs` oraz bramki GIS.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity sprawdź blokadę C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN i czekaj na jej zwolnienie. Przed Unity lub build_world zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-luk-piora`. Jeden proces Unity na projekt. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-luk-piora`. Po Unity przywróć uboczne zmiany ustawień, w tym `git checkout -- game/ProjectSettings/QualitySettings.asset` jeśli został zmieniony.

Visual QA przed i po w identycznym kadrze, FOV i rozdzielczości dla clear oraz overcast przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <pogoda> -OutputDir <osobny-katalog>`. Obejrzyj PNG. Dołącz próbę funkcjonalną Win64, logi, SHA, zmienione pliki, pomiary przed i po, braki i następną komendę dla lidera. Niepotwierdzone wyniki oznacz UNVERIFIED, robocze parametry WORKING_VALUE.
