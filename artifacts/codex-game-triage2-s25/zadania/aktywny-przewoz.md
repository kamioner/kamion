# B-155 · Aktywny przewóz po odjeździe od załadunku

Rozmiar M (WORKING_VALUE) · PlayMode · zadanie `s25-g2-aktywny-przewoz`. Baza audytu `6de225885`. Zacznij na SHA przydzielonym przez lidera. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, wiersz B-155 w docs/owner/BACKLOG-S21.md oraz wskazane tam ADR-y. Sprawdź najpierw, czy luka nadal występuje.

## Punkt wyjścia

CycleTrip używa Array.IndexOf. Po zniknięciu aktywnego ID z TripIds wynikiem jest −1. Widoczność przycisku zależy od liczby opcji.

## Próba przed i po

Przygotuj aktywny przewóz, odjedź poza promień, odśwież listę i ponownie otwórz mapę. Sprawdź pustą listę i listę ze zwykłą trasą. Zasymuluj te stany bez aktywowania ofert w katalogu.

## Kryterium odbioru

Mapa zachowuje nazwę i postęp przewozu. Pierwsze kliknięcie przy brakującym ID nie podmienia go po cichu na zwykłą trasę. Jawne zakończenie pozostaje dostępne, dystans i ETA nadal się odświeżają. Dołącz sekwencję ID i zrzuty mapy.

Najpierw utrwal przypadek w teście lub pomiarze. Jeśli zachowanie już spełnia kryterium, dostarcz regresję i dowód. Zmieniaj kod gry wyłącznie w zakresie wykazanej usterki.

## Zamknięta lista zapisu

- `game/Assets/_Project/UI/Navigation/FullMapView.cs`
- `game/Assets/_Project/Tests/PlayMode/ActiveCargoMapTests.cs` (nowy)
- `game/Assets/_Project/Tests/PlayMode/ActiveCargoMapTests.cs.meta` (nowy)
- Własny katalog `artifacts/s25-g2-aktywny-przewoz/` na STATUS.md, WYNIKI.md i dowody. Kopia wyników do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-g2-aktywny-przewoz/`.

## Wykonanie

Pracuj wyłącznie w przydzielonym worktree na własnej gałęzi. Bez pushowania, scalania, edycji ProjectSettings, Packages, asmdef, scen, Data/raw/derived i Data/Regions/*/generated. Nie kasuj .meta. Bez cudzych marek, Google Maps/Street View/Earth i danych poufnych. Używaj generatorów, ręczne korekty zapisuj jako authored_overrides. Po każdym kroku dopisz do własnego STATUS.md wynik i następną komendę, zrób commit WIP. Wszystkie komendy na pierwszym planie.

Generator Python i pytest wyłącznie przez wgpy.cmd, bez venv. Uruchom PlayMode dla `game/Assets/_Project/Tests/PlayMode/ActiveCargoMapTests.cs` oraz bramki GIS.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity sprawdź blokadę C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN i czekaj na jej zwolnienie. Przed Unity lub build_world zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-aktywny-przewoz`. Jeden proces Unity na projekt. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-aktywny-przewoz`. Po Unity przywróć uboczne zmiany ustawień, w tym `git checkout -- game/ProjectSettings/QualitySettings.asset` jeśli został zmieniony.

Visual QA przed i po w identycznym kadrze, FOV i rozdzielczości dla clear oraz overcast przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <pogoda> -OutputDir <osobny-katalog>`. Obejrzyj PNG. Dołącz próbę funkcjonalną Win64, logi, SHA, zmienione pliki, pomiary przed i po, braki i następną komendę dla lidera. Niepotwierdzone wyniki oznacz UNVERIFIED, robocze parametry WORKING_VALUE.
