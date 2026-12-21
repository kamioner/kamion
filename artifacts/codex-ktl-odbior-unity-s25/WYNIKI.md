# Odbiór KTL etapu 3 — NIE

Unity 6000.3.28f1, GTX 1070. Odbiór zatrzymany przed renderowaniem. Przy -ktl 1 edytor zgłosił enabled=True factory=False ([pomiar](activation.txt), [log](editor.log)). WorldStreamer.cs w okolicy 1755 odrzuca aktywację bez fabryki, a w okolicy 1628 kompilacja gracza zawsze zwraca false. W źródłach gry brak przypisania KtlRootFactory. Brakuje też Assets/_Generated/World/knyszyn-w/World_knyszyn-w_High.unity wymaganej przez LabBuild. Nie zmieniano zabezpieczeń.

## Zakres i wynik

Zamiast deklarowanych 3787 dostępna była [migawka](manifest.json) 4034 wpisów i 4036 plików. Poza migawką podlaskie-115-072 i podlaskie-115-073. Brak osobnej listy pierwotnych 3787. [Odczyt w Unity](read.csv) obejmował każdy wpis i dekompresję obsługiwanych sekcji. 4027 OK, 7 odrzuconych. Dla wszystkich siedmiu SHA-256 zgadza się z manifestem, nagłówek KTL2 ma wersje 2/1/1 zamiast 2/2/1. Nie zmieniano eksportu ani runtime. Stan po pomiarze bez zmian.

|ID podlaskie | SW E, N w EPSG:2180 (m) |
|---|---|
|077-093|729867, 580863|
|078-120|731915, 636159|
|081-119|738059, 634111|
|086-099|748299, 593151|
|086-115|748299, 625919|
|086-116|748299, 627967|
|105-107|787211, 609535|

## Próba do powtórki

[Współrzędne SW, udziały powierzchni i szwy](audit.txt). Z co dwunastego poprawnie odczytanego kafla według indeksu wybrano kandydatów według pokrycia. Pola z 1–99 budynkami (robocze kryterium wsi) 109-078, 082-085, 087-063, 080-080. Las 095-140, 096-142, 101-139. Woda 078-157 (34,45%). Styki według siatki regionów 092-092 z dw678-11 oraz 084-114 z dk65-grajewo-05.

Łańcuch od dw678-11 na południe przez 092-092 do 092-087 wybrano według sumy rekordów grafu. Na pięciu granicach KTL–KTL po 1025 wspólnych próbek NMT, maksymalna różnica 0 cm, zero rozbieżności masek. Nie potwierdzono przejezdności. Brak pomiaru granicy sceny, dziur w siatce, kolizji i ciągłości dróg.

Brak przejazdu, p50/p95/p99 klatek, czasów generowania, pamięci i PNG High clear/overcast przed i po. Brak podstaw do oceny wyglądu. [77 testów budżetowych przeszło](tests.txt). Unity utworzyło [26 nieśledzonych meta](meta.txt) poza sondą. Pozostawiono je poza commitem.

## Dla lidera

Karty codex-ktl-q5-01-s25 (fabryka), 02 (player), 03 (eksport). Po integracji i odtworzeniu scen High powtórzyć odbiór z przypiętym manifestem, sprawdzić aktywację oraz drogę przed pomiarem jazdy i zdjęciami z tych samych kamer.

Sonda Editor KtlAcceptance.Run wymaga KTL_INPUT (katalog KTL), KTL_OUT (katalog dowodów), snapshot.txt (hash biblioteki, następnie ID po jednym w wierszu) i -ktl 1. Analiza audit.py przyjmuje oba katalogi w tej kolejności przez wgpy.cmd, PYTHONPATH obejmuje tools/worldgen i lokalne artifacts/deps (lz4 4.4.5).
