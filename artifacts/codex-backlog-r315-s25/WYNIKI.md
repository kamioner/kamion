# Backlog S25 · codex-backlog-r315-s25

## TOP-20 do zlecenia (runda 315)

Baza 5abc58a41 po git merge main, bez zmian. Cztery niezależne propozycje, miejsca 5–20 wolne jak w formacie rundy 314. Priorytety i nakład WORKING_VALUE. Próby dotyczą obsługi błędnego wejścia. Nie stwierdzono podmiany w rzeczywistych danych.

| Miejsce | ID | Priorytet | Plik | Zakres i kryterium odbioru |
|---|---|---|---|---|
| 1 | B-1022 | P2 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | W pętli packages porównać id wczytanego manifestu z gugik-{paczka}-{teryt} przed pobraniem files. Dla 2002 zaakceptować własny manifest, odrzucić brak id i manifest 2001 również w CheckOnly. Podać oczekiwane i odczytane id. |
| 2 | B-1019 | P2 · S | scripts/export-region-catalog.py | W city_menu sprawdzić unikalność nagłówków MENU_TEXT przed iteracją DictReader. Dwa pola label w obu kolejnościach wartości mają przerwać synchronizację bez zmiany katalogu, z nazwą CSV i kolumny. Zachować pojedyncze label. |
| 3 | B-1020 | P3 · S | tools/worldgen/streaming/route_links.py | W corridor sprawdzić każdą wizytę przed podziałem na present i missing. Dla null, pustego tekstu i samych spacji wymagać ValueError z ID korytarza i numerem wizyty, także po pierwszym brakującym kaflu. Nieznane poprawne ID nadal raportować w missing. |
| 4 | B-1021 | P3 · S | scripts/export-bialystok-seams.py | W checked_tile wykluczyć bool przed math.isfinite dla każdej granicy. Przy False zamiast 0 i True zamiast 1 wymagać ValueError z ID kafla i zachowania istniejącego CSV. Liczbowe 0 i 1 w poprawnej ramce pozostają dozwolone. |

## Pomiary przed i po zmianie wejścia

[Python](proba.py) · [PowerShell](stage.ps1) · [Wyniki](pomiar.txt)

- B-1022. Oryginalna pętla dla BDOT10k 2002 wybrała 1 plik 2002_GPKG.zip. Po podaniu przez atrapę czytnika manifestu 2001 wybrała 1 plik 2001_GPKG.zip. Oba manifesty z repo. Bez kopiowania i pełnego CheckOnly. B-1014 sprawdza listę par w planie.
- B-1019. Jeden wiersz Bagnówki, liczba kolumn label 1 → 2, wynik A → B bez ostrzeżenia. B-1004 dotyczy powtórzeń wierszy.
- B-1020. Przy jednej wizycie zmiana ID Bagnówki na null zmniejszyła liczbę obecnych kafli z 1 do 0 i zwiększyła liczbę brakujących z 0 do 1. Funkcja zwróciła missing=[None]. B-1016 dotyczy całej listy.
- B-1021. Syntetyczna ramka (0,0,2,2) i (False,0,2,2) przeszły walidację, 0 wyjątków w obu próbach. Zbadano samą funkcję po podstawieniu obiektu regionu. Możliwość dotarcia bool przez rzeczywisty loader UNVERIFIED.

## Izolacja i budżety

W tests/gis/test_world_roads.py funkcja _restore dla istniejącego cache skierowała 1 write_bytes do Data/raw/derived w głównym repo przez junction. Po symulacji równoległej zmiany było 0 zapisów. W obu wariantach 0 unlink. Wszystkie operacje przechwycono. To B-1002, bez nowego numeru. Wyszukanie build_world.build i far_field_gis_cache w tests wskazało też odczyt w test_far_field_boundary.py. Nie potwierdzono drugiego niezależnego zapisu. Nie uruchamiano fixture world.

[Log](pytest.log) · [Blokada zapisów](guard.py). 77 zaliczonych, 0 błędów w 78,69 s, 8 junctions. Jeden przebieg kontrolny bez zmian w generatorze.

~~~powershell
$w='artifacts/codex-backlog-r315-s25'
$py='C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$env:KAMION_OFFLINE='1'
$env:PYTHONIOENCODING='ascii:backslashreplace'
cmd /c $py -B $w/proba.py
pwsh -NoProfile -File $w/stage.ps1
cmd /c $py -B $w/guard.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md oraz sześć plików tej rundy (raport i pięć podlinkowanych dowodów). Bez zmian BACKLOG-S21.md, kodu produkcyjnego i danych. Bez Unity, build_world, visual-qa i PNG zgodnie z zakresem offline. Lider powinien zlecić B-1022 jako pierwsze i dopilnować izolacji B-1002 przed uruchomieniem fixture world.
