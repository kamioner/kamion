# Porządki 25.12.2026 • codex-disk-cleanup116-s25

Stan main beaa6d68dd. Pomiar końcowy 04:27:22 czasu lokalnego. GB = 10⁹ bajtów.

| Dysk | Wolne przed GB | Wolne po GB | Zmiana GB | Usunięto GB |
|---|---:|---:|---:|---:|
| C | 59.249 | 59.232 | -0.017 | 0 |
| D | 56.805 | 56.805 | 0 | 0 |
| E | 78.881 | 78.881 | 0 | 0 |

Nie usunięto żadnego katalogu ani gałęzi. Zmiana wolnego miejsca obejmuje równoległą pracę. Wśród worktree gałęzi scalonych z main są tylko bieżące zadanie i dwa chronione agent-*. git worktree prune -n -v nie wykazał wpisów.

Osierocone katalogi na C pozostawiono. codex-game-triage126-s25 (0,483 GB, exit=0) ma niescaloną gałąź potwierdzoną przez git merge-base --is-ancestor. tile-bialystok-dojlidy-gorne-s25 (6,226 GB) jest chroniony. Na D i E brak sierot. D:/kamion-archive i D:/kamion-backup nie znaleziono.

Library są chronione, w tym codex-kafle-poprawki-s25 (ochrona rmwt.ps1). Brak dostępnych cache Pythona i Unity Temp. Pozostałe obj dotyczą chronionych, aktywnych lub niescalonych zleceń do przeglądu z merge-skip.txt. Cache uv leży w profilu użytkownika poza repo, więc pominięto prune. Brak cli-try*.log powyżej 50 MB w badanych artefaktach.

Lider powinien najpierw sprawdzić git diff main...codex-game-triage126-s25 i porównać osierocone pliki z gałęzią. Największy potencjał na E daje decyzja o archiwizacji build12-s25 po odbiorze. Na C warto przejrzeć największe artefakty pod kątem retencji.

Rozmiary logiczne w bajtach przed porządkami, bez reparse points. Library wliczone w worktree. Pominięto chronione artefakty build11-s25, build12-s25, record, codex-redo-runner-s25 i codex-plac-magazynu-s25.

## 30 największych worktree i sierot

~~~
  203835876722  E:\kamion-wt\build12-s25
   67416577007  <repo>\.claude\worktrees\win-build
   59079456740  E:\kamion-wt\codex-kafle-komplet-s25
   41783053209  D:\kamion-wt\codex-kafle-poprawki-s25
   27148010786  D:\kamion-wt\codex-publikacja13-s25
   26394291124  C:\kamion-wt\codex-kafle-ogon-s25
   17671282780  E:\kamion-wt\codex-odbior-nowe-kafle-s25
   17610071335  E:\kamion-wt\codex-ktl-q13-player-s25
   13514791240  E:\kamion-wt\codex-grajewo-build-s25
   13182723510  E:\kamion-wt\codex-ktl-q16-zimny-start-s25
   11823904239  <repo>\.claude\worktrees\agent-a492e5af856a32ed3
   11464600980  D:\kamion-wt\codex-ktl-q15-ladowanie-s25
   11462648331  E:\kamion-wt\codex-ktl-q14-knyszyn-s25
   11281089181  D:\kamion-wt\codex-ktl-odbior-unity-s25
   10313738798  <repo>\.claude\worktrees\mistral-runnery-net-s25
   10201688213  D:\kamion-wt\codex-siatki-pomiar-s25
    9395793987  D:\kamion-wt\codex-ktl-q5-19-s25
    9251678422  C:\kamion-wt\codex-pomiar-bez-zdjec-s25
    8768774499  E:\kamion-wt\codex-ktl-q12-obraz-s25
    8484099738  <repo>\.claude\worktrees\agent-a1e9a7a0a869fb425
    8353264366  C:\kamion-wt\codex-ktl-profile-drog-s25
    8025496209  C:\kamion-wt\tile-podlaskie-062-099-s25
    7965309538  <repo>\.claude\worktrees\tile-podlaskie-090-138-s25
    7896502484  E:\kamion-wt\tile-podlaskie-089-153-s25
    7753422125  C:\kamion-wt\tile-podlaskie-088-151-s25
    7744861082  E:\kamion-wt\tile-podlaskie-091-136-s25
    7633204314  C:\kamion-wt\tile-podlaskie-062-099-r2-s25
    7385309905  <repo>\.claude\worktrees\tile-dk65-grajewo-22-s25
    7373052649  D:\kamion-wt\tile-podlaskie-067-106-r2-s25
    7331982281  D:\kamion-wt\tile-podlaskie-079-085-r2-s25
~~~

## 30 największych katalogów artifacts

~~~
   13501689189  <repo>\artifacts\codex-kafle-przebudowa12-s25
    4934759050  <repo>\artifacts\codex-dw669-publikacja-s25
    4586379175  <repo>\artifacts\codex-main-unity-s25
    3157478954  <repo>\artifacts\codex-przeglad-szerokosci3-s25
    2880471309  <repo>\artifacts\codex-siatki-integracja-s25
    2761734775  <repo>\artifacts\codex-main-unity4-s25
    2428900286  <repo>\artifacts\codex-bramy-dw669-s25
    2418450573  <repo>\artifacts\codex-main-unity2-s25
    2224296065  <repo>\artifacts\codex-petla-odbior3-s25
    1825286419  <repo>\artifacts\codex-limity-predkosci-s25
    1257366594  <repo>\artifacts\codex-odbior-nowe-kafle-s25
    1074990269  <repo>\artifacts\codex-tekstury-wspolne-s25
     978972491  <repo>\artifacts\tile-podlaskie-115-077-s25
     903916986  <repo>\artifacts\codex-ktl-q10-odbior-s25
     756773313  <repo>\artifacts\codex-ktl-q5-02-s25
     755179880  <repo>\artifacts\codex-dojazd-do-doku-s25
     723663019  <repo>\artifacts\codex-siatki-pomiar-s25
     646677935  <repo>\artifacts\tile-podlaskie-097-122-r2-s25
     494978893  <repo>\artifacts\tile-podlaskie-072-101-s25
     478764540  <repo>\artifacts\tile-podlaskie-086-136-s25
     366550408  <repo>\artifacts\codex-ktl-q4-05-s25
     354376194  <repo>\artifacts\lead-s25
     314141204  <repo>\artifacts\codex-grajewo-naprawa-s25
     233356927  <repo>\artifacts\codex-ktl-q15-ladowanie-s25
     214013621  <repo>\artifacts\codex-disk-cleanup73-s25
     208673016  <repo>\artifacts\codex-truck-merge-s25
     206379960  <repo>\artifacts\neon-paving-s24-out
     206299015  <repo>\artifacts\fields2-s24
     202977956  <repo>\artifacts\codex-odbior-g39-g41-s25
     198531550  <repo>\artifacts\neon-farfield-s24
~~~

## Wszystkie game/Library worktree

~~~
   48942055242  E:\kamion-wt\build12-s25\game\Library
   18830890837  <repo>\.claude\worktrees\win-build\game\Library
    2878327423  <repo>\.claude\worktrees\agent-a492e5af856a32ed3\game\Library
    1451405803  D:\kamion-wt\codex-kafle-poprawki-s25\game\Library
     580964730  <repo>\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library
~~~

## Niescalone gałęzie z końcowym exit= (231)

Według cli.status o nazwie gałęzi. Kod różny od zera wymaga sprawdzenia wyniku.

- codex-b092-s25 (exit=0)
- codex-b092fix-s25 (exit=0)
- codex-b103-s25 (exit=0)
- codex-b106-s25 (exit=0)
- codex-b113-s25 (exit=0)
- codex-b113fix-s25 (exit=0)
- codex-b116-s25 (exit=0)
- codex-b116fix-s25 (exit=0)
- codex-b131-s25 (exit=0)
- codex-b134-s25 (exit=0)
- codex-b135-s25 (exit=0)
- codex-b135fix-s25 (exit=0)
- codex-b136-s25 (exit=0)
- codex-b136fix-s25 (exit=0)
- codex-b137-s25 (exit=0)
- codex-b137fix-s25 (exit=0)
- codex-b138-s25 (exit=0)
- codex-b139-s25 (exit=0)
- codex-b141-s25 (exit=0)
- codex-b142-s25 (exit=0)
- codex-b144-s25 (exit=0)
- codex-b146-s25 (exit=0)
- codex-b147-s25 (exit=0)
- codex-b152-s25 (exit=0)
- codex-b153-s25 (exit=0)
- codex-b154-s25 (exit=0)
- codex-b155-s25 (exit=0)
- codex-b155fix-s25 (exit=0)
- codex-b156-s25 (exit=0)
- codex-b156fix-s25 (exit=0)
- codex-b157-s25 (exit=0)
- codex-b157fix-s25 (exit=0)
- codex-b158-s25 (exit=0)
- codex-b158fix-s25 (exit=0)
- codex-b162-s25 (exit=0)
- codex-b163-s25 (exit=0)
- codex-b165-s25 (exit=0)
- codex-b165fix-s25 (exit=0)
- codex-b167-s25 (exit=0)
- codex-b168-s25 (exit=0)
- codex-b169-s25 (exit=0)
- codex-b169fix-s25 (exit=0)
- codex-b170-s25 (exit=0)
- codex-b171-s25 (exit=0)
- codex-b171fix-s25 (exit=0)
- codex-b172-s25 (exit=0)
- codex-b173-s25 (exit=0)
- codex-b174-s25 (exit=0)
- codex-b175-s25 (exit=0)
- codex-b176-s25 (exit=0)
- codex-b177-s25 (exit=0)
- codex-b181-s25 (exit=0)
- codex-b186-s25 (exit=0)
- codex-b188-s25 (exit=0)
- codex-b189-s25 (exit=0)
- codex-b189fix-s25 (exit=0)
- codex-b190-s25 (exit=0)
- codex-b191-s25 (exit=0)
- codex-b192-s25 (exit=0)
- codex-b193-s25 (exit=0)
- codex-b194-s25 (exit=0)
- codex-b195-s25 (exit=0)
- codex-b195fix-s25 (exit=0)
- codex-b196-s25 (exit=0)
- codex-b197-s25 (exit=0)
- codex-b198-s25 (exit=0)
- codex-b199-s25 (exit=0)
- codex-b199fix-s25 (exit=0)
- codex-b200-s25 (exit=0)
- codex-b201-s25 (exit=0)
- codex-b206-s25 (exit=0)
- codex-b207-s25 (exit=0)
- codex-b208-s25 (exit=0)
- codex-b209-s25 (exit=0)
- codex-b210-s25 (exit=0)
- codex-b211-s25 (exit=0)
- codex-b212-s25 (exit=0)
- codex-b213-s25 (exit=0)
- codex-b229-s25 (exit=0)
- codex-b231-s25 (exit=0)
- codex-b234-s25 (exit=0)
- codex-b239-s25 (exit=0)
- codex-b240-s25 (exit=0)
- codex-b241-s25 (exit=0)
- codex-b243-s25 (exit=0)
- codex-b246-s25 (exit=0)
- codex-b247-s25 (exit=0)
- codex-b249-s25 (exit=0)
- codex-b250-s25 (exit=0)
- codex-b252-s25 (exit=0)
- codex-b254-s25 (exit=0)
- codex-b255-s25 (exit=0)
- codex-b256-s25 (exit=0)
- codex-b257-s25 (exit=0)
- codex-b258-s25 (exit=0)
- codex-b259-s25 (exit=0)
- codex-b260-s25 (exit=0)
- codex-b261-s25 (exit=0)
- codex-b262-s25 (exit=0)
- codex-b263-s25 (exit=0)
- codex-b264-s25 (exit=0)
- codex-b266-s25 (exit=0)
- codex-b267-s25 (exit=0)
- codex-b268-s25 (exit=0)
- codex-b269-s25 (exit=0)
- codex-b270-s25 (exit=0)
- codex-b271-s25 (exit=0)
- codex-b272-s25 (exit=0)
- codex-b455-s25 (exit=0)
- codex-b549-s25 (exit=0)
- codex-b551-s25 (exit=0)
- codex-b556-s25 (exit=0)
- codex-etap3-plan-s25 (exit=0)
- codex-g11-polskie-nazwy-s25 (exit=0)
- codex-g121-b9712-s25 (exit=0)
- codex-g50-b2609-s25 (exit=0)
- codex-g51-b2701-s25 (exit=0)
- codex-g51-b2702-s25 (exit=0)
- codex-g51-b2715-s25 (exit=0)
- codex-g54-b3001-s25 (exit=0)
- codex-g56-b3201-s25 (exit=0)
- codex-g56-b3207-s25 (exit=0)
- codex-g56-b3210-s25 (exit=0)
- codex-g56-b3214-s25 (exit=0)
- codex-g63-b3903-s25 (exit=0)
- codex-g63-b3907-s25 (exit=0)
- codex-g70-b4614-s25 (exit=0)
- codex-g71-b4703-s25 (exit=0)
- codex-g80-b5601-s25 (exit=0)
- codex-g91-b6703-s25 (exit=0)
- codex-game-triage126-s25 (exit=0)
- codex-grajewo-build-s25 (exit=0)
- codex-kafle-komplet-s25 (exit=130)
- codex-kafle-ogon-s25 (exit=0)
- codex-kafle-poprawki-s25 (exit=0)
- codex-ktl-eksport-001-s25 (exit=0)
- codex-ktl-eksport-002-s25 (exit=0)
- codex-ktl-eksport-004-s25 (exit=0)
- codex-ktl-eksport-007-s25 (exit=0)
- codex-ktl-eksport-008-s25 (exit=0)
- codex-ktl-eksport-010-s25 (exit=0)
- codex-ktl-eksport-012-s25 (exit=0)
- codex-ktl-eksport-014-s25 (exit=0)
- codex-ktl-eksport-016-s25 (exit=0)
- codex-ktl-eksport-018-s25 (exit=0)
- codex-ktl-eksport-020-s25 (exit=0)
- codex-ktl-eksport-027-s25 (exit=0)
- codex-ktl-eksport-030-s25 (exit=0)
- codex-ktl-eksport-031-s25 (exit=0)
- codex-ktl-eksport-032-s25 (exit=0)
- codex-ktl-eksport-033-s25 (exit=0)
- codex-ktl-eksport-034-s25 (exit=0)
- codex-ktl-eksport-035-s25 (exit=0)
- codex-ktl-eksport-036-s25 (exit=0)
- codex-ktl-eksport-037-s25 (exit=0)
- codex-ktl-eksport-038-s25 (exit=0)
- codex-ktl-eksport-039-s25 (exit=0)
- codex-ktl-eksport-040-s25 (exit=0)
- codex-ktl-eksport-042-s25 (exit=0)
- codex-ktl-luki-naprawa-s25 (exit=1)
- codex-ktl-odbior-unity-s25 (exit=0)
- codex-ktl-profile-drog-s25 (exit=0)
- codex-ktl-q11-las-szwy-s25 (exit=0)
- codex-ktl-q12-obraz-s25 (exit=0)
- codex-ktl-q13-player-s25 (exit=0)
- codex-ktl-q14-knyszyn-s25 (exit=0)
- codex-ktl-q15-ladowanie-s25 (exit=0)
- codex-ktl-q16-zimny-start-s25 (exit=0)
- codex-ktl-q5-19-s25 (exit=0)
- codex-odbior-kursow-s25 (exit=0)
- codex-odbior-nowe-kafle-s25 (exit=0)
- codex-oferty-przebudowa-s25 (exit=0)
- codex-petla-fix-01-s25 (exit=0)
- codex-place-odbioru-s25 (exit=0)
- codex-playmode-ktl-s25 (exit=0)
- codex-post12-integ-s25 (exit=0)
- codex-post12-integ2-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- codex-przeglad-galezi-s25 (exit=0)
- codex-publikacja13-s25 (exit=0)
- codex-rozwidlenia-znak-s25 (exit=0)
- codex-siatki-pomiar-s25 (exit=0)
- codex-siatki-wspolne-s25 (exit=0)
- codex-slepe-pasy-s25 (exit=0)
- codex-szerokosci-reszta-s25 (exit=0)
- codex-tykocin-obrys-s25 (exit=0)
- grok-przeglad-tekstury-s25 (exit=0)
- helium-budynki-na-jezdni-s25 (exit=0)
- helium-dzialki-szybkosc-s25 (exit=0)
- helium-kafle-obrazy-s25 (exit=0)
- helium-ktl-092-092-s25 (exit=0)
- helium-ktl-droga-teren-s25 (exit=0)
- helium-przyciecia-kod-s25 (exit=0)
- helium-publikacja-przeglad-s25 (exit=0)
- helium-starty-ofert-s25 (exit=0)
- helium-strzalki-pasow-s25 (exit=0)
- helium-tor-naczepy-s25 (exit=0)
- helium-znaki-miejsca-s25 (exit=0)
- helium-znaki-naprawa-s25 (exit=0)
- mistral-backlog-stan-s25 (exit=0)
- mistral-domy-na-drodze-s25 (exit=0)
- mistral-limity-tras-s25 (exit=0)
- mistral-place-odbioru-s25 (exit=0)
- mistral-review-integration2-s25 (exit=0)
- mistral-review-w20-vqa-s25 (exit=0)
- mistral-runnery-net-s25 (exit=0)
- mistral-start-kursu-przeglad-s25 (exit=0)
- mistral-szerokosc-poprawki-s25 (exit=0)
- mistral-szerokosc-poprawki2-s25 (exit=0)
- mistral-waskie-drogi-pomiar-s25 (exit=0)
- mistral-zatrzymania-obrazu-s25 (exit=0)
- mistral-zdjecia-kafli-a-s25 (exit=0)
- mistral-zdjecia-kafli-b-s25 (exit=0)
- mistral-zdjecia-kafli-c-s25 (exit=0)
- mistral-znaki-oferty-s25 (exit=3)
- mistral-znaki-poprawki-s25 (exit=0)
- opus-przeglad-dzialki-s25 (exit=3)
- tile-dk65-grajewo-22-s25 (exit=0)
- tile-dk65-grajewo-23-s25 (exit=3)
- tile-podlaskie-062-099-r2-s25 (exit=0)
- tile-podlaskie-062-099-s25 (exit=0)
- tile-podlaskie-063-107-r2-s25 (exit=0)
- tile-podlaskie-067-106-r2-s25 (exit=0)
- tile-podlaskie-069-118-s25 (exit=0)
- tile-podlaskie-079-085-r2-s25 (exit=0)
- tile-podlaskie-088-151-s25 (exit=0)
- tile-podlaskie-089-153-s25 (exit=0)
- tile-podlaskie-090-138-s25 (exit=0)
- tile-podlaskie-091-136-s25 (exit=0)
- tile-podlaskie-104-151-r2-s25 (exit=0)
