# Runner redo po fali 20

## Przygotowanie

Wybierz pełny SHA rewizji, która zawiera odebraną falę 20 i poprawki z integracji generatorów, w tym uzupełnienie NMT Moniek. Upewnij się, że pliki w głównym `Data/raw/derived` odpowiadają tej bazie. Bazowy GLB, manifest i gotowa scena są wejściami porównania. Runner może odtworzyć bazową scenę z GLB, manifestu i trasy. Jeżeli brakuje wyłącznie trasy, wyeksportuje ją z grafu. Stan fali 20 `4bb201693` nie zawiera manifestu `dw678-01`.

```powershell
$runner = 'artifacts/lead-s25/redo-runner/redo-runner.ps1'
$base = '<pełny-SHA-po-integracji>'
pwsh -NoProfile -File $runner -Action Prepare -Base $base -WhatIf -Tiles monki,dk65-monki-07
pwsh -NoProfile -File $runner -Action Prepare -Base $base -RunId w21-redo -Lanes 3
```

`Prepare` kopiuje bazowe dane do `E:/kamion-wt/redo-w21-redo-1`, `-2` i `-3` przez `new-agent-worktree.ps1 -Drive E -CopyDerived`. Bramka przed kopiowaniem liczy rzeczywiste pliki, dodaje po 12 GiB na przyrost toru oraz rezerwę 40 GiB na każdym dysku (wartości `WORKING_VALUE`, parametry `-GrowthPerLaneGiB`, `-ReserveCGiB`, `-ReserveEGiB`). Przed każdym kaflem i publikacją runner sprawdza miejsce ponownie. Pomiary 56,80 GiB na komplet kopii i 41,02 GiB na kafle w kolejce dały próg około 246,4 GiB na E: dla trzech torów i 81,0 GiB na C: przed startem.

## Tory i wznowienie

Otwórz trzy terminale PowerShell i uruchom w nich odpowiednio trzy polecenia. Każdy tor pracuje na pierwszym planie.

```powershell
pwsh -NoProfile -File $runner -Action Lane -RunId w21-redo -Lane 1
pwsh -NoProfile -File $runner -Action Lane -RunId w21-redo -Lane 2
pwsh -NoProfile -File $runner -Action Lane -RunId w21-redo -Lane 3
```

`monki` blokuje całą kolejkę do ukończenia audytu NMT, odbudowy, importu i renderów. Kolejność z CSV rozstrzyga zależności między pozostałymi kaflami. Konflikt obejmuje styk lub nakładanie bboxów oraz kontekst odczytywany przez daleki plan (pierścień 4200 m z buforem trasy około 400 m). Zależny tor kopiuje z ukończonego toru aktualny graf dróg, trasę, kontekst OSM, źródła streetscape i pliki CHM. Unity używa oddzielnego projektu w każdym torze. Jeden wspólny zamek serializuje operacje Unity runnera, a pule `heavy` i `unity` współdzielą maszynę z pozostałymi zadaniami.

Stan jest w `artifacts/codex-redo-runner-s25/runs/w21-redo/` w głównym katalogu. `progress.csv` odświeża się po zmianie stanu kafla. Bieżące stany można też odczytać poleceniem `pwsh -NoProfile -File $runner -Action Progress -RunId w21-redo`. Logi pokazują kroki, czasy i kody wyjścia. Po awarii sprawdź log i zakończenie poprzedniego procesu, po czym ponów to samo polecenie `Lane`. Znaczniki `.before`, `.generated`, `.done` i `.published` wznawiają pracę na ostatnio ukończonym etapie. Ponów też zatrzymane tory zależne. Przy przerwanym kopiowaniu worktree bez znacznika `lane-N.ready` sprawdź częściowy checkout albo rozpocznij nową sesję z innym `-RunId`. Zachowaj przypięty SHA i worktree do zakończenia publikacji.

## Odbiór i publikacja

1. Obejrzyj PNG z `vqa/before` i `vqa/after` w High clear i overcast. Sprawdź szwy na projekcie integracyjnym z kolejnymi kaflami obu stron zaimportowanymi do tego samego projektu. W projekcie toru dostępność scen sąsiadów zależy od kopii bazowej i wcześniejszych lokalnych importów.
2. Po odbiorze wszystkich `.done` uruchom `pwsh -NoProfile -File $runner -Action Publish -RunId w21-redo`. Na czas publikacji zatrzymaj inne zapisy i odczyty głównego `derived`. Runner sprawdza manifest każdego oczekującego kafla w jego torze. Weryfikuje pliki High, Low i instancje chunków oraz oba GLB dalekiego planu, wraz z SHA-256 i rozmiarami podanymi w manifeście. Pliki docelowe spoza zarządzanych nazw, których nie ma w źródle, zostają zachowane.
3. Z każdego toru przejmij tylko jego własne pliki `Data/Regions/<kafel>/` oraz KNAV/KRTG `<kafel>*.bytes` i odpowiadające im `.meta` z `game/Assets/_Project/UI/Resources/CabDisplay/Nav/`. Lista właścicieli jest w planie i CSV. Zmiany kontekstu sąsiadów na obcym torze pochodzą z synchronizacji. Odbierz ponownie import i atlas kukurydzy wraz z GLB i materiałami w projekcie integracyjnym, odśwież katalog, graf i linki tras, sprawdź szwy oraz powtórz bramki GIS. Worktree zachowaj do potwierdzenia kopii i przejęcia plików.

Zarządzane nazwy w `world/` to `chunk_*_*.glb`, `chunk_*_*.low.glb`, `instances_*_*.json` z liczbowymi współrzędnymi oraz `far_field.glb` i `far_field.low.glb`. Nieoczekiwany plik o takiej nazwie blokuje publikację. Aby zatwierdzić wycofanie pliku, którego już nie ma w manifeście ani w katalogu źródłowym kafla, zapisz w katalogu przebiegu `publish-retired/<kafel>.json` z tablicą ścieżek względnych względem kafla, np. `["world/far_field.glb"]`. Wymagany chunk `0_0` zawsze musi mieć warianty High, Low i instancje.

Kopia powstaje obok celu w `.redo-publish-<RunId>.<kafel>/stage`. Runner porównuje spis względnych ścieżek, rozmiary i SHA-256, przenosi dotychczasowy katalog pod `previous` i wstawia zweryfikowaną kopię. Dopiero wtedy zapisuje `.published`. Po przerwaniu procesu ponów tę samą akcję `Publish` z tym samym `-RunId`. Jeśli znacznik jeszcze nie powstał, runner przywróci `previous` przed ponowną weryfikacją. Już potwierdzone kafle zachowują swoje znaczniki.
