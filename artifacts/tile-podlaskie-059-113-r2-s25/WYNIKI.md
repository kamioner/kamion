# Podlaskie 059-113 r2 • karta 552 • ADR 0938

Wynik warunkowy. Do integracji GIS, odbiór gracza oczekuje.
Gałąź tile-podlaskie-059-113-r2-s25. WIP 32635192c7, 895d20e6a0,
f14de55eed, 109055490f, 188dd21069, f4cbee7bda. Zmieniono region
(wejścia QA, graf, teren, budynki, trasa, generated), ADR i STATUS.
Manifesty wejściowe i sources.authored.json zachowane. Offline zamiast
ponownego pobrania. CheckOnly i DetachDerived exit 0 dla 14 plików
z SHA wg manifestów, 6 NMT, 4 orto, BDOT i LoD powiatu 2006, PBF.
Pierwsza próba stagingu przez junction C odrzucona, powtórzono na E
w tym samym worktree. Prywatne derived i generated. Kontrole kierunków
początkowo bez slotu, kontrola S–N powtórzona ze slotem. Budowa i testy
ze slotem heavy, zwolnionym w finally.

## Pomiary

Bez wcześniejszej bazy świata. Plan 12,1134 km i 97 budynków OSM
WORKING_VALUE. Wynik 68 węzłów, 71 krawędzi, 116 obrysów (93 BDOT,
23 OSM), 23 wysokości domyślne. EPSG:2180 [693003 621823 695051 623871],
kotwica 694027 622847 137,72 m PL-EVRF2007-NH, NMT 2049² bez luk,
127,74–151,92 m, orto 8192². 64 High i 64 Low. Derived regionu
245 plików, 645736435 B. SHA-256 i bajty produktów w sha256.txt.
Region 95,49 s, świat 1622,44 s, eksport 19,07 s, 1103 punkty.
Cztery pliki pytest 75 passed, 2 skipped w 546,40 s. Szczegóły w tests.log,
times.txt, time.log, region.log, world.log, export.log, gis.log i check2.log.
Trzy składowe skierowane, główna 64/69 węzłów/krawędzi. Jeden lane_blind_end
poza trasą na 1305823832. Zero podejrzanych par zamknięć, zero ścian >0,15 m.

## Dowody i ograniczenia

Obejrzano overview.png, link.png, gate.png i zestawienie review.png
z junctions i mapami GIS. Czarny obszar za szwem jest poza tym polem.
Weryfikacja verify.log, graph.log, reverse.log, route_obstacles.json.
Obwiednia skanu ±1,2 m na wysokości 0,35–3,8 m. Zero trafień wizualnych.
Lokalne EN braków (59,858 / -1024,070) i (-269,645 / 1024,518).
KRTG .bytes w dowodach poza game. Nie wybrano wzorców zabudowy.
Brak uzgodnionego importu Win64. Brak High clear/overcast, widoku kierowcy,
pomiaru VRAM, tekstur, przejazdu i zawracania. Lider powinien dołączyć
059-114, sprawdzić wjazd, skrajnię i skręty z naczepą oraz uzgodnić import
po kontroli PHONE_RUN. Do tego czasu traktować pole jako kontekstowe.

Staging i świat offline gotowe. Wcześniejsza blokada prep5 usunięta.
Końce zapisano wyłącznie na potrzeby kontroli technicznej. Odbiór ruchu
zestawów pozostaje wstrzymany. Nie udostępniać jako startu gry.

Graf w obu kierunkach przechodzi przez 10 węzłów, osie 2207,188 m.
BDOT10k podaje kolejno 6 m, 4 m żwiru i 5 m. Orto 2024 potwierdza
oba skręty łącznika. W rzucie świata przy bramie 14022528789 brak drogi
do paneli widocznej na orto. Szerokość bramy i zawracanie UNVERIFIED.
Brak potwierdzenia docelowego wjazdu w Kolnie i przejazdu zestawu przez
skręty. Budowa 1537270912 poza trasą. Eksport nie wykazał relacji zakazów
ani krawędzi z limitami. Brak danych nie potwierdza dopuszczenia ciężarówek.

Węzły grafów zgodne do zapisanej precyzji na W (4), E (3), S (1).
Na N dwa węzły bez grafu sąsiada. Piny W/E/S 2025, ciągłość wysokości
w playerze do zmierzenia. Skan 2204,9 m bez kolizji, próbki poza zakresem
na S i N odpowiednio 0,070 i 0,518 m. Sprawdzić je po połączeniu kafli.
