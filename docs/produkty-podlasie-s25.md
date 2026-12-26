# Magazyn produktów Podlasia S25

Przy odbiorze nowych dostaw otwórz junction `artifacts/produkty-podlasie/<kafel>` prowadzący do `F:\kamion-archiwum\produkty-podlasie\<kafel>`. Wybierz manifest z korzenia lub z `revisions/<SHA>` zgodny ze scalonym commitem. Jeśli gałąź została już usunięta, porównaj pole commit z pełnym SHA zapisanym w raporcie sprzed usunięcia i sprawdź wynik git merge-base --is-ancestor <SHA> main (wymagany kod 0). Świat i trasę KRTG wczytuj względem katalogu tego samego manifestu po kontroli z punktu 2. Jeśli raport zawiera wyłącznie niescalone rewizje, zachowaj dotychczasową dostawę. Przy ponownym odbiorze po scaleniu użyj nowego raportu. Wiersz z wynikiem „nie dotyczy” w kolumnie „SHA OK” nie potwierdza weryfikacji produktów. Aby sprawdzić, czy po sporządzeniu raportu scalono kolejne kafle, uruchom `git branch --merged main --list "tile-podlaskie-*-s25"`. Przed importem porównaj SHA bieżącej gałęzi z polem `commit` wybranego manifestu, jeśli gałąź nadal istnieje.

Jeśli wszystkie kafle mają `ancestor=1`, po scaleniu uruchom w worktree rundy z dołączonym skryptem `pwsh -File artifacts/<nazwa-zadania>/audit.ps1 recheck` (np. dla `codex-podlasie-produkty86-s25`). W `recheck.csv` wybierz do archiwizacji tylko pary `branch` (w audytach rund 96–101 kolumna `tile`) i `sha` z `ancestor=0` i `status=exit=0`. Po archiwizacji otwórz manifest przez junction na F i porównaj pole `commit` z tym samym `sha`. Dla wariantów podstawowego i r2 sprawdź każdy SHA osobno przed importem.
Po zmianie main odśwież audyt w worktree odpowiedniej rundy, np. `pwsh -File artifacts/codex-podlasie-produkty87-s25/audit.ps1 recheck`. Przed importem porównaj SHA z raportu z polem commit w manifeście odczytanym przez junction. Przy imporcie pomiń game/Library i game/Temp. Przed ich czyszczeniem sprawdź, czy Unity nadal korzysta z projektu, nawet gdy cli.status zawiera exit=0.
Jeśli wszystkie kafle mają `ancestor=1`, po scaleniu uruchom w worktree rundy z dołączonym skryptem `pwsh -File artifacts/<nazwa-zadania>/audit.ps1 recheck` (np. dla `codex-podlasie-produkty86-s25`). W `recheck.csv` wybierz do archiwizacji tylko pary `branch` (m.in. w audytach rund 96–99 i 102 kolumna `tile`) i `sha` z `ancestor=0` i `status=exit=0`. Po archiwizacji otwórz manifest przez junction na F i porównaj pole `commit` z tym samym `sha`. Dla wariantów podstawowego i r2 sprawdź każdy SHA osobno przed importem.
Po zmianie main odśwież audyt w worktree odpowiedniej rundy, np. `pwsh -File artifacts/codex-podlasie-produkty87-s25/audit.ps1 recheck`. Przed importem porównaj SHA z raportu z polem commit w manifeście odczytanym przez junction. Pliki Library i Temp nie wchodzą w skład dostawy.
Po zmianie main odśwież audyt w worktree rundy, np. poleceniem `pwsh -File artifacts/codex-podlasie-produkty103-s25/audit.ps1 recheck`. W recheck.csv nazwa gałęzi jest w kolumnie tile lub branch, a pełna rewizja w sha. Skrypt sprawdza zarejestrowane worktree. Porównaj wynik z listą scalonych gałęzi z poprzedniego akapitu. Pliki Library i Temp nie wchodzą w skład dostawy.
Po zmianie main uruchom w worktree rundy 104 `pwsh -File artifacts/codex-podlasie-produkty104-s25/audit.ps1 recheck`. W `recheck.csv` wybierz do archiwizacji tylko pary `tile` (w starszych audytach także `branch`) i `sha` z `ancestor=0` i `status=exit=0`. Po archiwizacji otwórz manifest przez junction na F i porównaj pole `commit` z tym samym SHA. Dla wariantów podstawowego i r2 sprawdź każdy SHA osobno przed importem.
Library i Temp nie wchodzą w skład dostawy. Przed czyszczeniem sprawdź procesy Unity także przy exit=0. Jeżeli w Library zostały wyłącznie pliki .meta, zachowaj je.
Po zmianie main uruchom w worktree rundy z dołączonym skryptem np. `pwsh -File artifacts/codex-podlasie-produkty105-s25/audit.ps1 recheck`. Porównaj zarejestrowane worktree z listą scalonych gałęzi. W `recheck.csv` wybierz tylko pary `tile` (w starszych raportach również `branch`) i `sha` z `ancestor=0` oraz `status=exit=0`. Dla wariantu podstawowego i r2 osobno sprawdź zgodność SHA z polem `commit` manifestu przez junction na F.

Pomiń `game/Library` i `game/Temp` przy imporcie. Przed czyszczeniem sprawdź aktywne procesy projektu nawet przy `exit=0`. Zachowaj pliki `.meta`.

Jeśli ponowny audyt nie wykazuje żadnej scalonej rewizji, pozostaw dotychczasowe przypisanie manifestów do importu. Pusty wykaz nowych dostaw nie unieważnia zweryfikowanych paczek na F.

W `after.csv` filtruj wiersze `tile-podlaskie-*-s25`. Puste pole `ancestor` przy innych zadaniach dotyczy kontroli cache SSD. Kod `1` oznacza niescaloną rewizję. Inny kod poza `0` i `1` oznacza błąd kontroli Git. W obu przypadkach pomiń wiersz przy imporcie i zachowaj worktree. Zero skopiowanych bajtów w raporcie nie określa rozmiaru wcześniejszych dostaw na F.

W najnowszym pomiarze (after.csv lub recheck.csv) wybierz do archiwizacji tylko kafle z ancestor=0 i statusem exit=0. Zachowaj ten wiersz z pełnym SHA do odbioru po usunięciu worktree. Wynik kontroli nie potwierdza jeszcze skopiowania paczki. Kolumna tile zawiera nazwę zadania, np. tile-podlaskie-062-099-r2-s25. Dla tej rewizji otwórz junction podlaskie-062-099 i dopasuj pole commit manifestu do kolumny sha. Zachowaj oznaczenie wariantu r2 w protokole odbioru.

Katalog odbioru to C:\Users\matma\Documents\Claude\kamion\artifacts\produkty-podlasie\podlaskie-XXX-YYY. Każdy kafel ma manifest.json. Pole commit identyfikuje scaloną rewizję. Klucze files są względnymi ścieżkami w paczce. Wartości zawierają kolejno bajty, SHA-256 i historyczną ścieżkę źródłową. Przy imporcie dołącz klucz pliku do katalogu wybranego manifestu, również gdy manifest leży w revisions/<SHA>. Ta ostatnia może już nie istnieć. Pole total obejmuje także wejścia i dowody.

1. Wybierz kafel ze 130 plikami GLB w katalogu world i niepustymi routes, worlds oraz manifests. glb równe 0 oznacza brak świata. Takie archiwa służą tylko do wznowienia pracy. Nie aktywuj ich w grze.
2. Przed importem sprawdź każdy plik z files względem rozmiaru i SHA-256. W GLB wymagaj magic glTF, wersji 2 i długości zgodnej z plikiem. KRTG musi zaczynać się od czterech bajtów ASCII KRTG. Zatrzymaj odbiór przy różnicy.
3. W izolowanej kopii projektu użyj regionu z rewizji commit. Z worlds odczytaj ścieżkę przykładowego chunku. Skopiuj jego katalog kafla (dwa poziomy powyżej pliku) do prywatnego Data/raw/derived/<kafel>. Z manifests wybierz world_manifest.json własnego regionu i przenieś zawartość katalogu generated do prywatnego Data/Regions/<kafel>/generated. Dla 104-088 źródłem jest qa. Dla 099-074 wybierz bezpośrednio Data/Regions, pomiń zagnieżdżone materiały kontroli szwów. Prefiks stage jest częścią paczki. Nie kopiuj całego stage do projektu.
4. Porównaj ścieżki, bajty i SHA-256 wszystkich 64 par High/Low i obu far_field z wybranym world_manifest.json. Użyj trasy z routes w game/Assets/_Project/UI/Resources/CabDisplay/Nav/<kafel>_route.bytes. Nie mieszaj manifestów i binariów z różnych dostaw. Nie zapisuj przez junctiony do współdzielonych danych.
5. Przed aktywacją sprawdź ADR i WYNIKI autora, ograniczenia tras, szwy z sąsiadami i przejazd. Import i visual-qa High clear oraz overcast wymagają slotu heavy. Porównaj PNG na tych samych kamerach. Sama weryfikacja plików nie potwierdza grywalności.

Po ponownym użyciu nazwy kafla kolejna dostawa ma własny manifest w revisions/<SHA>. Licz ścieżki względem katalogu danego manifestu. Brak GLB w późniejszej rewizji nie unieważnia wcześniejszego odbioru. Przed wykorzystaniem sprawdź zgodność wersji. Część katalogów na C jest przekierowana do F:\kamion-archiwum\produkty-podlasie. Przy niedostępnym F przerwij import.

## Runda 2 z 16 grudnia

Wybierz katalog z kolumny „Katalog manifestu” w artifacts/codex-podlasie-produkty2-s25/WYNIKI.md. Otwórz go względem F:\kamion-archiwum\produkty-podlasie. Junction kafla w magazynie na C prowadzi do tego samego katalogu bazowego. Długie ścieżki cache przez C mogą zwracać WinError 3. W takim przypadku użyj krótszej ścieżki fizycznej na F. Plik manifest.json w korzeniu kafla może pochodzić ze starszej dostawy.

W tej rundzie stage zachowuje nazwy prywatnych katalogów autora. Dla 080-087 i 104-098 katalogi derived oraz generated leżą obok siebie w stage/tile-<kafel>-s25. Dla 115-094 wybierz manifest z rebuild wskazany w manifests. Przy wielu kopiach wybierz zestaw zgodny ze wszystkimi sumami świata. Z routes użyj pliku nazwanego dokładnie <kafel>_route.bytes. Nie importuj materiałów sąsiadów z kontroli szwów.

Paczki z glb równym 128 wymagają uzupełnienia i weryfikacji far_field. Przy glb równym 0 przeczytaj evidence/WYNIKI.md przed wznowieniem generacji. Do odbioru pełnego świata stosuj kroki 1–5 powyżej.

## Kontrola przed odbiorem po czyszczeniu SSD

Dla nowych dostaw sprawdź, czy Target z `Get-Item artifacts/produkty-podlasie/<kafel>` wskazuje na `F:\kamion-archiwum\produkty-podlasie\<kafel>`. Odczytaj commit z manifest.json w katalogu dostawy i porównaj z rewizją kafla wybraną do importu. Jeśli link jest zerwany lub rewizja się różni, wstrzymaj import. Odtworzenie game/Library przez Unity wymaga wolnego miejsca na dysku projektu. Przed importem sprawdź je przez `Get-PSDrive C,D,E`.

## Odbiór paczek przeniesionych 17 grudnia

Otwórz manifest.json przez junction kafla w magazynie na C. W 15 paczkach z raportu codex-podlasie-produkty7-s25 pole glb liczy pliki świata w katalogu derived/<kafel>/world. Dla 089-150 i 089-151 w paczce jest po 291 GLB, z czego po 130 należy do świata. Sprawdź SHA-256 wszystkich plików, także modeli pomocniczych. Do importu świata wybierz wyłącznie pliki wskazane w world_manifest.json. Sześć paczek z samymi dowodami pomiń. Dodatkowe kopie w F:\kamion-archiwum\codex-podlasie-produkty7-s25 służą do odzyskiwania danych. Import korzysta z F:\kamion-archiwum\produkty-podlasie.

## Kontrola ścieżki przed importem

W rundzie produkty10 sprawdzono 259 junctionów. Plik junctions.csv w katalogu raportu podaje cel każdego linku w chwili kontroli. Wartość ok oznacza zgodność ścieżki i dostępność katalogu na F. Przed importem ponownie sprawdź cel linku oraz sumy plików z manifestu wybranej rewizji, również gdy ok ma wartość True.

Przy odbiorze na SSD zaplanuj miejsce także na odtworzenie cache Unity. W rundzie produkty11 samo game/Library projektu odbiorowego codex-odbior-g45-g47-s25 zajmowało 2 674 328 860 B plików. To pomiar jednego projektu. Po usunięciu cache ponowny import rozpocznij od sprawdzenia manifestu dostawy przez artifacts/produkty-podlasie/<kafel> i wyboru właściwej rewizji na F.

## Runda produkty12 z 17 grudnia

Wybierz kafel z removed.csv w artifacts/codex-podlasie-produkty12-s25. Otwórz manifest.json przez junction artifacts/produkty-podlasie/<kafel> i porównaj commit z kolumną sha. Po sprawdzeniu sum plików odtwórz w izolowanej kopii projektu Data/raw/derived/<kafel> i Data/Regions/<kafel>/generated z tych samych ścieżek paczki. Skorzystaj z evidence/<kafel>_route.bytes. Katalogi gugik i osm zawierają wejścia stagingu. Nie kopiuj ich do wspólnego Data/raw. Dla 088-058 kopia trasy pochodzi z zasobów Nav. Przed aktywacją wykonaj kontrole z punktów 4 i 5.

Pomiń 092-135 (tylko raport autora) i 107-070 (teren bez świata i trasy). Dla 107-070 przed wznowieniem przeczytaj ADR 0673 i zweryfikuj ograniczenie nacisku osi na DK66.

## Runda produkty14

Sprawdź commit z removed.csv i sumy z manifest.json przez junction kafla. Do odbioru wybierz 29 paczek z glb 130. Pozostałe 10 pomiń przy imporcie, w tym 097-142 bez dopuszczalnej trasy. Odtwórz w izolowanym projekcie Data/raw/derived/<kafel> i Data/Regions/<kafel>/generated. Dla 064-104 i 089-147 oba katalogi leżą pod stage/Data. Na 089-147 wybierz world_manifest.json z generated. Dla 064-104 przed odbiorem rozstrzygnij limit osi DK63 z ADR 0710.

Trasy są w evidence. Na 094-138 użyj route.bytes, na 089-138 final_route.bytes po korekcie (obie kopie mają ten sam SHA-256), na pozostałych wybierz <kafel>_route.bytes. Na 086-144 sprawdź zgłoszenia edge_closures_check z raportu autora. Przed aktywacją wykonaj punkty 4 i 5.

## Odbiór rundy produkty17

W artifacts/codex-podlasie-produkty17-s25/removed.csv druga kolumna zawiera pełny commit. Otwórz artifacts/produkty-podlasie/<kafel>/manifest.json przez junction na F. Porównaj commit, rozmiary i SHA-256 z files. Ścieżki są względne wobec katalogu manifestu. Trzecia wartość wpisu files to historyczna ścieżka źródła. W izolowanym projekcie odtwórz derived i generated z tej samej rewizji, odczytaj routes i sprawdź KRTG. Importuj GLB wskazane przez generated/world_manifest.json. Licznik glb obejmuje też kopie robocze.

- Dla 096-070 i 066-100 wybierz artifacts/tile-<kafel>-s25/private/Data, dla 060-090 użyj product/Data zamiast private/Data.
- Dla 085-142 oraz 104-151 dodatkowe dowody są w revisions/<pełny commit>/manifest.json. Świat 085-142 pochodzi z głównego manifestu b82e2b7ffe. Końcowy commit 9e7f4bdea zmienia tylko STATUS.md.
- Pomiń paczki bez świata. Dla 108-064 odbiór wstrzymany przez autora. Dla 072-101 w Git jest route_start.json, w paczce brak KRTG. Przed aktywacją odtwórz i zweryfikuj trasę. Sprawdź ograniczenia z WYNIKI.md autora każdego kafla i wykonaj punkty 4 i 5.
## Dostawy z rundy produkty13

Przez artifacts/produkty-podlasie/<kafel>/manifest.json sprawdź commit i SHA-256 manifestu z removed.csv raportu codex-podlasie-produkty13-s25. Następnie wykonaj kontrolę files z punktu 2. Dla 095-134 i 096-130 wybierz świat i generated z evidence/private/Data oraz trasę z routes. Modele pomocnicze z art-source pomiń przy liczeniu 130 plików świata. Katalog cache/Data zawiera wejścia do ponownej generacji. Dla 096-129 zachowano też evidence/partial. Ten kafel oraz 068-093, 105-074, 106-073 i 067-106 nie mają świata w dostawie. Wstrzymaj ich import do uzupełnienia danych.
 
## Odbiór produktów z rundy produkty15

Po wskazaniu rewizji z mine.csv lub second.csv uruchom z worktree `uv run --no-project python artifacts/codex-podlasie-produkty15-s25/audit.py`. W audit.csv wymagaj OK dla wybranego kafla. Kontrola odczytuje manifest przez junction na C i sprawdza pliki na F. W dziesięciu paczkach z 130 GLB świata dodatkowy model leży poza katalogiem world. Do izolowanego projektu odbiorowego przenieś Data/raw/derived/<id> i Data/Regions/<id>/generated według world_manifest.json. Nie importuj cache.

Z routes wybierz dokładnie <id>_route.bytes. Dla 082-082 pomiń final.bytes, dla 086-080 użyj trasy z derived. Dla 087-079 przed aktywacją sprawdź odtworzony KRTG w playerze i szwy DK66. Dwa eksporty z bbf3b2b58b dały ten sam skrót, zgodność z oryginałem UNVERIFIED. Pomiń 071-083, 094-067 i 096-069 do czasu uzupełnienia wejść i budowy świata.
## Runda 16

W 15 paczkach z list.csv rundy 16 wybierz wyłącznie 130 GLB z katalogu kończącego się na Data/raw/derived/<kafel>/world. Dla 089-078 wejdź do artifacts/tile-podlaskie-089-078-s25/cache, pomiń 184 pliki z art-source w liczniku glb. Dla 103-150 wejdź do artifacts/tile-podlaskie-103-150-s25/product i pomiń manifest sąsiada 103-151. Wybierz manifest własnego regionu zgodny z sumami plików. Dla 102-146 trasa leży w nav. Przy kilku trasach sprawdź nazwę kafla i SHA z rewizją commit. Pozostałe 10 paczek bez świata służy do wznowienia pracy.
Przy odbiorze odróżniaj katalog zlecenia artifacts/tile-podlaskie-XXX-YYY-s25 od paczki w magazynie. Sam task.md i obecność gałęzi w historii main nie potwierdzają wykonania zadania. Przed przeniesieniem wymagaj exit=0 w cli.status tego zlecenia. Przy braku statusu pozostaw worktree i gałąź do wyjaśnienia.

Dla 085-058 użyj głównego manifest.json do importu świata. supplement-18/manifest.json opisuje wyłącznie dodatkowe wejścia GUGiK. Ich ścieżki licz względem supplement-18.
## Runda 19 — odbiór z magazynu

Otwórz artifacts/produkty-podlasie/<kafel>/manifest.json przez junction na F:. Porównaj rozmiar i SHA-256 każdego pliku z pierwszymi dwoma elementami wpisu files. Ścieżki są względne wobec katalogu paczki. Oryginalna ścieżka źródłowa może już nie istnieć. Dla 105-151 identyfikuj kafel po katalogu, ścieżkach w files i rewizji 4145a5a1ddff. Brakuje pola tile, a worlds wskazuje tylko przykładowy plik.

Do izolowanego projektu odbiorowego odtwórz dane derived i generated według files i manifests. Dla 071-121, 088-149, 088-150, 085-143 i 105-151 sprawdź po 130 GLB świata oraz nagłówek KRTG trasy z routes. Dla 088-150 trasa leży w routes/, pozostałe w evidence/. Przed aktywacją sprawdź ograniczenia w raportach autorów, szwy i przejazd w playerze. 105-151 pozostaje wstrzymany dla tranzytu. Pomiń 094-158 przy imporcie, paczka zawiera wyłącznie dowody blokady źródeł.
## Runda 20 z 18 grudnia

Listę rewizji znajdziesz w artifacts/codex-podlasie-produkty20-s25/removed.csv. Otwórz artifacts/produkty-podlasie/<kafel>/manifest.json przez junction na F. Porównaj commit z SHA w tabeli. Dla 058-114, 085-144 i 105-152 różnica obejmuje wyłącznie STATUS.md. Sprawdź długość i SHA-256 każdego pliku według dwóch pierwszych elementów wpisu files.

W izolowanym projekcie odbiorowym odtwórz Data/raw/derived/<kafel> i Data/Regions/<kafel>/generated. Dla 058-114 źródłami są derived/<kafel> i generated, a trasa leży w routes. Dla pozostałych odczytaj trasę z evidence według pola routes. Na 070-121 wybierz wariant zgodny z kierunkiem próby, drugi zapis znajduje się w evidence/W-E. Na 085-144 i 105-152 dodatkowe wejścia BDOT są w supplement20/Data/raw/gugik. Klucze supplement20/manifest.json to stare ścieżki źródłowe, użyj części od Data, wartości zawierają bajty i SHA-256.

Pomiń 072-122, 091-150 i 116-078 przy imporcie, zachowano jedynie dowody braków wejściowych. Na 095-161 partial-generated dokumentuje przerwane far_field. Na 107-153 trasa służy wyłącznie kontroli geometrii. Wstrzymaj też odbiór 105-152 do decyzji o trybie kontekstowym. Przed aktywacją przeczytaj raport autora kafla i wykonaj kontrole z punktów 4 i 5.
## Runda 21 z 18 grudnia

W raporcie codex-podlasie-produkty21-s25 wybierz wiersz ze 130 GLB świata. Sprawdź również WYNIKI autora przed odbiorem. Dla 088-148 czytaj files jako listę obiektów z polami path, bytes i sha256. Ścieżki licz od manifest.json. Dla 085-141 oddziel props/street_props.glb od 130 plików świata. Dla 057-114 główny manifest zawiera świat i trasę. Rozpakowane wejścia GPKG mają osobny manifest w revisions/6df8dfd045b3e003629817625891fbe2505ce4fb. Sprawdzaj go względem tego podkatalogu. Wiersze z zerem GLB zachowują dowody prac częściowych.
## Odbiór z rundy produkty22

Użyj list.csv i second.csv z artifacts/codex-podlasie-produkty22-s25. Dla 074-077 wybierz prefiks artifacts/tile-podlaskie-074-077-s25/run, dla 074-078 analogicznie cache, dla 092-151 stage. W tych trzech paczkach z 314 plików w worlds wybierz 130 z Data/raw/derived/<kafel>/world. Pomiń 184 z art-source. Trasę pobierz z game pod tym samym prefiksem. Na 095-160 wszystkie kopie trasy mają identyczną sumę.

Dla 082-059, 084-058 i 084-059 porównano Data i game między commitami manifestu i gałęzi bez różnic. Dla 082-059 osobno zweryfikuj dodatkowy manifest w revisions/345eabcbb47452cdc8ae533efd7a1ac041c12e08. Uzupełnienie nie zastępuje paczki bazowej. Dla 094-160 i 106-153 wstrzymaj odbiór do uzupełnienia far_field. 093-157, 102-153 i 103-153 mają wyłącznie dowody. Przed aktywacją pozostałych sprawdź warunki z WYNIKI autorów i wykonaj kroki 4–5.
## Runda produkty23

W katalogu artifacts/codex-podlasie-produkty23-s25 otwórz removed.csv bez nagłówka. Kolumny to kafel, dysk, commit, bajty, pliki, GLB świata, KRTG, wolne bajty przed i po rmwt oraz ścieżka manifestu względem junctionu artifacts/produkty-podlasie/<kafel>. Użyj dokładnie ostatniej kolumny, także dla revisions/<commit> i manifest-r23.json. Sprawdź commit oraz długości i SHA-256 plików względem katalogu tego manifestu. Dodatkowe 3 018 123 B kontroli sąsiadów 064-098 opisuje extra23/manifest.json obok manifestu paczki. Tabela raportu uwzględnia je osobno od licznika CSV.

Przeczytaj evidence/WYNIKI.md autora. W izolowanym projekcie odtwórz Data/raw/derived/<kafel> oraz Data/Regions/<kafel>/generated z jednej wersji wskazanej przez world_manifest.json. Jeśli pliki leżą pod artifacts/tile-<kafel>-s25, dopasuj derived i generated po sumach świata. Wybierz odpowiadającą im trasę z routes. Wykonaj kontrole z punktów 1–5. Liczba GLB obejmuje powtórzenia i materiały robocze. Dla 060-110, 062-093 i 115-077 najpierw wydziel pojedynczy komplet. Nie aktywuj paczek bez świata ani częściowych 105-153, 107-065 i 108-065. Na 107-065 sprawdź lukę PRG przed ponownym build_world.
## Runda produkty24 z 18 grudnia

Przez junction w artifacts/produkty-podlasie wybierz podlaskie-063-102/revisions/1c9295153dc1bcd900d0d636e9e03699b15190f9 albo katalog główny podlaskie-066-110. Przyjmij manifest.json z wybranego katalogu. Zastosuj punkty 2–5 powyżej do Data/raw/derived i Data/Regions w tej samej paczce. Trasa pierwszego kafla to evidence/podlaskie-063-102_route18.bytes. Przy imporcie nadaj jej nazwę podlaskie-063-102_route.bytes. Dla drugiego wybierz evidence/podlaskie-066-110_route.bytes (kopia local ma identyczny SHA-256). Rewizje 063-107 i 097-072 z tej rundy zawierają tylko materiały diagnostyczne. Wymagają uzupełnienia wejść prep5.
## Odbiór produktów z rundy 25

W artifacts/codex-podlasie-produkty25-s25/WYNIKI.md odczytaj kolumnę „Manifest w katalogu kafla”. Otwórz tę ścieżkę przez junction artifacts/produkty-podlasie/<kafel> i zastosuj kroki 1–5. Dla 067-109 szukaj Data pod artifacts/tile-podlaskie-067-109-s25/products, dla 070-120 pod artifacts/tile-podlaskie-070-120-s25/private. Modele z art-source/world/landmarks są źródłami poza zestawem 130 GLB. Dla 067-112 użyj evidence/nav18.bytes jako podlaskie-067-112_route.bytes, dla 103-080 wybierz trasę z evidence/r2. Sześć rewizji z glb równym 0 pomiń przy imporcie.
## Odbiór z rundy produkty26

W tabeli w `artifacts/codex-podlasie-produkty26-s25/WYNIKI.md` odszukaj ścieżkę manifestu względem junctionu kafla. Tylko dla 071-087 i 088-145 jest to plik w korzeniu. Dla pozostałych wybierz `revisions/<pełny SHA>/manifest.json`. Porównaj commit z removed.csv i sprawdź rozmiar i SHA-256 każdego pliku z files względem katalogu manifestu.

W izolowanym projekcie odtwórz `Data/raw/derived/<kafel>` i `Data/Regions/<kafel>/generated`. Na 103-079 weź oba z `local/stage` i trasę z Nav tego samego stage. Na 092-135 trasa jest w local, na 074-100 w evidence/qa-0776, na 088-145 w evidence/products, na pozostałych światach do odbioru w evidence. Wybierz `<kafel>_route.bytes` i wykonaj kontrole z punktów 4 i 5.

Pomiń 071-083 i 124-100 z brakami wejść. Świat 093-156 w `artifacts/tile-podlaskie-093-156-s25/offline` zachowaj do diagnostyki wiaduktu S61. Wstrzymaj odbiór przejazdu do poprawy kolizji zgodnie z ADR 0905.
## Odbiór rundy produkty27

W katalogu raportu `artifacts/codex-podlasie-produkty27-s25` wybierz wiersz z `removed.csv`. Pierwsza kolumna to nazwa kafla, trzecia to commit, ostatnia to ścieżka manifestu względem junction kafla. Dla 097-120 wybierz główny `manifest.json` z tym samym commitem. Rewizja zawiera uzupełnienie dowodów. Dla 093-137 użyj aktualnego manifestu rewizji po odzyskaniu 255 plików derived. Wiersz CSV dokumentuje wcześniejszy stan. Porównaj pliki z `evidence/sha18.csv`.

Przed importem zastosuj punkty 1–5. W 102-078 katalog Data znajduje się pod `artifacts/tile-podlaskie-102-078-s25/input`, w 102-079 pod `artifacts/tile-podlaskie-102-079-s25/private`. Wybieraj trasę według pola routes, także dla 088-147 (`evidence/nav18.bytes`) i 094-067 (w derived). Pomiń aktualne rewizje 090-149, 095-162, 097-122, 104-148 i 109-063 bez GLB świata.

Przed kolejnym rmwt porównaj wykaz produktów z raportem autora i spisem plików poza Git. Sprawdź również katalogi bezpośrednio pod artifacts, w tym private, input i stage. Jeśli autor zgłosił wygenerowany świat, zatrzymaj usuwanie do czasu potwierdzenia jego obecności i sum w magazynie.
## Runda 28 z 18 grudnia

Ścieżki z kolumny „Manifest względem kafla” w `artifacts/codex-podlasie-produkty28-s25/WYNIKI.md` dołącz do `artifacts/produkty-podlasie/<kafel>/`. Dla sześciu dostaw z C wybierz rewizję z tabeli. Dla 094-134 i 094-137 użyj manifestu w korzeniu kafla. Sprawdź pole `commit` względem trzeciej kolumny `removed.csv` i wykonaj kontrole opisane powyżej. W 094-137 uwzględnij dodatkowy manifest w `Data/SourceManifests`, którego nie ma w rewizji Git. Przed aktywacją sprawdź ograniczenia przejazdu opisane w raporcie autora.
## Wybór rewizji przy ponownym uruchomieniu kafla

Dla gałęzi z końcówką -r2-s25 użyj tego samego junctionu podlaskie-XXX-YYY. W removed.csv z rundy archiwizacji odszukaj pełny SHA dostawy. Otwórz wskazany tam manifest.json w korzeniu kafla albo w revisions/<SHA>. Ścieżki z files rozwiązuj względem katalogu tego manifestu. Przed krokiem 1 porównaj tile i commit z zamówioną dostawą. Brak zgodnej paczki zgłoś liderowi. Sam dodatni wynik sprawdzenia przodka main może dotyczyć wspólnego commitu startowego wielu zadań.
## Produkty30, rewizje R2 z 19 grudnia

Otwórz artifacts/produkty-podlasie/<kafel> i potwierdź cel F:/kamion-archiwum/produkty-podlasie/<kafel>. W removed.csv z raportu produkty30 ostatnia kolumna wskazuje manifest względem junctionu. Dla 089-153 leży w katalogu głównym, dla pozostałych w revisions/<pełny SHA>/manifest.json. Sprawdź commit z trzeciej kolumny oraz rozmiar i SHA-256 każdego pliku względem katalogu manifestu.

Pomiń sześć audytów z glb równym 0. Dla siedmiu światów odtwórz Data/raw/derived/<kafel> i Data/Regions/<kafel>/generated w izolowanym projekcie. Importuj modele według generated/world_manifest.json. Trasę <kafel>_route.bytes weź z local dla 088-151 i 089-153, dla pozostałych z evidence. Sprawdź ograniczenia w WYNIKI.md autora i wykonaj kontrole odbiorowe, w tym szew 071-083.
## Runda produkty31 z 19 grudnia

W artifacts/codex-podlasie-produkty31-s25/removed.csv wybierz wiersz z 130 w szóstej kolumnie. Do junctionu artifacts/produkty-podlasie/<kafel> dopisz ostatnią kolumnę. Porównaj commit manifestu z trzecią kolumną. Ścieżki plików licz od katalogu tego manifestu. Wykonaj kontrole z punktów 1–5.

Dla 097-122 oba katalogi danych odtwórz spod artifacts/r2/Data, dla pozostałych spod Data. Trasy 104-074 i 059-113 pobierz z local, pozostałe z evidence. Przy dwóch trasach porównaj SHA przed wyborem i wstrzymaj import przy rozbieżności. Dla 059-113 i 090-138 zachowano też Data/SourceManifests/*-far-field.manifest.json. Pomiń dziesięć paczek dowodowych i 103-147. Ten ostatni ma teren bez świata i trasy. Przed wznowieniem sprawdź ADR 0759 oraz decyzję lidera o tranzycie.
## Gdy w raporcie nie ma nowych paczek

W rundzie produkty32 wszystkie 12 gałęzi miało exit=0, lecz żadna nie była scalona. Przy ponownym użyciu numeru kafla istniejący junction może nadal prowadzić do poprzedniego wydania. Do importu nowej wersji poczekaj na raport z potwierdzeniem kopii i porównaj pełny identyfikator commit w wybranym manifest.json z SHA gałęzi źródłowej zapisanym przy archiwizacji. Kod zakończenia zadania autora nie potwierdza dostawy na F.
## Dwie rewizje tego samego kafla

Dla 062-099 istnieją gałęzie pierwotna i R2. Przed importem ustal z liderem SHA wybranej rewizji. Odczytaj manifest.json przez junction w artifacts/produkty-podlasie i porównaj pole commit z tym SHA. Jeśli magazyn zawiera inną wersję, zachowaj ją i wstrzymaj import do czasu dostarczenia właściwej paczki. Po potwierdzeniu rewizji wykonaj kontrole i import z punktów 1–5.
## Odbiór po audycie bez dostawy

W rundzie 34 nie dodano paczek. Dla ponowionego kafla porównaj pole commit w manifest.json na F z SHA odbieranej gałęzi. Sprawdź również revisions/<SHA>/manifest.json. Jeśli żadna paczka nie odpowiada tej rewizji, wstrzymaj import do czasu archiwizacji po scaleniu. Samo istnienie junctionu na C nie potwierdza dostawy.
### Wybór katalogów do importu zbiorczego

Listę kafli pobierz z junctionów pod artifacts/produkty-podlasie na C. Na F obok kafli mogą leżeć katalogi robocze zadań, np. codex-podlasie-popraw3-s25. Pomiń je przy imporcie. Obecność manifest.json przez junction potwierdza dostęp do manifestu. Przed kopiowaniem świata wykonaj kontrolę sum i nagłówków z punktu 2.
W PowerShell uruchom poniższy fragment z katalogu głównego repozytorium zawierającego magazyn. Podaj identyfikator odbieranego kafla. Wynik potwierdza dostęp do manifestu przez właściwy junction. Następnie sprawdź rewizję i sumy plików według punktów 1–2.

```powershell
$kafel = Read-Host 'Kafel podlaskie-XXX-YYY'
if ($kafel -notmatch '^podlaskie-[0-9]{3}-[0-9]{3}$') { throw 'Błędny identyfikator' }
$link = Get-Item -LiteralPath "artifacts/produkty-podlasie/$kafel" -ErrorAction Stop
if ($link.LinkType -ne 'Junction' -or $link.Target -ne "F:\kamion-archiwum\produkty-podlasie\$kafel") {
    throw 'Sprawdź cel junctionu'
}
Get-Content -LiteralPath "$($link.FullName)/manifest.json" -Raw -ErrorAction Stop |
    ConvertFrom-Json -ErrorAction Stop | Select-Object commit, glb, total
```
## Kontrola przed odbiorem z F

W raporcie rundy 6 plik junctions.csv potwierdza zgodność celu junctionu z nazwą kafla i obecność głównego manifestu w chwili pomiaru. Przed importem sprawdź ponownie cel przez (Get-Item -LiteralPath $katalogKafla).Target. Następnie wybierz manifest zgodny z rewizją regionu i zweryfikuj pliki według punktu 2. Sam wpis w CSV nie potwierdza integralności produktów ani kompletności świata.
## Odbiór po usunięciu worktree

Z raportu archiwizacji odczytaj SHA dostawy. Przez junction kafla na C wybierz na F manifest w korzeniu lub w revisions zgodny z tym SHA. Sprawdź pole commit poleceniem `git merge-base --is-ancestor <commit> main`. Przy wyniku innym niż 0 wstrzymaj import i sprawdź historię z liderem. Po potwierdzeniu scalenia pobierz pliki regionu z tej rewizji Git do izolowanego projektu, a binaria z wybranej paczki według punktów 1–5.

## Odbiór R3 z rundy 35

Dla 082-058, 090-149, 090-150 i 092-156 wybierz revisions/<commit> według kolumny commit w CSV rundy 35. Dla 090-149 i 092-156 końcowy commit gałęzi zmienił wyłącznie STATUS.md. Świat pochodzi z poprzedniego commitu. Przy imporcie 090-150 użyj Data/raw/derived/podlaskie-090-150 oraz Data/Regions/podlaskie-090-150/generated względem katalogu rewizji, a trasę weź z evidence. Licz 130 plików GLB w katalogu world. Dodatkowy props/street_props.glb również wymaga sprawdzenia SHA i nagłówka glTF 2.
### Ponowna próba po błędzie CLI

Jeśli scalony kafel ma `exit=1`, pozostaw jego worktree do wznowienia. Przy odbiorze sprawdź, czy manifest na F odpowiada żądanemu commitowi. Junction może nadal prowadzić do wcześniejszej dostawy. Po udanym wznowieniu ponownie sprawdź scalenie aktualnego HEAD i `exit=0` przed archiwizacją.

## Import R3 z rundy 37

Przez junction kafla na C otwórz revisions/<commit>/manifest.json na F. Wskaźnik glb może obejmować dodatkowe modele poza world. Sprawdź również ich sumy i nagłówki. W obu pełnych zestawach świata poniżej użyj stage/Data/raw/derived/<kafel> i stage/Data/Regions/<kafel>/generated zgodnie z punktami 2–5.

| Kafel | commit produktu | Odbiór |
|---|---|---|
| 108-063 | ec7803b0ee9a1e7d2b3006338d11e4db5f7f8d60 | Trasa w stage/game według routes. Ograniczenia ADR 0843. |
| 109-063 | 8c4b55b7f5c1c8be241a5ce6bef235a5db2ec8c4 | Tylko wznowienie. Brak obu far_field, ADR 0849. |
| 115-121 | 79e3a4aed507abfb504970a0566e7242149e9ac5 | Trasa w qa według routes. Pole glb obejmuje 131 plików, z czego 130 w world. |

Dla 108-063 i 115-121 późniejsze commity gałęzi zmieniły wyłącznie STATUS.md.
Przy imporcie z `revisions/<SHA>` rozwiązuj ścieżki z `files`, `worlds` i `manifests` względem katalogu wybranego manifestu. Jeśli brakuje pliku, przerwij import. Uzupełnienie go z głównego katalogu junctionu może połączyć dwa wydania kafla.

### 117-079 R3 po rundzie 39

Dla rewizji 8424b7cf5654cc9fe3629e4656df07d9cd37cc7c podczas audytu 19.12 brakowało manifestu na F. Przy odbiorze przez junction podlaskie-117-079 sprawdź pole commit w manifest.json i revisions/<commit>/manifest.json. Jeśli wznowienie zmieni HEAD, użyj SHA z ponownie scalonej dostawy i wykonaj kontrole z punktu 2. Nie zastępuj R3 starszą paczką główną.
Przy odbiorze kolejnej rundy porównaj pole `commit` manifestu z wynikiem `git rev-parse <gałąź>` przed usunięciem worktree. Sam junction potwierdza tylko lokalizację magazynu. Dla 117-079 R3 w audycie z 19 grudnia żadna paczka nie wskazywała rewizji `8424b7cf5654cc9fe3629e4656df07d9cd37cc7c`. Do czasu udokumentowania zgodności nie importuj wcześniejszych paczek jako R3.

### Kontrola przed importem 117-079 R3 (runda 41)

Na 19.12 junction prowadzi do paczki głównej 5632fc87a4b6bdce772cc231da067299906f69fd. Druga dostępna rewizja b1db569c03728fe5cf42e8ebb7ce19e67ac2dfd5 również nie odpowiada HEAD z rundy 39. Po wznowieniu porównaj pełny SHA dostawy z polem commit w wybranym manifeście przed odczytem stage. Przy braku zgodności wstrzymaj import.

### Odbiór R3 z rundy 42

Przez junction kafla na C otwórz na F plik revisions/<commit>/manifest.json. Dla każdej paczki sprawdź według punktów 2–4 wszystkie 131 GLB, w tym 130 w world. Kolumna Data wskazuje katalog zawierający raw/derived i Regions. Trasę wybierz z routes.

| Kafel | commit | Data | Katalog trasy |
|---|---|---|---|
| 079-085 | 068a50a60086586fec161222955680d77345a1fa | Data | evidence |
| 092-155 | 63278aa7d916ad33a1b280c14d8bd15adb55ef3c | stage/Data | stage/game |
| 104-151 | d730ee477a59352079f7dcaf746ef9efc54de1df | Data | game |

W dwóch ostatnich kaflach końcowy commit zmienił wyłącznie STATUS.md. Przed odbiorem 079-085 sprawdź połączenie z 080-085 według ADR 0783. Dla 104-151 pozostaw wyłączony tranzyt zgodnie z ADR 0887.

## Odbiór ośmiu kafli R3 z rundy 43

Wybierz wiersz z artifacts/codex-podlasie-produkty43-s25/removed.csv. Pole rev identyfikuje commit produktów. Przez junction artifacts/produkty-podlasie/podlaskie-XXX-YYY otwórz revisions/<rev>/manifest.json. Dla Lipin (117-079) użyj kopii lipiny.json z raportu i licz ścieżki względem korzenia kafla, bo zawierają już revisions/<rev>. Porównaj SHA-256 manifestu z polem manifest w pliku <nazwa-gałęzi>.json z raportu.

Dla 107-154 pole worlds wskazuje katalog world. W pozostałych paczkach zacznij od katalogu zawierającego wskazany GLB. Sprawdź 130 GLB świata według world_manifest.json i trasę KRTG według routes, a potem wykonaj kroki odbioru z początku dokumentu.

## Odbiór trzech kafli R3 z rund 44 i 45

Otwórz `artifacts/produkty-podlasie/podlaskie-XXX-YYY/revisions/<commit>/manifest.json` przez junction na F:. Manifest w katalogu głównym kafla dotyczy innej paczki. Tabela podaje pełne identyfikatory i sumy manifestów.

| Kafel | Commit | SHA-256 manifestu |
|---|---|---|
| 062-099 | 2d4ab18af046cc6625a6aefe348d6f17d2c86e49 | 7414fd37b09bc3f3a8bca4747a2d93750befd983108dab869b866e5e5d0ca6bc |
| 063-107 | 1339a60fb8ef8d90b123791a578db31cc40f84e5 | 7bd49ecc46a79e90edcf58b5d76ed96abd907a7a79cb40bfa8f81d38f517cc34 |
| 067-106 | 7a63e06c843a5eb5d9656a7f1902a203475ae55f | 9932ebef438880abfa06d2491da19458abd3136dfa2699c68dcef980da5f9a0c |

Przed importem porównaj SHA-256 manifestu z tabelą. Ścieżki z `files` licz od katalogu rewizji. Porównaj rozmiar i SHA-256 z dwoma pierwszymi elementami wpisu. Trzeci element wskazuje dawny plik źródłowy. Do odbioru użyj katalogu zawierającego GLB z `worlds`, metadanych z `manifests` i trasy KRTG z `routes`. Dla 067-106 trasa pochodzi z dowodów. Sprawdź 130 fragmentów świata i wykonaj procedurę z początku dokumentu.

W izolowanym projekcie odbiorowym odtwórz `Data/raw/derived/<kafel>` i `Data/Regions/<kafel>/generated` z tej samej rewizji. Importuj 130 GLB wskazanych przez `world_manifest.json`. Licznik 131 GLB obejmuje jeden model pomocniczy poza katalogiem `world`. Dla 067-106 trasa leży w dowodach worktree, nie w zasobach Nav. Przed aktywacją wykonaj punkty 4 i 5 z początku dokumentu. Nie mieszaj tych rewizji z wcześniejszym manifestem w korzeniu kafla.
## Odbiór po rundzie 46 (20.12.2026)

Runda 46 nie dodała paczek. Dla kafla z kilkoma dostawami przejdź przez junction `artifacts/produkty-podlasie/<kafel>` na F i sprawdź pole `commit` w wybranym manifeście. Jeśli odbierasz konkretną rewizję, a manifest w katalogu głównym wskazuje inną, sprawdź `revisions`. Przy braku zgodnej paczki wstrzymaj import. Status `exit=0` zadania nie potwierdza scalenia ani dostępności produktów.

## Odbiór 068-116 po rundzie 47

Przez junction `artifacts/produkty-podlasie/podlaskie-068-116` otwórz `manifest.json` na F. Wymagany commit to `bc057bcf3921899522368e3597b33892c4661491`, a SHA-256 manifestu to `747E9CAEEDAAECB0E665B32493DC4E343F7ADB7C494C50BBF5FD74A0F1616488`. Dla każdego wpisu w `files` licz `path` od korzenia paczki i sprawdź `bytes` oraz `sha256`. Przy rozbieżności wstrzymaj import.

W izolowanym projekcie odbiorowym odtwórz prywatne `Data/raw/derived/podlaskie-068-116` i `Data/Regions/podlaskie-068-116/generated`. Według `generated/world_manifest.json` zaimportuj 130 GLB z `world`. Model z `props` jest pomocniczy. Trasę KRTG pobierz z `evidence/podlaskie-068-116_route.bytes`. Wejścia etapu stage są w `artifacts/tile-podlaskie-068-116-s25/cache`, dodatkowe pliki w `Data/raw`. Przed aktywacją sprawdź warunki z karty 440 w raporcie źródłowym kafla.

## Odbiór po rundzie 48 (23.12.2026)

Runda 48 nie dodała paczek. Dla 11 gałęzi z raportu `artifacts/codex-podlasie-produkty48-s25/WYNIKI.md` sprawdź także oznaczenie wariantu, np. `r2`. Sam numer kafla może wskazać starszą dostawę. Przez junction `artifacts/produkty-podlasie/<kafel>` na F wybierz manifest w korzeniu lub w `revisions/<commit>` zgodny z pełnym identyfikatorem dostawy. Jeśli brakuje zgodnego manifestu, wstrzymaj import. Po potwierdzeniu rozmiarów, SHA-256 i nagłówków glTF 2 użyj świata i trasy KRTG z tej samej paczki według procedury na początku dokumentu.

## Kontrola przed importem z F

Jeśli raport rundy podaje 0 skopiowanych bajtów i „nie dotyczy” w kolumnie SHA (np. runda 49), nie potwierdza dostępności tej rewizji. Sprawdź cel junctionu poleceniem `Get-Item -LiteralPath 'artifacts\produkty-podlasie\<kafel>' | Select-Object LinkType, Target` w katalogu wspólnego magazynu na C. Dla nowych dostaw oczekiwanym celem jest `F:\kamion-archiwum\produkty-podlasie\<kafel>`. Po potwierdzeniu celu wykonaj kontrolę manifestu i plików z punktów 1–4.

Przy odbiorze z F odróżniaj wynik Git od wyniku kopiowania. W before.csv i after.csv rundy 50 kolumna ancestor zawiera kod wyjścia git merge-base --is-ancestor. Wartość 1 oznacza, że gałąź nie weszła do main. Dla tych wierszy nie powstała nowa paczka do importu.

Przed importem sprawdź nazwę kolumny z rozmiarem. W rundzie 51 „Skopiowane B” mierzy wyłącznie nowe kopie. Dla każdej gałęzi z kodem 1 w before.csv wstrzymaj odbiór tej rewizji do scalenia i weryfikacji dostawy na F.

Runda 52 nie dostarczyła paczek. Przy ponownym użyciu nazwy kafla sprawdź pole commit w manifest.json przez junction w artifacts/produkty-podlasie. Jeśli katalog główny wskazuje starszy commit, szukaj właściwej paczki w revisions/<SHA> i sprawdź jej własny manifest przed importem. Brak zgodnej rewizji wstrzymuje import.

### Jak odczytać raport rundy 53

Kolumna „Nowe produkty B” podaje liczbę skopiowanych bajtów. Zero przy niescalonej gałęzi nie określa rozmiaru istniejącej paczki. Po scaleniu sprawdź SHA rewizji w manifeście przez junction kafla na F. Przed importem zweryfikuj pliki zgodnie z punktami 1–3. Sama obecność junctionu nie potwierdza dostawy danej rewizji.

### Warianty tego samego kafla

W rundzie 54 gałęzie 062-099 i 062-099-r2 mają osobne rewizje. Przed odbiorem odczytaj pełny SHA poleceniem `git rev-parse tile-podlaskie-062-099-r2-s25` i zapisz go przed usunięciem gałęzi. Dla tego wariantu wybierz przez junction na F tylko manifest z tym SHA w polu `commit`. Po weryfikacji z punktu 2 pobieraj wszystkie składniki względem katalogu wybranego manifestu.
### Warianty tego samego kafla w rundzie 55

Dla 062-099 istnieją osobne gałęzie podstawowa i r2. Obie pozostają poza main w chwili kontroli. Po integracji odczytaj SHA wybranej gałęzi z kolumny `sha` w `artifacts/codex-podlasie-produkty55-s25/after.csv` i potwierdź, że nadal wskazuje tę samą rewizję. Przez junction kafla na F wybierz manifest z takim samym polem `commit`. Jeżeli żadna paczka nie pasuje, wstrzymaj import. Po weryfikacji SHA-256 i glTF 2 pobierz świat i trasę z jednej dostawy zgodnie z procedurą na początku dokumentu.

### Kontrola dostawy przed importem

W raportach rundy 56 kolumna `ancestor` w `after.csv` zawiera kod wyjścia Git. Wartość 1 wyklucza dostawę nawet przy `exit=0` w `cli.status`. Po zmianie main ponów `git merge-base --is-ancestor <sha> main` dla rewizji z manifestu. Dopiero kod 0 pozwala przejść do kontroli plików przez junction kafla w `artifacts/produkty-podlasie`. Samo istnienie katalogu na F nie potwierdza scalenia.

Przy ponownym odbiorze porównaj SHA z raportu z aktualnym wynikiem `git rev-parse <gałąź>`. Jeżeli gałąź przesunęła się od kontroli, sprawdź scalenie nowej rewizji i dobierz do niej manifest przez junction. W protokole odbioru zapisz SHA importowanej rewizji i ścieżkę manifestu, aby można było odtworzyć wybór po usunięciu worktree.

W rundzie 58 żadna z 11 rewizji nie weszła do main. Przy odbiorze użyj kolumny tile z after.csv do identyfikacji zadania. Kolumna path wskazuje źródłowy worktree, który po archiwizacji może już nie istnieć. Do importu otwórz manifest przez artifacts/produkty-podlasie/<kafel> na F i porównaj commit z kolumną sha. Przy braku zgodnej, scalonej i zweryfikowanej paczki wstrzymaj import.

Przy odbiorze oddziel kontrolę cache Unity od kontroli dostawy. Pliki `*-cache.json` w raporcie rundy 59 rejestrują obecność Library i Temp. Zniknięcie Temp przy statusie started nie potwierdza zakończenia zadania. Do importu użyj wyłącznie zweryfikowanej paczki z manifestem zgodnym ze scaloną rewizją przez junction kafla na F.

### Kontrola po zmianie main

Przed odbiorem porównaj kolumnę `main` z `after.csv` z wynikiem `git rev-parse main`. Jeśli identyfikatory się różnią, ponów `git merge-base --is-ancestor <sha> main` dla wartości z kolumny `sha`. Po potwierdzeniu scalenia i dostawy wybierz przez junction manifest zgodny z rewizją produktu. Wykonaj kroki 1–5. W rundzie 61 żaden z 11 wierszy kafli nie potwierdza nowej dostawy.

W raportach z kolumną name (np. runda 65) traktuj ją jak tile. Wiersz z ancestor=1 pomiń przy imporcie. Po scaleniu dopasuj pole commit manifestu na F do sha z aktualnej kontroli i zweryfikuj paczkę według punktu 2.

Przed importem porównaj cel junctionu z F:\kamion-archiwum\produkty-podlasie\<kafel>. Gdy link jest zerwany lub prowadzi do innego kafla, wstrzymaj import i zgłoś ścieżkę liderowi.

### Ponowna kontrola przed odbiorem

Z katalogu worktree rundy 73 uruchom `pwsh -File artifacts/codex-podlasie-produkty73-s25/audit.ps1 recheck`. Skrypt zapisuje stan Git i cache w recheck.csv. Po archiwizacji dla wierszy z ancestor=0 i status=exit=0 porównaj sha z polem commit manifestu przez junction na F. Importuj świat i trasę z tej samej paczki po sprawdzeniu rozmiarów, SHA-256 i nagłówków. Zachowaj CSV sprzed usunięcia worktree, bo kolejny skan pominie usunięte wpisy.
### Odbiór po zmianie main

Jeśli kolumna main różni się między before.csv i after.csv, do oceny scalenia użyj końcowego pomiaru dla tej samej pary branch i sha. Gdy gałąź zmieniła się od pomiaru, ponów kontrolę jej bieżącego commitu przed wyborem manifestu z magazynu na F.
Z katalogu worktree danej rundy uruchom `pwsh -File artifacts/<nazwa-zadania>/audit.ps1 recheck`, jeśli do raportu dołączono ten skrypt. W rundzie 75 użyj nazwy `codex-podlasie-produkty75-s25`. Skrypt zapisuje stan Git i cache w recheck.csv. Po archiwizacji dla wierszy z ancestor=0 i status=exit=0 porównaj sha z polem commit manifestu przez junction na F. Importuj świat i trasę z tej samej paczki po sprawdzeniu rozmiarów, SHA-256 i nagłówków. Zachowaj CSV sprzed usunięcia worktree, bo kolejny skan pominie usunięte wpisy.

Przy odbiorze sprawdź w raporcie nazwę kolumny z bajtami. Zero skopiowanych bajtów opisuje tylko daną rundę. Aby ustalić rozmiar wcześniejszej dostawy, zsumuj rozmiary plików z manifestu odpowiadającego wybranej rewizji.
Przy odbiorze wariantów takich jak 062-099 i 062-099-r2 zachowaj pełną nazwę gałęzi wraz z SHA w protokole. Oba warianty korzystają z junctionu artifacts/produkty-podlasie/podlaskie-062-099 na F. Po archiwizacji wybierz manifest po polu commit i sprawdź pliki według punktu 2. Żadna z tych dwóch rewizji z after.csv rundy 77 nie była scalona w chwili pomiaru.

Gdy w raporcie występują równocześnie wariant podstawowy i r2 (np. 062-099 w rundzie 78), sprawdź scalenie każdego osobno. We wspólnym junctionie podlaskie-062-099 wybierz manifest po pełnym SHA odbieranej rewizji. Kolejność wierszy CSV nie określa wersji do importu.
Jeśli after.csv zawiera wyłącznie niescalone kafle, jak w rundzie 82, po scaleniu uruchom z worktree tej rundy `pwsh -File artifacts/codex-podlasie-produkty82-s25/audit.ps1 recheck`. W recheck.csv sprawdź status, ancestor i sha przed archiwizacją. Do importu wybierz przez junction manifest dla tego SHA dopiero po potwierdzeniu kopii na F.

## Odbiór po rundzie 85

Żadna z 11 rewizji w artifacts/codex-podlasie-produkty85-s25/after.csv z nazwą tile-podlaskie-*-s25 nie była scalona. Jeśli junction już istnieje, przed importem porównaj sha z kolumny audytu z polem commit w manifest.json w katalogu kafla lub revisions/<SHA>. Przy braku zgodnej paczki odłóż import tej rewizji do czasu scalenia i weryfikacji kopii na F.

Przy imporcie rozróżniaj kod wyjścia zadania od wyniku Git. W CSV rundy 88 status exit=0 oznacza ukończenie generatora, a ancestor=1 wyklucza odbiór tej rewizji. Po ponownym audycie wymagaj ancestor=0 i exit=0. Przez junction artifacts/produkty-podlasie/<kafel> wybierz na F manifest z commit równym sha z audytu. Przed importem porównaj rozmiary i SHA-256 plików oraz sprawdź nagłówki glTF 2 w GLB.
Przy odbiorze filtruj after.csv po branch zgodnym z tile-podlaskie-*-s25 przed sprawdzeniem statusu i scalenia. Wpisy innych zadań z Library=True (np. codex-kafle-poprawki-s25 w rundzie 89) pomiń przy wyborze manifestu z magazynu na F.

Gdy worktree audytu już nie istnieje, odczytaj branch i sha z kopii after.csv w centralnym katalogu artifacts danej rundy. Przed importem sprawdź git merge-base --is-ancestor <sha> main i wymagaj kodu 0. Przez junction kafla na F wybierz manifest z commit równym temu sha i zweryfikuj paczkę według punktu 2.

Przy odbiorze z magazynu na F pomiń kolumny Library i Temp. Mogą mieć wartość True nawet po wyczyszczeniu cache, gdy pozostały pliki .meta. Kompletność importu sprawdzaj według wykazu produktów w manifeście wybranej rewizji.

Przed czyszczeniem cache po odbiorze sprawdź, czy Unity nadal używa danego worktree. Status `exit=0` dotyczy zadania CLI. Otwarty projekt może nadal zapisywać pliki w `Library` i `Temp`. Do importu wystarczą zweryfikowane produkty z katalogu manifestu na F.
Przed importem z junctionu na F sprawdź, czy projekt odbiorowy jest wolny. Porównaj czas zakończenia w cli.status z czasem startu procesów Codex i Unity wskazujących ten katalog lub jego alias. Jeśli po exit=0 ruszyła kolejna sesja, odłóż import i czyszczenie Library oraz Temp do jej zakończenia. Zachowaj pliki .meta.

Przy ponownym odbiorze sprawdź nazwę gałęzi w rejestrze Git. Katalog worktree może być ponownie użyty przez inną gałąź. W raporcie rundy 95 kolumna tile w recheck.csv wskazuje gałąź, a path służy wyłącznie do odnalezienia źródła. Do importu dobierz manifest według sha.

Przed importem z magazynu na F sprawdź, czy SHA gałęzi nadal odpowiada polu commit manifestu. Gdy main zmienił się między pomiarami, porównaj również pola sha z obu CSV. Zmiana samego main nie potwierdza scalenia kafla.

Po ponownym audycie porównaj recheck.csv z after.csv po parze (tile, sha). Jeśli zmieniło się sha, sprawdź exit=0 dla nowego zadania i scalenie nowej rewizji przed wyborem manifestu z junctionu. Gdy wszystkie wiersze mają ancestor=1, lista nowych dostaw do importu jest pusta.

Przy odbiorze z magazynu rozróżniaj dwa wyniki kontroli. Kolumna ancestor opisuje scalenie w Git, a „SHA OK” dotyczy porównania plików z manifestem na F. Wartość „n/d” oznacza brak weryfikacji paczki w tej rundzie. Przed importem przez junction kafla sprawdź manifest właściwej rewizji według punktu 2.
Przy odbiorze odróżniaj bajty skopiowane w danej rundzie od rozmiaru dostawy w manifeście. Wiersz z 0 B i SHA OK = n/d pomiń przy aktualizacji importu. Zachowaj ostatnią zweryfikowaną wersję kafla.
