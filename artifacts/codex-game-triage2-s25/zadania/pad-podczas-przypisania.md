# B-189 · Odłączenie pada podczas przypisywania przycisku

Rozmiar S (WORKING_VALUE) · PlayMode · zadanie `s25-g2-pad-podczas-przypisania`. Baza audytu `6de225885`. Zacznij na SHA przydzielonym przez lidera. Przeczytaj CLAUDE.md, docs/owner/AGENT-RULES.md, docs/06*, wiersz B-189 w docs/owner/BACKLOG-S21.md oraz wskazane tam ADR-y. Sprawdź najpierw, czy luka nadal występuje.

## Punkt wyjścia

ADR 0264. StartRebind wyłącza mapę akcji. Sprawdź BeginRebind i CancelRebind przy otwartym panelu.

## Próba przed i po

Rozpocznij przypisanie pada i odłącz ostatni pad. Powtórz z drugim dostępnym padem oraz przy nasłuchu klawiatury. Zamknij panel i ponów przypisanie po podłączeniu.

## Kryterium odbioru

Brak ostatniego pasującego urządzenia kończy nasłuch pada dokładnie raz i zachowuje poprzednie przypisanie. Powrót do jazdy działa, ponowienie zapisuje jeden wybór. Niezależny nasłuch klawiatury pozostaje aktywny.

Najpierw utrwal przypadek w teście lub pomiarze. Jeśli zachowanie już spełnia kryterium, dostarcz regresję i dowód. Zmieniaj kod gry wyłącznie w zakresie wykazanej usterki.

## Zamknięta lista zapisu

- `game/Assets/_Project/Input/DrivingActions.cs`
- `game/Assets/_Project/UI/InputBindingsPanel.cs`
- `game/Assets/_Project/Tests/PlayMode/RebindDisconnectTests.cs` (nowy)
- `game/Assets/_Project/Tests/PlayMode/RebindDisconnectTests.cs.meta` (nowy)
- Własny katalog `artifacts/s25-g2-pad-podczas-przypisania/` na STATUS.md, WYNIKI.md i dowody. Kopia wyników do `C:/Users/matma/Documents/Claude/kamion/artifacts/s25-g2-pad-podczas-przypisania/`.

## Wykonanie

Pracuj wyłącznie w przydzielonym worktree na własnej gałęzi. Bez pushowania, scalania, edycji ProjectSettings, Packages, asmdef, scen, Data/raw/derived i Data/Regions/*/generated. Nie kasuj .meta. Bez cudzych marek, Google Maps/Street View/Earth i danych poufnych. Używaj generatorów, ręczne korekty zapisuj jako authored_overrides. Po każdym kroku dopisz do własnego STATUS.md wynik i następną komendę, zrób commit WIP. Wszystkie komendy na pierwszym planie.

Generator Python i pytest wyłącznie przez wgpy.cmd, bez venv. Uruchom PlayMode dla `game/Assets/_Project/Tests/PlayMode/RebindDisconnectTests.cs` oraz bramki GIS.

```powershell
$wg = 'C:/Users/matma/Documents/Claude/kamion/scripts/cli-jobs/wgpy.cmd'
& $wg -m pytest -q tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
```

Przed Unity sprawdź blokadę C:/Users/matma/Documents/Claude/kamion/artifacts/locks/PHONE_RUN i czekaj na jej zwolnienie. Przed Unity lub build_world zajmij slot przez `pwsh scripts/unity-slot.ps1 -Acquire -Pool heavy -Owner s25-g2-pad-podczas-przypisania`. Jeden proces Unity na projekt. W finally wykonaj `pwsh scripts/unity-slot.ps1 -Release -Pool heavy -Owner s25-g2-pad-podczas-przypisania`. Po Unity przywróć uboczne zmiany ustawień, w tym `git checkout -- game/ProjectSettings/QualitySettings.asset` jeśli został zmieniony.

Visual QA przed i po w identycznym kadrze, FOV i rozdzielczości dla clear oraz overcast przez `pwsh scripts/visual-qa.ps1 -Scene <scena> -Pc -BuildTarget Win64 -Tier High -Lighting <pogoda> -OutputDir <osobny-katalog>`. Obejrzyj PNG. Dołącz próbę funkcjonalną Win64, logi, SHA, zmienione pliki, pomiary przed i po, braki i następną komendę dla lidera. Niepotwierdzone wyniki oznacz UNVERIFIED, robocze parametry WORKING_VALUE.
