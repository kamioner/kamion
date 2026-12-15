# Porządki 15.12.2026 – codex-disk-cleanup11-s25

## Wynik 2026-12-15 11:42 czasu lokalnego

Usunięto 9 scalonych worktree oraz 17 osieroconych katalogów. Wszystkie gałęzie pozostawiono. Kontrola przez merge-base --is-ancestor, rmwt.ps1 z próbą, następnie git worktree prune po ustąpieniu chronionych wpisów.

| Dysk | Przed B | Po B | Zmiana GB | Usunięte logicznie B |
|---|---:|---:|---:|---:|
| C | 74312597504 | 173120565248 | 98.808 | 70666612619 |
| D | 26126823424 | 36276592640 | 10.15 | 0 |
| E | 75078922240 | 116609794048 | 41.531 | 33424328382 |

GB = 10⁹ B. Równolegle trwały inne operacje, więc zmiana wolnego miejsca obejmuje też ich skutki. Rankingi powstawały kolejno od 03:51. Rozmiary worktree sprzed usuwania są orientacyjne ze względu na zmiany w trakcie pracy. Dla g21-zjazd policzono tylko końcową resztę po zwolnieniu blokady logu. Library, Temp, obj i cache Pythona usuwano wraz z katalogami. Przy kontroli pozostałych niescalonych zleceń z początkowej listy nie znaleziono dodatkowych cache do usunięcia. Globalny uv poza repo pozostawiono. Brak cli-try*.log powyżej 50 MB w sprawdzonych niechronionych katalogach. Bez Unity, visual-qa i testów GIS – zmiana wyłącznie raportowa.

### Do decyzji lidera

- Na D najpierw sprawdzić codex-post12-integ3-s25 i codex-post12-integ4-s25. Na E sprawdzić codex-g11-polskie-nazwy-s25.
- Na C pozostawiono codex-podlasie-prep3-s25 wskazywany przez procesy oraz tile-bialystok-dojlidy-stoczni-s25 z prywatnym kaflem. Potwierdzić odbiór i zakończenie procesów.
- Zachować chronione kafle do odbioru. Ewentualne czyszczenie globalnego uv wymaga rozszerzenia zakresu.

### Niescalone gałęzie ze statusem exit= według main 
4f6c907e433ab58dd8c4fb0d0f2d5ff31c343aff
Liczba 124. Gwiazdka oznacza wpis w rejestrze worktree. Status zakończenia nie przesądza o przyjęciu wyniku.
- codex-b092-s25 exit=0
- codex-b092fix-s25 exit=0
- codex-b103-s25 exit=0
- codex-b106-s25 exit=0
- codex-b113-s25 exit=0
- codex-b113fix-s25 exit=0
- codex-b116-s25 exit=0
- codex-b116fix-s25 exit=0
- codex-b131-s25 exit=0
- codex-b134-s25 exit=0
- codex-b135-s25 exit=0
- codex-b135fix-s25 exit=0
- codex-b136-s25 exit=0
- codex-b136fix-s25 exit=0
- codex-b137-s25 exit=0
- codex-b137fix-s25 exit=0
- codex-b138-s25 exit=0
- codex-b139-s25 exit=0
- codex-b141-s25 exit=0
- codex-b142-s25 exit=0
- codex-b144-s25 exit=0
- codex-b146-s25 exit=0
- codex-b147-s25 exit=0
- codex-b152-s25 exit=0
- codex-b153-s25 exit=0
- codex-b154-s25 exit=0
- codex-b155-s25 exit=0
- codex-b155fix-s25 exit=0
- codex-b156-s25 exit=0
- codex-b156fix-s25 exit=0
- codex-b157-s25 exit=0
- codex-b157fix-s25 exit=0
- codex-b158-s25 exit=0
- codex-b158fix-s25 exit=0
- codex-b162-s25 exit=0
- codex-b163-s25 exit=0
- codex-b165-s25 exit=0
- codex-b165fix-s25 exit=0
- codex-b167-s25 exit=0
- codex-b168-s25 exit=0
- codex-b169-s25 exit=0
- codex-b169fix-s25 exit=0
- codex-b170-s25 exit=0
- codex-b171-s25 exit=0
- codex-b171fix-s25 exit=0
- codex-b172-s25 exit=0
- codex-b173-s25 exit=0
- codex-b174-s25 exit=0
- codex-b175-s25 exit=0
- codex-b176-s25 exit=0
- codex-b177-s25 exit=0
- codex-b181-s25 exit=0
- codex-b186-s25 exit=0
- codex-b188-s25 exit=0
- codex-b189-s25 exit=0
- codex-b189fix-s25 exit=0
- codex-b190-s25 exit=0
- codex-b191-s25 exit=0
- codex-b192-s25 exit=0
- codex-b193-s25 exit=0
- codex-b194-s25 exit=0
- codex-b195-s25 exit=0
- codex-b195fix-s25 exit=0
- codex-b196-s25 exit=0
- codex-b197-s25 exit=0
- codex-b198-s25 exit=0
- codex-b199-s25 exit=0
- codex-b199fix-s25 exit=0
- codex-b200-s25 exit=0
- codex-b201-s25 exit=0
- codex-b206-s25 exit=0
- codex-b207-s25 exit=0
- codex-b208-s25 exit=0
- codex-b209-s25 exit=0
- codex-b210-s25 exit=0
- codex-b211-s25 exit=0
- codex-b212-s25 exit=0
- codex-b213-s25 exit=0
- codex-b229-s25 exit=0
- codex-b231-s25 exit=0
- codex-b234-s25 exit=0
- codex-b239-s25 exit=0
- codex-b240-s25 exit=0
- codex-b241-s25 exit=0
- codex-b243-s25 exit=0
- codex-b246-s25 exit=0
- codex-b247-s25 exit=0
- codex-b249-s25 exit=0
- codex-b250-s25 exit=0
- codex-b252-s25 exit=0
- codex-b254-s25 exit=0
- codex-b255-s25 exit=0
- codex-b256-s25 exit=0
- codex-b257-s25 exit=0
- codex-b258-s25 exit=0
- codex-b259-s25 exit=0
- codex-b260-s25 exit=0
- codex-b261-s25 exit=0
- codex-b262-s25 exit=0
- codex-b263-s25 exit=0
- codex-b264-s25 exit=0
- codex-b266-s25 exit=0
- codex-b267-s25 exit=0
- codex-b268-s25 exit=0
- codex-b269-s25 exit=0
- codex-b270-s25 exit=0
- codex-b271-s25 exit=0
- codex-b272-s25 exit=0
- codex-b455-s25 exit=0
- codex-b549-s25 exit=0
- codex-b551-s25 exit=0
- codex-b556-s25 exit=0
- codex-g11-polskie-nazwy-s25 exit=0 (*)
- codex-post12-integ-s25 exit=0
- codex-post12-integ2-s25 exit=0
- codex-post12-integ3-s25 exit=0 (*)
- codex-post12-integ4-s25 exit=0 (*)
- codex-ui-10-s25 exit=0 (*)
- mistral-review-integration2-s25 exit=0
- mistral-review-w20-vqa-s25 exit=0
- tile-podlaskie-080-073-s25 exit=0 (*)
- tile-podlaskie-094-098-s25 exit=0 (*)
- tile-podlaskie-094-099-s25 exit=0 (*)
- tile-podlaskie-103-108-s25 exit=0 (*)

Wolne przed (B) C 74312597504, D 26126823424, E 75078922240. Rozmiary logiczne, bez punktów ponownej analizy.

## D:\kamion-wt – do 30 największych (B)

- tile-podlaskie-100-076-s25 8390700014
- tile-podlaskie-069-087-s25 8387507544
- tile-podlaskie-092-062-s25 7609269494
- tile-podlaskie-102-080-s25 7101813287
- tile-podlaskie-098-072-s25 7023944746
- tile-podlaskie-097-069-s25 6929651833
- tile-podlaskie-101-079-s25 6913404622
- tile-podlaskie-101-077-s25 6839370786
- tile-podlaskie-093-063-s25 6822810772
- tile-podlaskie-099-073-s25 6810025214
- tile-podlaskie-070-090-s25 6774569246
- tile-podlaskie-068-086-s25 6772940718
- tile-podlaskie-098-070-s25 6766410671
- tile-podlaskie-101-083-s25 6763479878
- tile-podlaskie-064-082-s25 6756252158
- tile-podlaskie-094-066-s25 6740049596
- tile-podlaskie-093-065-s25 6727236057
- tile-podlaskie-099-075-s25 6697240799
- tile-podlaskie-102-082-s25 6684754323
- tile-podlaskie-067-085-s25 6669464911
- tile-podlaskie-064-084-s25 6606492280
- tile-podlaskie-069-089-s25 6603440455
- tile-podlaskie-066-084-s25 6553066029
- tile-podlaskie-096-068-s25 6281986918
- tile-podlaskie-095-067-s25 6051697308
- codex-build12-integ3-s25 5351529866
- codex-post12-integ4-s25 4759104328
- codex-post12-integ3-s25 4751441118

## E:\kamion-wt – do 30 największych (B)

- build12-s25 203209372443
- tile-podlaskie-066-085-s25 8089298436
- tile-podlaskie-115-078-s25 7625365050
- tile-podlaskie-097-118-s25 7538171905
- tile-podlaskie-111-114-s25 7486792701
- tile-podlaskie-110-113-s25 7368107316
- tile-podlaskie-115-079-s25 7231094499
- tile-podlaskie-093-056-s25 7044444924
- tile-podlaskie-097-117-s25 6953272760
- tile-podlaskie-093-057-s25 6842079129
- tile-podlaskie-097-119-s25 6828190296
- tile-podlaskie-064-083-s25 6709940764
- tile-podlaskie-099-074-s25 6699271020
- tile-podlaskie-067-086-s25 6641121544
- tile-podlaskie-065-084-s25 6631139257
- tile-podlaskie-111-113-s25 6546072110
- tile-podlaskie-075-126-s25 6151615469
- codex-g21-gps-s25 5573269986
- codex-traffic-06-s25 5572381692
- codex-g21-nawrot-s25 5572379896
- codex-ui-04-s25 5571857238
- codex-ui-05-s25 5571854589
- codex-ui-06-s25 5571848278
- codex-ui-wiernosc-s25 5569267267
- codex-ui-03-s25 5568969746
- codex-ui-02-s25 5568925929
- codex-ui-01-s25 5568923791
- codex-g21-aktywacja-s25 5568037308
- tile-podlaskie-115-077-s25 5562188219
- tile-podlaskie-071-089-s25 5559320319

## C:\Users\matma\Documents\Claude\kamion\.claude\worktrees – do 30 największych (B)

- win-build 146236750754
- codex-podlasie-prep3-s25 24802939745
- codex-regen-generatory-s25 18288224439
- tile-bialystok-dojlidy-gorne-s25 12987399139
- agent-a492e5af856a32ed3 11823904239
- codex-nav-industrialc-s25 10419348532
- tile-podlaskie-093-060-s25 8767785771
- agent-a1e9a7a0a869fb425 8484099738
- codex-g21-podpory-s25 7855664874
- codex-ktl-09-terrainjobs-s25 7440315354
- tile-podlaskie-076-124-s25 7241476695
- tile-podlaskie-092-060-s25 7241375406
- tile-podlaskie-076-126-s25 7208636283
- tile-podlaskie-093-059-s25 7119453145
- tile-podlaskie-075-125-s25 7033907357
- tile-podlaskie-070-088-s25 6961230769
- tile-podlaskie-093-058-s25 6923231770
- tile-bialystok-dojlidy-stoczni-s25 6597399724
- tile-podlaskie-071-088-s25 6585911918
- odbior-bialystok-dojlidy-zabludowska-s25 6212451017
- codex-g21-zjazd-s25 5850909021
- codex-ktl-15-tilescheduler-s25 5575575396
- codex-disk-cleanup11-s25 5571873267
- codex-ktl-03-network-s25 5571008576
- codex-build12-petla2-s25 5523810642
- codex-podlasie-produkty-s25 5519460203
- odbior-bialystok-pieczurki-s25 3135997193
- codex-swiat-runtime-s25 2604338114
- codex-podlasie-popraw1-s25 2000298979
- codex-g21-przewod-s25 1989475703

## C:\Users\matma\Documents\Claude\kamion\artifacts – do 30 największych (B)

- produkty-podlasie 73052569936
- regen-wave-20-s25 14523318211
- regen-wave-19-s25 13879171996
- codex-podlasie-odbior1-s25 12168335316
- codex-podlasie-prep2-s25 10039926117
- codex-bialystok-produkty2-s25 9985794102
- odbior-bialystok-dojlidy-kolonia-s25 9102770981
- codex-podlasie-popraw1-s25 6381283237
- codex-slope2-w669-s25 5830495486
- regen-wave-14-s24 4201925233
- drive-feel-s24 3486543423
- codex-podlasie-prep-s25 3269479129
- codex-w19-seams-s25 2798496305
- codex-gis-fix-s24 2461195814
- patches2-s24 2090744830
- vqa-wave5 1903314021
- fields4-s24 1687873739
- build12-s25 1643733354
- budget-w7-s24 1638993631
- fields-s24 1483576783
- s8-north-s24 1393570120
- banks-verges-s24 1248827546
- tile-bialystok-pieczurki-s25 1196130782
- plaza-barn-fix-s24 1136364102
- regen-wave-15-s25 1005138678
- vegetation-r3 970987956
- odbior-bialystok-bagnowka-s25 921073736
- impostor-rebake-s24 919332808
- klattow-s24 904681767
- odbior-bialystok-zawady-zachod-s25 891055711

## game/Library – do 30 największych (B)

- E:\kamion-wt\build12-s25 49555729304
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build 18830890837
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-nav-industrialc-s25 3009600672
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3 2878327423
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-zjazd-s25 2457788012
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-podpory-s25 2262794678
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-swiat-runtime-s25 2117361846
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-popraw1-s25 1511219711
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g19-oferty-s25 1494599724
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-odbior-g19-g20-s25 1493055087
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-katalog-s25 1492720358
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-przewod-s25 1492717118
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-brama-s25 1492715638
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-kierownica-g29-s25 1492426343
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-maczka-s25 1492416716
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-wiadukt-s25 1492414090
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425 580964730
- D:\kamion-archive – brak katalogu
- D:\kamion-backup 3858118441 B (tylko pomiar)

## Usunięte osierocone katalogi (B)

- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g19-oferty-s25 1981516675
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-brama-s25 1982853514
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-katalog-s25 1982858779
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-maczka-s25 1980966603
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-przewod-s25 1989475703
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-wiadukt-s25 1980964493
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-kierownica-g29-s25 1979675322
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-odbior-g19-g20-s25 1980456404
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-regen-generatory-s25 18288224439
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-swiat-runtime-s25 2604338114
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-testy-napraw-s25 3483519
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-dojlidy-zabludowska-s25 6212451017
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\odbior-bialystok-pieczurki-s25 3135997193

## Usunięte przez rmwt.ps1 (B z pomiaru przed)

- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-03-network-s25 5571008576
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-15-tilescheduler-s25 5575575396
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-ktl-09-terrainjobs-s25 7440315354 (Git wyrejestrował, po błędzie długości ścieżki usunięto osieroconą resztę)
- E:\kamion-wt\codex-g21-gps-s25 5573269986
- E:\kamion-wt\codex-traffic-06-s25 5572381692
- E:\kamion-wt\codex-ui-02-s25 5568925929

Zachowano 28 nieśledzonych plików .meta w katalogu meta/ przy kopii raportu w głównych artifacts. Weryfikacja SHA-256.

## Ponowna kontrola osieroconych katalogów i cache (B)

- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-popraw1-s25 2000298979
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-zjazd-s25 1045007
- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-g21-podpory-s25 1986308736

## Zakończone w trakcie pomiarów, rmwt.ps1 na E (B z pomiaru przed)

- E:\kamion-wt\codex-ui-01-s25 5568923791
- E:\kamion-wt\codex-ui-03-s25 5568969746
- E:\kamion-wt\codex-ui-04-s25 5571857238

Po obu rundach zachowano łącznie 57 plików .meta.

## Ostatni osierocony katalog (B)

- C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-nav-industrialc-s25 1988798796
