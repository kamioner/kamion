# B-217 · Od Placu testowego do startu w Boot

**Odbiór playera #12 — UNVERIFIED dla 68 i 81. PASS offline** dla pięciu ścieżek i kontroli przejazdowej w obu planach. Bez potwierdzonego FAIL.
Gałąź codex-g3-dostepny-start-s25, stan wejściowy 91619b003d9ea04f7cdf2a4279e050baa54f808e. Kod paczki sprawdzono przez git show dla c4ba86cd503d56714b0a32bb89a932fdbe97298d. Pominięto B-216.

## Tożsamość i warunki

HANDOVER (08.12 02:45), ODBIOR-12 i artifacts/build12-s25/package-build12-dry-run.txt wskazują etap 2, 81/81 scen według audytu lidera, contentHash 326a5ef9fd32 i 268 plików w próbie pakowania. W worktree zadania brak Kamion.exe, ZIP i manifestu tej paczki. HANDOVER wskazuje inny worktree na E:, poza dozwolonym zakresem. Przykład codex-pack12-s25/etap2/build-id.json ma obce gitSha 4ee3e02626 i contentHash dd5941621468. Skład z właściwego manifestu pozostaje UNVERIFIED.

Przed próbą i po niej 0 uruchomień playera, 0 zmian gry. Bez Unity i VQA (brak prefabu Tractor4x2_TRAKT, bez zmian obrazu). Cztery zestawy GIS przez wgpy.cmd po analizie dały 77/77 PASS w 66,98 s. Pomiar przed UNVERIFIED.

## Wynik modelu i procedura powtórzenia

Każdy wiersz od nowa na monitorze, bez argumentu scene i zapisanego menu.region, z WorldC. Fokus początkowy na Plac testowy, w selektorze bialystok-industrial-c. OK oznacza Enter lub A, strzałki to pojedyncze naciśnięcia klawiatury lub krzyżaka. ↓×3 prowadzi na lewą strzałkę grup przez dwa przyciski tras. G oznacza grupę, O odcinek, L/P lewą/prawą strzałkę, S przycisk startu. Liczniki obejmują pokazanie wpisu / zatwierdzenie. Wszystkie wartości w tabeli to oczekiwania offline. **Fokus, tekst, reakcja na OK i region po ładowaniu w każdym wierszu pozostają UNVERIFIED.**

| Wpis | Sekwencja | Fokus od grup | Kroki | Etykieta i oczekiwany region |
|---|---|---|---|---|
| DW669 Bacieczki 1/4 | ↓×3 → OK ↓×2 OK | GL → GP → OP → S | 5/8 | Jedź w tym regionie → dw669-bacieczki |
| DW669 Paderewskiego 3/4 | ↓×3 → OK ↓ OK×2 ↓ OK | GL → GP → OP → S | 8/10 | Jedź w tym regionie → dw669-paderewskiego |
| S8 dojazd do Rzędzian 1/10 | ↓×3 OK×2 ↓×2 OK | GL → OL → S | 5/8 | Jedź w tym regionie → s8-06 |
| DW671 wyjazd z Jeżewa 8/10 | ↓×3 OK×2 ↓ OK×3 ↓ OK | GL → OL → S | 9/11 | Jedź w tym regionie → dw671-jezewo-01 |
| DW678 Księżyno-Kolonia 1/13, 81 | ↓×3 OK ↓×2 OK | GL → OL → S | 4/7 | Jedź w tym regionie → dw678-01 |
| DW678 1/13, 68 | ↓×3 OK | GL | 4/— | Region niedostępny w tej wersji gry · start wyłączony, pozostaje Boot |
| Wygoda 22/54 | ↓×4 → OK×21 | GL → OL → OP | 26/— | Odcinek tylko do przejazdu · start wyłączony, pozostaje Boot |

Obie trasy przez S8 mijają dw678-01. OK na strzałce zmienia wpis. Przy blokadzie sprawdzić próbę przejścia na S i kliknięcie wyłączonego przycisku, brak zapisu menu.region oraz brak zmiany sceny.

## Dowody i dalszy krok

Model PowerShell użył region_catalog.json z SHA paczki oraz scripts/build12-scope.py --stage 1 i 2 --mode scope przez wgpy.cmd. Kolejność według stage i pierwszego wystąpienia MenuGroup, przewijanie modulo w obrębie grupy. Oba plany mają 0 ID poza katalogiem. Ślady w prywatnym katalogu artifacts/codex-g3-dostepny-start-s25/offline.txt (D dół, R prawo, A OK, O oznacza 21 OK), testy w gis.txt. Model zakłada dostępność scen zgodną z planem.

BootMenu.cs (InitialRegionIndex, StepRegionGroup, StepRegion, RefreshRegion, StartRegion) ustawia interactable według Available i sprawdza dostępność przed zapisem oraz wywołaniem Start. GameBootstrap.BuildRegionChoices sprawdza ładowalność sceny, uwzględnia noStart z ADR 0231 §5a i przekazuje ten sam id do SetRegion i RegionSceneForTier. Fokus wynika z UiFocus.ApplyGrid i MenuNavGrid.MapIndex.

Lider powinien sprawdzić build-id.json i listę scen w build.json, uruchomić Kamion-okno.cmd osobno dla każdego wiersza, zapisać fokus i tekst przed OK oraz porównać ID żądania z faktyczną sceną i miejscem spawnu w logu i na ekranie. Wariant 68 wymaga osobnego buildu.
