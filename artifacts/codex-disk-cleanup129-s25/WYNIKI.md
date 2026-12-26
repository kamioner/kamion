# Porządki 129 · 2026-12-26 06:40:00

**Usunięto 0 B.** Zmiany obejmują równoległe zadania. Na C powstała kopia 86 064 462 B. GB = 10⁹ B.

| Dysk | Przed | Po | Zmiana GB |
|---|---:|---:|---:|
| C | 43.2266 | 43.0534 | -0.1732 |
| D | 36.2855 | 33.4683 | -2.8172 |
| E | 49.1566 | 51.2432 | +2.0866 |

## Wynik i decyzje lidera

- D jest najpilniejszy. Sprawdzić wynik codex-publikacja13-s25 (27,148 GB) i codex-ktl-q15-ladowanie-s25 (11,465 GB) przed scaleniem. Chroniony codex-odbior-13-s25 zajmuje 62,884 GB. D:/kamion-archive i D:/kamion-backup nie znaleziono.
- Brak zarejestrowanych zakończonych i scalonych kandydatów do rmwt.ps1. W czasie pomiaru z rejestru zniknęły dwa wpisy prunable na E (produkty96 i cleanup128). Nie usuwano gałęzi. Git worktree prune -nv bez wpisów.
- Osierocony E:/kamion-wt/codex-disk-cleanup128-s25 ma 1 433 891 035 B, 27 055 plików, exit=0, merge-base --is-ancestor względem main zwrócił 0. Porównano z Git i LFS. 160 dodatkowych plików wraz z .meta zabezpieczono w kopia128.zip obok centralnego raportu i zweryfikowano SHA-256. Automatyczna kontrola odrzuciła usunięcie rekurencyjne (blocked by policy). Po rozwiązaniu blokady ponownie sprawdzić status i kolejki przed usunięciem pozostałości i aliasu.
- Na C pozostawiono osierocony codex-game-triage126-s25 (niescalony commit 50264e17dd) i chroniony tile-bialystok-dojlidy-gorne-s25. Sprawdzono queue.txt, research-pending.txt i /tmp/p. Brak /tmp/p2.
- Niepuste bezpośrednie game/Library zakończonych zadań są chronione. Pozostawiono zagnieżdżone projekty w artifacts jako dowody. Brak kwalifikujących się cache Python, Temp i obj w zakończonych worktree. Brak cli-try*.log powyżej 50 MB. Cache uv w profilu użytkownika poza repo pozostawiono zgodnie z zakazem czyszczenia profilu.
- Na C rozważyć archiwizację artifacts/codex-kafle-przebudowa12-s25 po odbiorze. Na E zachować build12 i prywatne kafle. Bez zmian gry, Unity, QA i testów GIS.

Rozmiary logiczne w trakcie skanowania bez punktów ponownej analizy. Aliasy uwzględniono na fizycznych dyskach. Library zawiera się w rozmiarze worktree. Brak błędów odczytu podczas skanu.

## 30 największych worktree i pozostałości

| Katalog | GB |
|---|---:|
| `E:\kamion-wt\build12-s25` | 203.835877 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build` | 67.416577 |
| `D:\kamion-wt\codex-odbior-13-s25` | 62.883948 |
| `E:\kamion-wt\codex-kafle-komplet-s25` | 59.079457 |
| `D:\kamion-wt\codex-publikacja13-s25` | 27.148011 |
| `C:\kamion-wt\codex-kafle-ogon-s25` | 26.394291 |
| `E:\kamion-wt\codex-ktl-q13-player-s25` | 17.610071 |
| `E:\kamion-wt\codex-szybszy-generator-s25` | 16.498715 |
| `E:\kamion-wt\codex-grajewo-build-s25` | 13.514791 |
| `E:\kamion-wt\codex-ktl-q16-zimny-start-s25` | 13.182724 |
| `D:\kamion-wt\codex-kafle-poprawki-s25` | 11.892856 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3` | 11.823904 |
| `D:\kamion-wt\codex-ktl-q15-ladowanie-s25` | 11.464601 |
| `E:\kamion-wt\codex-ktl-q14-knyszyn-s25` | 11.462648 |
| `D:\kamion-wt\codex-ktl-odbior-unity-s25` | 11.281089 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25` | 10.313739 |
| `D:\kamion-wt\codex-siatki-pomiar-s25` | 10.201688 |
| `D:\kamion-wt\codex-ktl-q5-19-s25` | 9.395794 |
| `E:\kamion-wt\codex-ktl-q12-obraz-s25` | 8.768774 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425` | 8.484100 |
| `C:\kamion-wt\codex-ktl-profile-drog-s25` | 8.353264 |
| `C:\kamion-wt\tile-podlaskie-062-099-s25` | 8.025496 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25` | 7.965310 |
| `E:\kamion-wt\tile-podlaskie-089-153-s25` | 7.896502 |
| `C:\kamion-wt\tile-podlaskie-088-151-s25` | 7.753422 |
| `E:\kamion-wt\tile-podlaskie-091-136-s25` | 7.744861 |
| `C:\kamion-wt\tile-podlaskie-062-099-r2-s25` | 7.633204 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25` | 7.385310 |
| `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` | 7.373053 |
| `D:\kamion-wt\tile-podlaskie-079-085-r2-s25` | 7.331982 |

## D · do 30 największych

| Katalog | GB |
|---|---:|
| `D:\kamion-wt\codex-odbior-13-s25` | 62.883948 |
| `D:\kamion-wt\codex-publikacja13-s25` | 27.148011 |
| `D:\kamion-wt\codex-kafle-poprawki-s25` | 11.892856 |
| `D:\kamion-wt\codex-ktl-q15-ladowanie-s25` | 11.464601 |
| `D:\kamion-wt\codex-ktl-odbior-unity-s25` | 11.281089 |
| `D:\kamion-wt\codex-siatki-pomiar-s25` | 10.201688 |
| `D:\kamion-wt\codex-ktl-q5-19-s25` | 9.395794 |
| `D:\kamion-wt\tile-podlaskie-067-106-r2-s25` | 7.373053 |
| `D:\kamion-wt\tile-podlaskie-079-085-r2-s25` | 7.331982 |
| `D:\kamion-wt\tile-podlaskie-063-107-r2-s25` | 7.176157 |
| `D:\kamion-wt\codex-ktl-eksport-001-s25` | 6.129625 |
| `D:\kamion-wt\codex-g91-b6703-s25` | 6.077845 |
| `D:\kamion-wt\codex-g56-b3201-s25` | 5.815082 |
| `D:\kamion-wt\codex-post12-integ4-s25` | 4.754038 |
| `D:\kamion-wt\codex-post12-integ3-s25` | 4.746100 |
| `D:\kamion-wt\studio-pierwsza-godzina` | 2.109284 |
| `D:\kamion-wt\studio-interfejs` | 2.102183 |
| `D:\kamion-wt\studio-rezyser` | 2.074619 |

## C · do 30 największych

| Katalog | GB |
|---|---:|
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build` | 67.416577 |
| `C:\kamion-wt\codex-kafle-ogon-s25` | 26.394291 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3` | 11.823904 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-runnery-net-s25` | 10.313739 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425` | 8.484100 |
| `C:\kamion-wt\codex-ktl-profile-drog-s25` | 8.353264 |
| `C:\kamion-wt\tile-podlaskie-062-099-s25` | 8.025496 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-podlaskie-090-138-s25` | 7.965310 |
| `C:\kamion-wt\tile-podlaskie-088-151-s25` | 7.753422 |
| `C:\kamion-wt\tile-podlaskie-062-099-r2-s25` | 7.633204 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-22-s25` | 7.385310 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\tile-dk65-grajewo-23-s25` | 6.894483 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-waskie-drogi-pomiar-s25` | 6.802020 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-domy-na-drodze-s25` | 6.765897 |
| `C:\kamion-wt\codex-petla-fix-01-s25` | 6.736592 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-place-odbioru-s25` | 6.343106 |
| `C:\kamion-wt\codex-integ-kursy-s25` | 6.319318 |
| `C:\kamion-wt\codex-ktl-q11-las-szwy-s25` | 6.317332 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-starty-ofert-s25` | 6.316810 |
| `C:\kamion-wt\codex-integ-szerokosci-s25` | 6.314331 |
| `C:\kamion-wt\codex-integ-generator-s25` | 6.306243 |
| `C:\kamion-wt\codex-fala-s26` | 6.305045 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-droga-teren-s25` | 6.304151 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-limity-tras-s25` | 6.303298 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-strzalki-pasow-s25` | 6.302650 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-miejsca-s25` | 6.301089 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-zatrzymania-obrazu-s25` | 6.300981 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\mistral-start-kursu-przeglad-s25` | 6.300909 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-ktl-092-092-s25` | 6.300539 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\helium-znaki-naprawa-s25` | 6.299322 |

## E · do 30 największych

| Katalog | GB |
|---|---:|
| `E:\kamion-wt\build12-s25` | 203.835877 |
| `E:\kamion-wt\codex-kafle-komplet-s25` | 59.079457 |
| `E:\kamion-wt\codex-ktl-q13-player-s25` | 17.610071 |
| `E:\kamion-wt\codex-szybszy-generator-s25` | 16.498715 |
| `E:\kamion-wt\codex-grajewo-build-s25` | 13.514791 |
| `E:\kamion-wt\codex-ktl-q16-zimny-start-s25` | 13.182724 |
| `E:\kamion-wt\codex-ktl-q14-knyszyn-s25` | 11.462648 |
| `E:\kamion-wt\codex-ktl-q12-obraz-s25` | 8.768774 |
| `E:\kamion-wt\tile-podlaskie-089-153-s25` | 7.896502 |
| `E:\kamion-wt\tile-podlaskie-091-136-s25` | 7.744861 |
| `E:\kamion-wt\codex-siatki-wspolne-s25` | 6.314508 |
| `E:\kamion-wt\codex-podlasie-produkty97-s25` | 6.307990 |
| `E:\kamion-wt\codex-disk-cleanup129-s25` | 6.307985 |
| `E:\kamion-wt\codex-zywy-zaklad-s25` | 6.307900 |
| `E:\kamion-wt\codex-slepe-pasy-s25` | 6.307423 |
| `E:\kamion-wt\codex-brama-magazynu-s25` | 6.305907 |
| `E:\kamion-wt\codex-ktl-luki-naprawa-s25` | 6.280340 |
| `E:\kamion-wt\codex-ktl-eksport-027-s25` | 6.225421 |
| `E:\kamion-wt\codex-g71-b4703-s25` | 5.991704 |
| `E:\kamion-wt\codex-g11-polskie-nazwy-s25` | 4.949317 |
| `E:\kamion-wt\grok-odczyt` | 2.015780 |
| `E:\kamion-wt\codex-disk-cleanup128-s25` | 1.433891 |

## 30 największych katalogów artifacts

| Katalog | GB |
|---|---:|
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-kafle-przebudowa12-s25` | 13.501689 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-integ-gra-s25` | 7.104411 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\fala-s26` | 6.041233 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dw669-publikacja-s25` | 4.934759 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity-s25` | 4.586379 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-przeglad-szerokosci3-s25` | 3.157479 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity5-s25` | 3.097675 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-integracja-s25` | 2.880471 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\studio` | 2.790000 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity4-s25` | 2.761735 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-bramy-dw669-s25` | 2.428900 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-main-unity2-s25` | 2.418451 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\build13-s26` | 2.392516 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-petla-odbior3-s25` | 2.224296 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-limity-predkosci-s25` | 1.825286 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-nowe-kafle-s25` | 1.257367 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-tekstury-wspolne-s25` | 1.074990 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-115-077-s25` | 0.978972 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q10-odbior-s25` | 0.903917 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q5-02-s25` | 0.756773 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-dojazd-do-doku-s25` | 0.755180 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-siatki-pomiar-s25` | 0.723663 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-097-122-r2-s25` | 0.646678 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-pomiar-bez-zdjec-s25` | 0.614856 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-072-101-s25` | 0.494979 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\tile-podlaskie-086-136-s25` | 0.478765 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-q4-05-s25` | 0.366550 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\lead-s25` | 0.354394 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-grajewo-naprawa-s25` | 0.314141 |
| `C:\Users\matma\Documents\Claude\kamion\artifacts\codex-odbior-13-s25` | 0.240928 |

## Niepuste game/Library

| Katalog | GB |
|---|---:|
| `E:\kamion-wt\build12-s25\game\Library` | 48.942055 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\win-build\game\Library` | 18.830891 |
| `D:\kamion-wt\codex-odbior-13-s25\game\Library` | 5.783717 |
| `E:\kamion-wt\codex-kafle-komplet-s25\artifacts\q\game\Library` | 3.004969 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a492e5af856a32ed3\game\Library` | 2.878327 |
| `C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\agent-a1e9a7a0a869fb425\game\Library` | 0.580965 |
| `D:\kamion-wt\codex-kafle-poprawki-s25\game\Library` | 0.006883 |
| `D:\kamion-wt\codex-ktl-q15-ladowanie-s25\artifacts\iso\game\Library` | 0.006883 |
| `D:\kamion-wt\codex-publikacja13-s25\artifacts\q\game\Library` | 0.006883 |
| `E:\kamion-wt\codex-ktl-q14-knyszyn-s25\artifacts\iso\game\Library` | 0.006883 |
| `E:\kamion-wt\codex-ktl-q16-zimny-start-s25\artifacts\iso\game\Library` | 0.006883 |
| `C:\kamion-wt\codex-kafle-ogon-s25\artifacts\q\game\Library` | 0.006883 |
| `C:\kamion-wt\codex-ktl-profile-drog-s25\artifacts\iso\game\Library` | 0.006883 |

## Niescalone gałęzie lokalne z zakończonym statusem (232)

Git branch --no-merged main i ostatni wpis cli.status o nazwie gałęzi. Kod wyjścia nie potwierdza odbioru.

- `codex-b092-s25` (exit=0)
- `codex-b092fix-s25` (exit=0)
- `codex-b103-s25` (exit=0)
- `codex-b106-s25` (exit=0)
- `codex-b113-s25` (exit=0)
- `codex-b113fix-s25` (exit=0)
- `codex-b116-s25` (exit=0)
- `codex-b116fix-s25` (exit=0)
- `codex-b131-s25` (exit=0)
- `codex-b134-s25` (exit=0)
- `codex-b135-s25` (exit=0)
- `codex-b135fix-s25` (exit=0)
- `codex-b136-s25` (exit=0)
- `codex-b136fix-s25` (exit=0)
- `codex-b137-s25` (exit=0)
- `codex-b137fix-s25` (exit=0)
- `codex-b138-s25` (exit=0)
- `codex-b139-s25` (exit=0)
- `codex-b141-s25` (exit=0)
- `codex-b142-s25` (exit=0)
- `codex-b144-s25` (exit=0)
- `codex-b146-s25` (exit=0)
- `codex-b147-s25` (exit=0)
- `codex-b152-s25` (exit=0)
- `codex-b153-s25` (exit=0)
- `codex-b154-s25` (exit=0)
- `codex-b155-s25` (exit=0)
- `codex-b155fix-s25` (exit=0)
- `codex-b156-s25` (exit=0)
- `codex-b156fix-s25` (exit=0)
- `codex-b157-s25` (exit=0)
- `codex-b157fix-s25` (exit=0)
- `codex-b158-s25` (exit=0)
- `codex-b158fix-s25` (exit=0)
- `codex-b162-s25` (exit=0)
- `codex-b163-s25` (exit=0)
- `codex-b165-s25` (exit=0)
- `codex-b165fix-s25` (exit=0)
- `codex-b167-s25` (exit=0)
- `codex-b168-s25` (exit=0)
- `codex-b169-s25` (exit=0)
- `codex-b169fix-s25` (exit=0)
- `codex-b170-s25` (exit=0)
- `codex-b171-s25` (exit=0)
- `codex-b171fix-s25` (exit=0)
- `codex-b172-s25` (exit=0)
- `codex-b173-s25` (exit=0)
- `codex-b174-s25` (exit=0)
- `codex-b175-s25` (exit=0)
- `codex-b176-s25` (exit=0)
- `codex-b177-s25` (exit=0)
- `codex-b181-s25` (exit=0)
- `codex-b186-s25` (exit=0)
- `codex-b188-s25` (exit=0)
- `codex-b189-s25` (exit=0)
- `codex-b189fix-s25` (exit=0)
- `codex-b190-s25` (exit=0)
- `codex-b191-s25` (exit=0)
- `codex-b192-s25` (exit=0)
- `codex-b193-s25` (exit=0)
- `codex-b194-s25` (exit=0)
- `codex-b195-s25` (exit=0)
- `codex-b195fix-s25` (exit=0)
- `codex-b196-s25` (exit=0)
- `codex-b197-s25` (exit=0)
- `codex-b198-s25` (exit=0)
- `codex-b199-s25` (exit=0)
- `codex-b199fix-s25` (exit=0)
- `codex-b200-s25` (exit=0)
- `codex-b201-s25` (exit=0)
- `codex-b206-s25` (exit=0)
- `codex-b207-s25` (exit=0)
- `codex-b208-s25` (exit=0)
- `codex-b209-s25` (exit=0)
- `codex-b210-s25` (exit=0)
- `codex-b211-s25` (exit=0)
- `codex-b212-s25` (exit=0)
- `codex-b213-s25` (exit=0)
- `codex-b229-s25` (exit=0)
- `codex-b231-s25` (exit=0)
- `codex-b234-s25` (exit=0)
- `codex-b239-s25` (exit=0)
- `codex-b240-s25` (exit=0)
- `codex-b241-s25` (exit=0)
- `codex-b243-s25` (exit=0)
- `codex-b246-s25` (exit=0)
- `codex-b247-s25` (exit=0)
- `codex-b249-s25` (exit=0)
- `codex-b250-s25` (exit=0)
- `codex-b252-s25` (exit=0)
- `codex-b254-s25` (exit=0)
- `codex-b255-s25` (exit=0)
- `codex-b256-s25` (exit=0)
- `codex-b257-s25` (exit=0)
- `codex-b258-s25` (exit=0)
- `codex-b259-s25` (exit=0)
- `codex-b260-s25` (exit=0)
- `codex-b261-s25` (exit=0)
- `codex-b262-s25` (exit=0)
- `codex-b263-s25` (exit=0)
- `codex-b264-s25` (exit=0)
- `codex-b266-s25` (exit=0)
- `codex-b267-s25` (exit=0)
- `codex-b268-s25` (exit=0)
- `codex-b269-s25` (exit=0)
- `codex-b270-s25` (exit=0)
- `codex-b271-s25` (exit=0)
- `codex-b272-s25` (exit=0)
- `codex-b455-s25` (exit=0)
- `codex-b549-s25` (exit=0)
- `codex-b551-s25` (exit=0)
- `codex-b556-s25` (exit=0)
- `codex-etap3-plan-s25` (exit=0)
- `codex-g11-polskie-nazwy-s25` (exit=0)
- `codex-g121-b9712-s25` (exit=0)
- `codex-g50-b2609-s25` (exit=0)
- `codex-g51-b2701-s25` (exit=0)
- `codex-g51-b2702-s25` (exit=0)
- `codex-g51-b2715-s25` (exit=0)
- `codex-g54-b3001-s25` (exit=0)
- `codex-g56-b3201-s25` (exit=0)
- `codex-g56-b3207-s25` (exit=0)
- `codex-g56-b3210-s25` (exit=0)
- `codex-g56-b3214-s25` (exit=0)
- `codex-g63-b3903-s25` (exit=0)
- `codex-g63-b3907-s25` (exit=0)
- `codex-g70-b4614-s25` (exit=0)
- `codex-g71-b4703-s25` (exit=0)
- `codex-g80-b5601-s25` (exit=0)
- `codex-g91-b6703-s25` (exit=0)
- `codex-game-triage126-s25` (exit=0)
- `codex-grajewo-build-s25` (exit=0)
- `codex-kafle-ogon-s25` (exit=0)
- `codex-kafle-poprawki-s25` (exit=0)
- `codex-ktl-eksport-001-s25` (exit=0)
- `codex-ktl-eksport-002-s25` (exit=0)
- `codex-ktl-eksport-004-s25` (exit=0)
- `codex-ktl-eksport-007-s25` (exit=0)
- `codex-ktl-eksport-008-s25` (exit=0)
- `codex-ktl-eksport-010-s25` (exit=0)
- `codex-ktl-eksport-012-s25` (exit=0)
- `codex-ktl-eksport-014-s25` (exit=0)
- `codex-ktl-eksport-016-s25` (exit=0)
- `codex-ktl-eksport-018-s25` (exit=0)
- `codex-ktl-eksport-020-s25` (exit=0)
- `codex-ktl-eksport-027-s25` (exit=0)
- `codex-ktl-eksport-030-s25` (exit=0)
- `codex-ktl-eksport-031-s25` (exit=0)
- `codex-ktl-eksport-032-s25` (exit=0)
- `codex-ktl-eksport-033-s25` (exit=0)
- `codex-ktl-eksport-034-s25` (exit=0)
- `codex-ktl-eksport-035-s25` (exit=0)
- `codex-ktl-eksport-036-s25` (exit=0)
- `codex-ktl-eksport-037-s25` (exit=0)
- `codex-ktl-eksport-038-s25` (exit=0)
- `codex-ktl-eksport-039-s25` (exit=0)
- `codex-ktl-eksport-040-s25` (exit=0)
- `codex-ktl-eksport-042-s25` (exit=0)
- `codex-ktl-odbior-unity-s25` (exit=0)
- `codex-ktl-profile-drog-s25` (exit=0)
- `codex-ktl-q11-las-szwy-s25` (exit=0)
- `codex-ktl-q12-obraz-s25` (exit=0)
- `codex-ktl-q13-player-s25` (exit=0)
- `codex-ktl-q14-knyszyn-s25` (exit=0)
- `codex-ktl-q15-ladowanie-s25` (exit=0)
- `codex-ktl-q16-zimny-start-s25` (exit=0)
- `codex-ktl-q5-19-s25` (exit=0)
- `codex-odbior-kursow-s25` (exit=0)
- `codex-odbior-nowe-kafle-s25` (exit=0)
- `codex-oferty-przebudowa-s25` (exit=0)
- `codex-petla-fix-01-s25` (exit=0)
- `codex-place-odbioru-s25` (exit=0)
- `codex-playmode-ktl-s25` (exit=0)
- `codex-podlasie-produkty97-s25` (exit=0)
- `codex-post12-integ-s25` (exit=0)
- `codex-post12-integ2-s25` (exit=0)
- `codex-post12-integ3-s25` (exit=0)
- `codex-post12-integ4-s25` (exit=0)
- `codex-przeglad-galezi-s25` (exit=0)
- `codex-publikacja13-s25` (exit=0)
- `codex-rozwidlenia-znak-s25` (exit=0)
- `codex-siatki-pomiar-s25` (exit=0)
- `codex-siatki-wspolne-s25` (exit=0)
- `codex-slepe-pasy-s25` (exit=0)
- `codex-szerokosci-reszta-s25` (exit=0)
- `codex-tykocin-obrys-s25` (exit=0)
- `grok-przeglad-tekstury-s25` (exit=0)
- `helium-budynki-na-jezdni-s25` (exit=0)
- `helium-dzialki-szybkosc-s25` (exit=0)
- `helium-kafle-obrazy-s25` (exit=0)
- `helium-ktl-092-092-s25` (exit=0)
- `helium-ktl-droga-teren-s25` (exit=0)
- `helium-przyciecia-kod-s25` (exit=0)
- `helium-publikacja-przeglad-s25` (exit=0)
- `helium-starty-ofert-s25` (exit=0)
- `helium-strzalki-pasow-s25` (exit=0)
- `helium-tor-naczepy-s25` (exit=0)
- `helium-znaki-miejsca-s25` (exit=0)
- `helium-znaki-naprawa-s25` (exit=0)
- `mistral-backlog-stan-s25` (exit=0)
- `mistral-domy-na-drodze-s25` (exit=0)
- `mistral-limity-tras-s25` (exit=0)
- `mistral-place-odbioru-s25` (exit=0)
- `mistral-review-integration2-s25` (exit=0)
- `mistral-review-w20-vqa-s25` (exit=0)
- `mistral-runnery-net-s25` (exit=0)
- `mistral-start-kursu-przeglad-s25` (exit=0)
- `mistral-szerokosc-poprawki-s25` (exit=0)
- `mistral-szerokosc-poprawki2-s25` (exit=0)
- `mistral-waskie-drogi-pomiar-s25` (exit=0)
- `mistral-zatrzymania-obrazu-s25` (exit=0)
- `mistral-zdjecia-kafli-a-s25` (exit=0)
- `mistral-zdjecia-kafli-b-s25` (exit=0)
- `mistral-zdjecia-kafli-c-s25` (exit=0)
- `mistral-znaki-poprawki-s25` (exit=0)
- `tile-dk65-grajewo-22-s25` (exit=0)
- `tile-podlaskie-062-099-r2-s25` (exit=0)
- `tile-podlaskie-062-099-s25` (exit=0)
- `tile-podlaskie-063-107-r2-s25` (exit=0)
- `tile-podlaskie-067-106-r2-s25` (exit=0)
- `tile-podlaskie-069-118-s25` (exit=0)
- `tile-podlaskie-079-085-r2-s25` (exit=0)
- `tile-podlaskie-088-151-s25` (exit=0)
- `tile-podlaskie-089-153-s25` (exit=0)
- `tile-podlaskie-090-138-s25` (exit=0)
- `tile-podlaskie-091-136-s25` (exit=0)
- `tile-podlaskie-104-151-r2-s25` (exit=0)
- `codex-ktl-luki-naprawa-s25` (exit=1)
- `codex-kafle-komplet-s25` (exit=130)
- `mistral-znaki-oferty-s25` (exit=3)
- `opus-przeglad-dzialki-s25` (exit=3)
- `tile-dk65-grajewo-23-s25` (exit=3)
