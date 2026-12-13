# Backlog S25 · codex-backlog-r311-s25

## TOP-20 do zlecenia (runda 311)

Baza ee6fe09be. Pięć odtworzonych przypadków, pięć różnych plików. Miejsca 6–20 wolne. Priorytety i rozmiary to WORKING_VALUE. Przeszukano BACKLOG-S21 i raporty poprzednich rund po nazwach narzędzi, funkcji i pól. B-998–1001 obejmują inne warunki.

| ID | Priorytet | Plik | Zadanie i odbiór |
|---|---|---|---|
| B-1002 | P1 · M | tests/gis/test_world_roads.py | Odizolować zapis fixture world od współdzielonego cache i plików źródłowych. Skierować wyjścia uboczne do prywatnego drzewa przed build. Przy sukcesie i wyjątku test nie może pisać do wspólnego cache ani cofać zmiany innego procesu. Sprawdzić oba momenty zapisu z próby poniżej. |
| B-1003 | P2 · S | tools/worldgen/streaming/route_links.py | Zachować wynik porównania pełnego dystansu z PORTAL_TOL_M do diagnostyki main. Przy progu 2 m raportować 2,0004 i 2,0006 jako przekroczenia, 2,0000 jako dopuszczalne. Zachować kontrolę strony styku. |
| B-1004 | P2 · S | scripts/export-region-catalog.py | Przed utworzeniem słownika menu w sync_city wykrywać powtórzony ID kandydata. W obu kolejnościach podać ID i numery wierszy CSV, bez zmian katalogu i wariantu. Pojedynczy wpis nadal przechodzi. |
| B-1005 | P2 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | Przed rzutowaniem size_bytes na long wymagać dodatniej liczby całkowitej JSON. Odrzucić true oraz 1,4 z nazwą pola i ścieżką, także przy CheckOnly. Zachować kontrolę rozmiaru i SHA dla 1 i 2. |
| B-1006 | P3 · S | scripts/export-bialystok-seams.py | Sprawdzić schema planu przed wyliczeniem styków. Brak lub nieobsługiwana wersja ma przerwać eksport przed otwarciem CSV do zapisu. Dla wersji 1 zachować kolejność i treść 49 wierszy. |

### Pomiary kontrolne i po zmianie wejścia

[Log prób](pomiar.txt) · [Python](proba.py) · [PowerShell](stage.ps1). To pomiary obecnego kodu. Kryteria po naprawie są w tabeli.

- B-1002. Data/raw/derived jest w tym worktree junctionem do głównego repo. Podmieniono wyłącznie listę ścieżek migawki na prywatny plik. Sekwencja old → build → external po migawce końcowej zachowała external. Gdy external zapisano przed migawką końcową, przywracanie zostawiło old. Obsługa wyjątku również pobiera migawkę tuż przed przywróceniem. Symulacja kolejności zdarzeń, bez uruchamiania budowy ani stwierdzenia utraty danych w main.
- B-1003. Syntetyczne dwa kafle. corridor ocenia pełną odległość, a warunek bad z main czyta zaokrąglone gapM. Dla 2,0000 / 2,0004 / 2,0006 m uzyskano 2 / 2 / 2,001 m i odpowiednio False / False / True. Próba powtarza warunek main na wyniku funkcji.
- B-1004. Bagnówka z etykietą A daje A. Dwa kompletne wpisy A,B dają B, a B,A dają A. Opis i etap są stałe.
- B-1005. Na prywatnym pliku 1 B ten sam SHA i rozmiary 1, 1,4 oraz true dały po 1 B zaakceptowanym. Rozmiar 2 odrzucony. Skrypt wykonuje fragment walidacji i liczenia z oryginału, bez kopiowania.
- B-1006. Oryginalny plan, kopia z wersją 999 i kopia bez schema zwróciły identyczne 49 styków. Ryzyko dotyczy przyszłego lub niekompletnego planu. Próba nie zapisuje CSV.

### Weryfikacja i odtworzenie w katalogu worktree

[Budżety](pytest.log) z [blokadą zapisów](guard.py) z r310. 76/77 PASS. Jak w r310 test_base_m_is_the_measured_median nie przeszedł. Dla 57 969 próbek mediana 1,37 m przy BASE_M 1,50 m daje różnicę 0,13 m wobec wymaganego < 0,10 m. Pozostałe trzy zestawy zielone. Nie zmieniano progów.

~~~powershell
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$d = 'artifacts/codex-backlog-r311-s25'
$env:KAMION_OFFLINE = '1'
cmd /c $py -B $d/proba.py
pwsh -NoProfile -File $d/stage.ps1
cmd /c $py -B $d/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md i w katalogu rundy WYNIKI.md, proba.py, stage.ps1, guard.py, pomiar.txt oraz pytest.log. Bez zmian BACKLOG-S21, produkcji i testów projektu. Bez Unity, visual-qa i PNG zgodnie z zakresem offline. Liderowi zalecam zlecić najpierw B-1002 i osobno wyjaśnić odchylenie mediany przed integracją.
