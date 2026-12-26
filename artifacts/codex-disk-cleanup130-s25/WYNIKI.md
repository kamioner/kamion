# Porządki 130 · 2026-12-26 08:22

Na E częściowo usunięto codex-szybszy-generator-s25. Rozmiar logiczny spadł z 25 913 274 708 do 3 856 850 341 B (różnica 22,056 GB). Pomiar przed obejmował jeszcze trwające zadanie. Zmiany wolnego miejsca obejmują równoległe procesy. GB = 10⁹ B.

| Dysk | Przed GB | Po GB | Zmiana GB |
|---|---:|---:|---:|
| C | 42,956 | 40,870 | -2,085 |
| D | 29,852 | 29,676 | -0,176 |
| E | 45,373 | 61,631 | 16,258 |

## Wynik i decyzje lidera

- E — exit=0, czysty status, potwierdzony przodek main, sprawdzone kolejki i procesy. Po -DryRun skrypt rmwt.ps1 odpiął linki wewnętrzne. Git wyrejestrował katalog, ale zgłosił Filename too long. Po git worktree prune gałąź pozostała. W E:\kamion-wt\codex-szybszy-generator-s25 zostało 59 467 plików, w tym 13 267 .meta. Pozostał też alias w .claude/worktrees. Lider powinien sprawdzić pozostałości i zdecydować o usunięciu wraz z .meta. Dla kolejnych uruchomień rozważyć obsługę długich ścieżek w rmwt.ps1.
- D — rmwt.ps1 chroni codex-odbior-13-s25 (69,308 GB). Najpierw sprawdzić wynik codex-publikacja13-s25 (27,148 GB) i codex-ktl-q15-ladowanie-s25 (11,465 GB) przed ewentualnym scaleniem. Nie znaleziono D:/kamion-archive ani D:/kamion-backup.
- Pozostałe sieroty zachowane. Na C codex-game-triage126-s25 (0,483 GB) jest niescalony, tile-bialystok-dojlidy-gorne-s25 chroniony. Na E scalony codex-disk-cleanup128-s25 (1,434 GB) zawiera 160 plików spoza drzewa Git, w tym .meta. Przed decyzją o usunięciu zweryfikować kopię z rundy 129.
- Sprawdzono queue.txt, research-pending.txt, tymczasowe listy p i p2 (p2 nie znaleziono) i PRZEJECIE-LIDERA. Wszystkie znalezione Library chronione. Nie znaleziono kwalifikujących się Temp, obj, .pytest_cache w korzeniu ani __pycache__ w tests, scripts i tools. Brak cli-try*.log ponad 50 MB w skanowanych katalogach. Próba uv cache prune przerwana w oczekiwaniu na blokadę.
- Bez zmian w grze, testów GIS, Unity i visual-qa. Zgodnie z poleceniem commit obejmuje tylko raport.

## Pomiary przed czyszczeniem

Rozmiary logiczne bez punktów ponownej analizy. Library jest częścią rozmiaru worktree. Skan nie był atomowy.

### C · do 30 największych

| Katalog | GB |
|---|---:|
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build` | 67,416577 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3` | 11,823904 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25` | 10,313739 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425` | 8,484100 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25` | 7,965310 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25` | 7,385310 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-23-s25` | 6,894483 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-waskie-drogi-pomiar-s25` | 6,802020 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-domy-na-drodze-s25` | 6,765897 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-place-odbioru-s25` | 6,343106 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-starty-ofert-s25` | 6,316810 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-droga-teren-s25` | 6,304151 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-limity-tras-s25` | 6,303298 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-strzalki-pasow-s25` | 6,302650 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-miejsca-s25` | 6,301089 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-zatrzymania-obrazu-s25` | 6,300981 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-start-kursu-przeglad-s25` | 6,300909 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-092-092-s25` | 6,300539 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-naprawa-s25` | 6,299322 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-znaki-poprawki-s25` | 6,298309 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-znaki-oferty-s25` | 6,298125 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-szerokosc-poprawki2-s25` | 6,298096 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-szerokosc-poprawki-s25` | 6,297684 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-dzialki-szybkosc-s25` | 6,297349 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-budynki-na-jezdni-s25` | 6,297276 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\opus-przeglad-dzialki-s25` | 6,297228 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\grok-przeglad-tekstury-s25` | 6,296119 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-backlog-stan-s25` | 6,284654 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport-036-s25` | 6,243752 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-eksport-040-s25` | 6,243751 |

### D · do 30 największych

| Katalog | GB |
|---|---:|
| `D:\kamion-wt\codex-odbior-13-s25` | 69,307781 |
| `D:\kamion-wt\codex-publikacja13-s25` | 27,148011 |
| `D:\kamion-wt\codex-kafle-poprawki-s25` | 11,892856 |
| `D:\kamion-wt\codex-ktl-q15-ladowanie-s25` | 11,464601 |
| `D:\kamion-wt\codex-ktl-odbior-unity-s25` | 11,281089 |
| `D:\kamion-wt\codex-siatki-pomiar-s25` | 10,201688 |
| `D:\kamion-wt\codex-ktl-q5-19-s25` | 9,395794 |
| `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` | 7,373053 |
| `D:\kamion-wt\tile-podlaskie-079-085-r2-s25` | 7,331982 |
| `D:\kamion-wt\tile-podlaskie-063-107-r2-s25` | 7,176157 |
| `D:\kamion-wt\codex-ktl-eksport-001-s25` | 6,129625 |
| `D:\kamion-wt\codex-g91-b6703-s25` | 6,077845 |
| `D:\kamion-wt\codex-g56-b3201-s25` | 5,815082 |
| `D:\kamion-wt\codex-post12-integ4-s25` | 4,754038 |
| `D:\kamion-wt\codex-post12-integ3-s25` | 4,746100 |
| `D:\kamion-wt\studio-pierwsza-godzina` | 2,109284 |
| `D:\kamion-wt\studio-interfejs` | 2,102183 |
| `D:\kamion-wt\studio-rezyser` | 2,074619 |

### E · do 30 największych

| Katalog | GB |
|---|---:|
| `E:\kamion-wt\build12-s25` | 203,835877 |
| `E:\kamion-wt\codex-kafle-komplet-s25` | 59,079457 |
| `E:\kamion-wt\codex-szybszy-generator-s25` | 25,913275 |
| `E:\kamion-wt\codex-ktl-q13-player-s25` | 17,610071 |
| `E:\kamion-wt\codex-grajewo-build-s25` | 13,514791 |
| `E:\kamion-wt\codex-ktl-q16-zimny-start-s25` | 13,182724 |
| `E:\kamion-wt\codex-ktl-q14-knyszyn-s25` | 11,462648 |
| `E:\kamion-wt\codex-ktl-q12-obraz-s25` | 8,768774 |
| `E:\kamion-wt\tile-podlaskie-089-153-s25` | 7,896502 |
| `E:\kamion-wt\tile-podlaskie-091-136-s25` | 7,744861 |
| `E:\kamion-wt\codex-siatki-wspolne-s25` | 6,314508 |
| `E:\kamion-wt\codex-disk-cleanup130-s25` | 6,308024 |
| `E:\kamion-wt\codex-podlasie-produkty99-s25` | 6,308014 |
| `E:\kamion-wt\codex-disk-cleanup131-s25` | 6,308006 |
| `E:\kamion-wt\codex-zywy-zaklad-s25` | 6,307900 |
| `E:\kamion-wt\codex-slepe-pasy-s25` | 6,307423 |
| `E:\kamion-wt\codex-brama-magazynu-s25` | 6,305908 |
| `E:\kamion-wt\codex-ktl-luki-naprawa-s25` | 6,280340 |
| `E:\kamion-wt\codex-ktl-eksport-027-s25` | 6,225421 |
| `E:\kamion-wt\codex-g71-b4703-s25` | 5,991704 |
| `E:\kamion-wt\codex-g11-polskie-nazwy-s25` | 4,949317 |
| `E:\kamion-wt\grok-odczyt` | 2,015780 |
| `E:\kamion-wt\codex-disk-cleanup128-s25` | 1,433891 |

### artifacts · do 30 największych

| Katalog | GB |
|---|---:|
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25` | 13,501689 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-integ-gra-s25` | 7,104411 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\fala-s26` | 6,041233 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dw669-publikacja-s25` | 4,934759 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity-s25` | 4,586379 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-przeglad-szerokosci3-s25` | 3,157479 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity5-s25` | 3,097675 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-integracja-s25` | 2,880471 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\studio` | 2,830302 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity4-s25` | 2,761735 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-bramy-dw669-s25` | 2,428900 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity2-s25` | 2,418451 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\build13-s26` | 2,392516 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-odbior3-s25` | 2,224296 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-limity-predkosci-s25` | 1,825286 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-nowe-kafle-s25` | 1,257367 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25` | 1,074990 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25` | 0,978972 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25` | 0,903917 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25` | 0,756773 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dojazd-do-doku-s25` | 0,755180 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-pomiar-s25` | 0,723663 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25` | 0,646678 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-pomiar-bez-zdjec-s25` | 0,614856 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25` | 0,494979 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25` | 0,478765 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25` | 0,366550 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25` | 0,354397 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25` | 0,314141 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-13-s25` | 0,240928 |

### Library · do 30 największych

| Katalog | GB |
|---|---:|
| `E:\kamion-wt\build12-s25\game\Library` | 48,942055 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library` | 18,830891 |
| `D:\kamion-wt\codex-odbior-13-s25\game\Library` | 5,954971 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library` | 2,878327 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library` | 0,580965 |
| `D:\kamion-wt\codex-kafle-poprawki-s25\game\Library` | 0,006883 |

## Niescalone gałęzie z końcowym exit (232)

Kod różny od zera oznacza zakończenie z błędem. Przed integracją sprawdzić wynik.

- codex-b092-s25 · exit=0
- codex-b092fix-s25 · exit=0
- codex-b103-s25 · exit=0
- codex-b106-s25 · exit=0
- codex-b113-s25 · exit=0
- codex-b113fix-s25 · exit=0
- codex-b116-s25 · exit=0
- codex-b116fix-s25 · exit=0
- codex-b131-s25 · exit=0
- codex-b134-s25 · exit=0
- codex-b135-s25 · exit=0
- codex-b135fix-s25 · exit=0
- codex-b136-s25 · exit=0
- codex-b136fix-s25 · exit=0
- codex-b137-s25 · exit=0
- codex-b137fix-s25 · exit=0
- codex-b138-s25 · exit=0
- codex-b139-s25 · exit=0
- codex-b141-s25 · exit=0
- codex-b142-s25 · exit=0
- codex-b144-s25 · exit=0
- codex-b146-s25 · exit=0
- codex-b147-s25 · exit=0
- codex-b152-s25 · exit=0
- codex-b153-s25 · exit=0
- codex-b154-s25 · exit=0
- codex-b155-s25 · exit=0
- codex-b155fix-s25 · exit=0
- codex-b156-s25 · exit=0
- codex-b156fix-s25 · exit=0
- codex-b157-s25 · exit=0
- codex-b157fix-s25 · exit=0
- codex-b158-s25 · exit=0
- codex-b158fix-s25 · exit=0
- codex-b162-s25 · exit=0
- codex-b163-s25 · exit=0
- codex-b165-s25 · exit=0
- codex-b165fix-s25 · exit=0
- codex-b167-s25 · exit=0
- codex-b168-s25 · exit=0
- codex-b169-s25 · exit=0
- codex-b169fix-s25 · exit=0
- codex-b170-s25 · exit=0
- codex-b171-s25 · exit=0
- codex-b171fix-s25 · exit=0
- codex-b172-s25 · exit=0
- codex-b173-s25 · exit=0
- codex-b174-s25 · exit=0
- codex-b175-s25 · exit=0
- codex-b176-s25 · exit=0
- codex-b177-s25 · exit=0
- codex-b181-s25 · exit=0
- codex-b186-s25 · exit=0
- codex-b188-s25 · exit=0
- codex-b189-s25 · exit=0
- codex-b189fix-s25 · exit=0
- codex-b190-s25 · exit=0
- codex-b191-s25 · exit=0
- codex-b192-s25 · exit=0
- codex-b193-s25 · exit=0
- codex-b194-s25 · exit=0
- codex-b195-s25 · exit=0
- codex-b195fix-s25 · exit=0
- codex-b196-s25 · exit=0
- codex-b197-s25 · exit=0
- codex-b198-s25 · exit=0
- codex-b199-s25 · exit=0
- codex-b199fix-s25 · exit=0
- codex-b200-s25 · exit=0
- codex-b201-s25 · exit=0
- codex-b206-s25 · exit=0
- codex-b207-s25 · exit=0
- codex-b208-s25 · exit=0
- codex-b209-s25 · exit=0
- codex-b210-s25 · exit=0
- codex-b211-s25 · exit=0
- codex-b212-s25 · exit=0
- codex-b213-s25 · exit=0
- codex-b229-s25 · exit=0
- codex-b231-s25 · exit=0
- codex-b234-s25 · exit=0
- codex-b239-s25 · exit=0
- codex-b240-s25 · exit=0
- codex-b241-s25 · exit=0
- codex-b243-s25 · exit=0
- codex-b246-s25 · exit=0
- codex-b247-s25 · exit=0
- codex-b249-s25 · exit=0
- codex-b250-s25 · exit=0
- codex-b252-s25 · exit=0
- codex-b254-s25 · exit=0
- codex-b255-s25 · exit=0
- codex-b256-s25 · exit=0
- codex-b257-s25 · exit=0
- codex-b258-s25 · exit=0
- codex-b259-s25 · exit=0
- codex-b260-s25 · exit=0
- codex-b261-s25 · exit=0
- codex-b262-s25 · exit=0
- codex-b263-s25 · exit=0
- codex-b264-s25 · exit=0
- codex-b266-s25 · exit=0
- codex-b267-s25 · exit=0
- codex-b268-s25 · exit=0
- codex-b269-s25 · exit=0
- codex-b270-s25 · exit=0
- codex-b271-s25 · exit=0
- codex-b272-s25 · exit=0
- codex-b455-s25 · exit=0
- codex-b549-s25 · exit=0
- codex-b551-s25 · exit=0
- codex-b556-s25 · exit=0
- codex-disk-cleanup131-s25 · exit=0
- codex-etap3-plan-s25 · exit=0
- codex-g11-polskie-nazwy-s25 · exit=0
- codex-g121-b9712-s25 · exit=0
- codex-g50-b2609-s25 · exit=0
- codex-g51-b2701-s25 · exit=0
- codex-g51-b2702-s25 · exit=0
- codex-g51-b2715-s25 · exit=0
- codex-g54-b3001-s25 · exit=0
- codex-g56-b3201-s25 · exit=0
- codex-g56-b3207-s25 · exit=0
- codex-g56-b3210-s25 · exit=0
- codex-g56-b3214-s25 · exit=0
- codex-g63-b3903-s25 · exit=0
- codex-g63-b3907-s25 · exit=0
- codex-g70-b4614-s25 · exit=0
- codex-g71-b4703-s25 · exit=0
- codex-g80-b5601-s25 · exit=0
- codex-g91-b6703-s25 · exit=0
- codex-game-triage126-s25 · exit=0
- codex-grajewo-build-s25 · exit=0
- codex-kafle-komplet-s25 · exit=130
- codex-kafle-ogon-s25 · exit=0
- codex-kafle-poprawki-s25 · exit=0
- codex-ktl-eksport-001-s25 · exit=0
- codex-ktl-eksport-002-s25 · exit=0
- codex-ktl-eksport-004-s25 · exit=0
- codex-ktl-eksport-007-s25 · exit=0
- codex-ktl-eksport-008-s25 · exit=0
- codex-ktl-eksport-010-s25 · exit=0
- codex-ktl-eksport-012-s25 · exit=0
- codex-ktl-eksport-014-s25 · exit=0
- codex-ktl-eksport-016-s25 · exit=0
- codex-ktl-eksport-018-s25 · exit=0
- codex-ktl-eksport-020-s25 · exit=0
- codex-ktl-eksport-027-s25 · exit=0
- codex-ktl-eksport-030-s25 · exit=0
- codex-ktl-eksport-031-s25 · exit=0
- codex-ktl-eksport-032-s25 · exit=0
- codex-ktl-eksport-033-s25 · exit=0
- codex-ktl-eksport-034-s25 · exit=0
- codex-ktl-eksport-035-s25 · exit=0
- codex-ktl-eksport-036-s25 · exit=0
- codex-ktl-eksport-037-s25 · exit=0
- codex-ktl-eksport-038-s25 · exit=0
- codex-ktl-eksport-039-s25 · exit=0
- codex-ktl-eksport-040-s25 · exit=0
- codex-ktl-eksport-042-s25 · exit=0
- codex-ktl-luki-naprawa-s25 · exit=1
- codex-ktl-odbior-unity-s25 · exit=0
- codex-ktl-profile-drog-s25 · exit=0
- codex-ktl-q11-las-szwy-s25 · exit=0
- codex-ktl-q12-obraz-s25 · exit=0
- codex-ktl-q13-player-s25 · exit=0
- codex-ktl-q14-knyszyn-s25 · exit=0
- codex-ktl-q15-ladowanie-s25 · exit=0
- codex-ktl-q16-zimny-start-s25 · exit=0
- codex-ktl-q5-19-s25 · exit=0
- codex-odbior-kursow-s25 · exit=0
- codex-odbior-nowe-kafle-s25 · exit=0
- codex-oferty-przebudowa-s25 · exit=0
- codex-petla-fix-01-s25 · exit=0
- codex-place-odbioru-s25 · exit=0
- codex-playmode-ktl-s25 · exit=0
- codex-post12-integ-s25 · exit=0
- codex-post12-integ2-s25 · exit=0
- codex-post12-integ3-s25 · exit=0
- codex-post12-integ4-s25 · exit=0
- codex-przeglad-galezi-s25 · exit=0
- codex-publikacja13-s25 · exit=0
- codex-rozwidlenia-znak-s25 · exit=0
- codex-siatki-pomiar-s25 · exit=0
- codex-siatki-wspolne-s25 · exit=0
- codex-slepe-pasy-s25 · exit=0
- codex-szerokosci-reszta-s25 · exit=0
- codex-tykocin-obrys-s25 · exit=0
- grok-przeglad-tekstury-s25 · exit=0
- helium-budynki-na-jezdni-s25 · exit=0
- helium-dzialki-szybkosc-s25 · exit=0
- helium-kafle-obrazy-s25 · exit=0
- helium-ktl-092-092-s25 · exit=0
- helium-ktl-droga-teren-s25 · exit=0
- helium-przyciecia-kod-s25 · exit=0
- helium-publikacja-przeglad-s25 · exit=0
- helium-starty-ofert-s25 · exit=0
- helium-strzalki-pasow-s25 · exit=0
- helium-tor-naczepy-s25 · exit=0
- helium-znaki-miejsca-s25 · exit=0
- helium-znaki-naprawa-s25 · exit=0
- mistral-backlog-stan-s25 · exit=0
- mistral-domy-na-drodze-s25 · exit=0
- mistral-limity-tras-s25 · exit=0
- mistral-place-odbioru-s25 · exit=0
- mistral-review-integration2-s25 · exit=0
- mistral-review-w20-vqa-s25 · exit=0
- mistral-runnery-net-s25 · exit=0
- mistral-start-kursu-przeglad-s25 · exit=0
- mistral-szerokosc-poprawki-s25 · exit=0
- mistral-szerokosc-poprawki2-s25 · exit=0
- mistral-waskie-drogi-pomiar-s25 · exit=0
- mistral-zatrzymania-obrazu-s25 · exit=0
- mistral-zdjecia-kafli-a-s25 · exit=0
- mistral-zdjecia-kafli-b-s25 · exit=0
- mistral-zdjecia-kafli-c-s25 · exit=0
- mistral-znaki-oferty-s25 · exit=3
- mistral-znaki-poprawki-s25 · exit=0
- opus-przeglad-dzialki-s25 · exit=3
- tile-dk65-grajewo-22-s25 · exit=0
- tile-dk65-grajewo-23-s25 · exit=3
- tile-podlaskie-062-099-r2-s25 · exit=0
- tile-podlaskie-062-099-s25 · exit=0
- tile-podlaskie-063-107-r2-s25 · exit=0
- tile-podlaskie-067-106-r2-s25 · exit=0
- tile-podlaskie-069-118-s25 · exit=0
- tile-podlaskie-079-085-r2-s25 · exit=0
- tile-podlaskie-088-151-s25 · exit=0
- tile-podlaskie-089-153-s25 · exit=0
- tile-podlaskie-090-138-s25 · exit=0
- tile-podlaskie-091-136-s25 · exit=0
- tile-podlaskie-104-151-r2-s25 · exit=0
