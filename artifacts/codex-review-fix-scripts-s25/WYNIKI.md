# Wyniki przeglądu P2, sesja 25

Gałąź `codex-review-fix-scripts-s25`. Bazę `39b97b2be` porównano z `main@bdd841b51` po scaleniach settings-ui, keynames, wiper i tester-guide. Jedyna różnica między tymi migawkami to `HANDOVER.md`. Walidację wykonano w worktree na Unity 6000.3.28f1.

| Weryfikacja | Migawka main | Po poprawkach |
| --- | ---: | ---: |
| Pełny EditMode Win64 | 1636/1758 PASS, 122 pominięte, 0 niepowodzeń | 1636/1758 PASS, 122 pominięte, 0 niepowodzeń |
| Pełny PlayMode Win64 | 215/232 PASS, 17 pominiętych, 0 niepowodzeń | 215/232 PASS, 17 pominiętych, 0 niepowodzeń |
| Błędy kompilacji C# i shaderów gry w logach | 0 | 0 |
| Cztery bramki GIS | 62/62 PASS w przeglądzie | 62/62 PASS, 57,00 s |

- **Pomiar #11.** `artifacts/build11-s25/{measure.ps1,README.md}` i `scripts/{pc-metrics.ps1,pc-metrics-run.ps1}`. Wznowienie i Summary wspólnie sprawdzają werdykt, SHA256 EXE, Git SHA i hash treści builda oraz argumenty i klasę. Próba z `INVALID`, obcym hashem i zmienionym czasem dała 3 powtórki. Zgodny `FAIL` został zachowany. [Regresja PowerShell](regression.txt)
- **Reimport fali 17.** `artifacts/regen-wave-17-s25/{reimport-all.ps1,reimport-worker.ps1,reimport-files.ps1,README.md}`. Hashe wiążą wejście i bibliotekę z plikami scen, a opublikowane pliki są sprawdzane bajtowo. Zmiana kopiowanego wejścia tworzy nowy checkout danej kolejki. Fixture wykrył zmianę tekstury przy tej samej dacie oraz zmianę GLB za junctionem i naprawił podmieniony `Instances.asset`. [Plan 54 kafli](reimport-whatif.txt)
- **Visual QA.** `game/Assets/_Project/Editor/VisualQA/VisualQaRunner.cs`. Przed zmianą oba fizyczne dolne szkła pokazywały obraz przy `off` w kadrach bez okienek. Po zmianie w 8/8 kadrów `off` było 0 renderów i 0 tekstur klasy IV, a w 8/8 kadrów `on` były po 2. Obejrzano zestawienia High PC, 1920×1080. Kolumny pokazują kolejno przed `off`, po `off`, po `on`. [Clear](comparison-clear.png) · [Overcast](comparison-overcast.png) · [Liczniki](visual-qa-summary.txt)
- **Dowody.** Katalogi `baseline/` i `fixed/` zawierają 32 PNG, XML i logi. Pierwszą próbę z brakującym TRAKT powtórzono po wygenerowaniu prefabu. Pominięte przypadki obejmują sceny generowane i ręczne przechwyty. W każdym EditMode odnotowano 3 oczekiwane komunikaty z celowo uszkodzonego shadera testowego. [Skan kompilacji](compile-scan.txt) · [Budżety GIS](fixed/pytest-gis.txt)
- **Otwarte.** Pełny reimport 54 kafli, build i pomiary playera #11 oraz warianty shaderów standalone pozostają `UNVERIFIED`. Zmieniono również `STATUS.md` i zapisano ten raport.
- **Następny krok lidera.** `git merge --no-ff codex-review-fix-scripts-s25`, następnie uruchomić pełny reimport w worktree fali 17 i pomiary po zbudowaniu #11.
