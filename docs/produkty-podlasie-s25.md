# Magazyn produktów Podlasia S25

Katalog odbioru to C:\Users\matma\Documents\Claude\kamion\artifacts\produkty-podlasie\podlaskie-XXX-YYY. Każdy kafel ma manifest.json. Pole commit identyfikuje scaloną rewizję. Klucze files są względnymi ścieżkami w paczce. Wartości zawierają kolejno bajty, SHA-256 i historyczną ścieżkę źródłową. Ta ostatnia może już nie istnieć. Pole total obejmuje także wejścia i dowody.

1. Wybierz kafel z glb równym 130 i niepustymi routes, worlds oraz manifests. glb równe 0 oznacza brak świata. Takie archiwa służą tylko do wznowienia pracy. Nie aktywuj ich w grze.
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
 
## Odbiór produktów z rundy produkty15

Po wskazaniu rewizji z mine.csv lub second.csv uruchom z worktree `uv run --no-project python artifacts/codex-podlasie-produkty15-s25/audit.py`. W audit.csv wymagaj OK dla wybranego kafla. Kontrola odczytuje manifest przez junction na C i sprawdza pliki na F. W dziesięciu paczkach z 130 GLB świata dodatkowy model leży poza katalogiem world. Do izolowanego projektu odbiorowego przenieś Data/raw/derived/<id> i Data/Regions/<id>/generated według world_manifest.json. Nie importuj cache.

Z routes wybierz dokładnie <id>_route.bytes. Dla 082-082 pomiń final.bytes, dla 086-080 użyj trasy z derived. Dla 087-079 przed aktywacją sprawdź odtworzony KRTG w playerze i szwy DK66. Dwa eksporty z bbf3b2b58b dały ten sam skrót, zgodność z oryginałem UNVERIFIED. Pomiń 071-083, 094-067 i 096-069 do czasu uzupełnienia wejść i budowy świata.
