# Backlog S25 · codex-backlog-r310-s25

## TOP-20 do zlecenia (runda 310)

Cztery potwierdzone propozycje na bazie 8fd142d30, każda w innym pliku. Priorytety i rozmiary to WORKING_VALUE. Pozostałe miejsca zostają wolne. Wyszukiwanie po nazwach narzędzi i funkcji w 307 raportach rund oraz BACKLOG-S21 wskazało B-997 z r309 o tożsamości manifestu. B-1000 dotyczy innego warunku.

| ID | Priorytet | Plik | Zadanie i kryterium odbioru |
|---|---|---|---|
| B-998 | P1 · M | tools/worldgen/streaming/route_links.py | W corridor bez paths wybierać jeden przebieg dla każdej wizyty na kaflu albo zgłaszać brak spójnego przejazdu. Dla tej samej wizyty entry poprzedniego styku musi odpowiadać exit następnego. Zachować jawne paths i powroty na kafel. |
| B-999 | P2 · S | artifacts/codex-bialystok-prep-s25/stage-tile.ps1 | W pętli po records przed continue porównać też size_bytes duplikatu. Odrzucać konflikt niezależnie od kolejności, zgodny duplikat liczyć raz. |
| B-1000 | P2 · S | scripts/export-region-catalog.py | W sync_city sprawdzić label i description po strip jak w register_stage. Pusty tekst ma zatrzymać odświeżanie z ID i nazwą pola przed zmianą list. |
| B-1001 | P3 · S | scripts/export-bialystok-seams.py | W seams wykryć powtórzenia ID wewnątrz list i pomiędzy nimi przed zbudowaniem słownika. Zwrócić błąd z ID przed otwarciem CSV do zapisu. Zachować wynik poprawnego planu. |

### Pomiary kontrolne i po zmianie wejścia

[Log prób](pomiar.txt) pokazuje zachowanie bieżącego kodu. Kryteria po naprawie są w tabeli. Nie wdrażano poprawek.

- B-998. Na trzech syntetycznych kaflach jawny przejazd przez b1 daje przerwy 0 i 8 m. Bez paths raportuje 0 i 0 m, bo wjeżdża na b1 i wyjeżdża z b2. Odcinki są równoległe i oddalone o 8 m. To próba funkcji, nie pomiar ulicy ani diagnoza DW678.
- B-999. Dla jednego bajtu i tego samego SHA rozmiary [1,1] i [1,2] dają po 1 B zaakceptowanym. [2,1] kończy się błędem. [Skrypt](stage.ps1) wykonuje oryginalne funkcje walidacji i fragment od inicjalizacji copies do podsumowania bajtów na prywatnej próbce, bez kopiowania. Nie sprawdza, czy aktualny plan zawiera taki konflikt.
- B-1000. Dla Bagnówki opis „Opis” i dwie spacje dają po jednym zaakceptowanym kandydacie z początkowo pustego katalogu. Próba dotyczy opisu. Etykietę obejmuje proponowana analogiczna reguła.
- B-1001. Plan bazowy daje 49 wierszy. Dopisanie Bagnówki drugi raz do candidates albo równocześnie do regions daje identyczne 49 wierszy. Istniejący test członkostwa sprawdza unikalność w repo, sam eksporter pomija konflikt.

### Testy i zapisy do głównego repo

[Pytest](pytest.log) zakończył się wynikiem 94 PASS i 3 FAIL w 801,23 s. Z czterech plików budżetowych trzy przeszły. W test_typology_0238.py:524 mediana 57 969 obserwacji wyniosła 1,37 m wobec BASE_M 1,50 m. Różnica 0,13 m przekracza próg < 0,10 m. STATUS.md już odnotował ten wynik przy B-107. Bez zmiany stałej lub progu.

W test_route_links_s23.py styk dw678-01 → dw669-wiadukt ma odchylenie boczne 0,213 m przy limicie 0,1 m. Dla dw678-06-to-krywlany wykryto 5 próbek poza twardą nawierzchnią przy wymaganych 0. Przyczyna i zgodność lokalnych danych z ostatnim buildem pozostają UNVERIFIED. Obie awarie przekazać właścicielowi DW678 do porównania z właściwym buildem.

[Kontrola zapisu](guard.py) wykryła 8 junctionów pod Data/raw i 0 zdarzeń BLOCK w badanym zestawie. Obejmuje wskazane operacje audytu Pythona w procesie pytest. Nie obejmuje wszystkich zapisów natywnych, procesów potomnych ani całego repo. W test-agent-worktree.ps1 ścieżka głównego checkoutu jest podmieniana na katalog próbny, a test-redo-publish.ps1 tworzy własny mainRoot. Brak potwierdzonego zapisu do main, więc bez osobnego ID.

### Odtworzenie z katalogu worktree

~~~powershell
$py = 'C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd'
$d = 'artifacts/codex-backlog-r310-s25'
$env:KAMION_OFFLINE = '1'
cmd /c $py "$d/proba.py"
pwsh -NoProfile -File "$d/stage.ps1"
cmd /c $py "$d/guard.py" tests/gis/test_bialystok_full.py tests/gis/test_route_links_s23.py tests/gis/test_budget_0221.py tests/gis/test_typology_0238.py tests/gis/test_world_v31.py tests/gis/test_hero_bridge.py
~~~

Zmieniono STATUS.md oraz w katalogu rundy WYNIKI.md, proba.py, stage.ps1, guard.py, pomiar.txt i pytest.log. Bez zmian BACKLOG-S21, kodu produkcyjnego i danych. Bez Unity, visual-qa i PNG zgodnie z zakresem offline. Lider może zacząć od B-998 i powtórzyć proba.py po poprawce. Osobno wyjaśnić czerwone testy przed integracją.
