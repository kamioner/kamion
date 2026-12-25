# Porządki na dyskach • 2026-12-25T01:27

GB dziesiętne. Zmiana wolnego miejsca uwzględnia równoległą pracę innych procesów.

| Dysk | Przed | Po | Zmiana |
|---|---:|---:|---:|
| C | 53.362799 | 53.353525 | -0.009273 |
| D | 54.732919 | 56.805458 | +2.072539 |
| E | 72.480944 | 72.480334 | -0.000610 |

## Wykonane działania
- Usunięto 2056324648 B plików cache według rozmiarów logicznych. W game/Library zakończonego codex-kafle-poprawki-s25 pozostawiono PackageCache z 13 031 plikami .meta. Produkty pozostają do odbioru.
- Usunięte katalogi .pytest_cache w zakończonych zleceniach — codex-kafle-ogon-s25, codex-podlasie-produkty90-s25, codex-odbior-nowe-kafle-s25, codex-kafle-poprawki-s25.
- uv cache prune nie znalazł zbędnych wpisów. W badanych artefaktach brak cli-try*.log powyżej 50 MB.
- Usunięto 0 worktree i 0 gałęzi. Wśród 117 zarejestrowanych worktree poza głównym brak zakończonych ze scaloną gałęzią. git worktree prune -n -v bez wyników.
- Poza rejestrem na C pozostały chroniony tile-bialystok-dojlidy-gorne-s25 i niescalony codex-game-triage126-s25 (exit=0). Na D i E brak sierot. D:/kamion-archive i D:/kamion-backup nie istnieją.
- Bez zmian gry, uruchamiania Unity, wizualnego QA i testów GIS.

## Decyzja lidera
Po odbiorze wyników warto przejrzeć największe niescalone worktree i zdecydować o archiwizacji prywatnych produktów. Zachować ochronę buildów i kafli do wyraźnej decyzji.

## Niescalone gałęzie z wynikiem w badanych katalogach

- codex-disk-cleanup114-s25 (exit=0)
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
- codex-petla-fix-01-s25 (exit=0)
- codex-podlasie-produkty90-s25 (exit=0)
- codex-post12-integ3-s25 (exit=0)
- codex-post12-integ4-s25 (exit=0)
- codex-publikacja13-s25 (exit=0)
- codex-siatki-pomiar-s25 (exit=0)
- codex-siatki-wspolne-s25 (exit=0)
- codex-slepe-pasy-s25 (exit=0)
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
- tile-bialystok-dojlidy-gorne-s25 (exit=0)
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

## Pomiary przed sprzątaniem
Rozmiary logiczne w GB bez dowiązań. Library zawiera się w rozmiarze worktree. Pominięto chronione artefakty build11-s25, build12-s25, record, codex-redo-runner-s25 i codex-plac-magazynu-s25.

### Worktree i katalogi poza rejestrem (do 30 największych)

- 203.8359 GB — E: build12-s25
- 67.4166 GB — C: win-build
- 59.0795 GB — E: codex-kafle-komplet-s25
- 43.8394 GB — D: codex-kafle-poprawki-s25
- 27.1480 GB — D: codex-publikacja13-s25
- 26.3943 GB — C: codex-kafle-ogon-s25
- 17.6713 GB — E: codex-odbior-nowe-kafle-s25
- 17.6101 GB — E: codex-ktl-q13-player-s25
- 13.5148 GB — E: codex-grajewo-build-s25
- 13.1827 GB — E: codex-ktl-q16-zimny-start-s25
- 11.8239 GB — C: agent-a492e5af856a32ed3
- 11.4646 GB — D: codex-ktl-q15-ladowanie-s25
- 11.4626 GB — E: codex-ktl-q14-knyszyn-s25
- 11.2811 GB — D: codex-ktl-odbior-unity-s25
- 10.3137 GB — C: mistral-runnery-net-s25
- 10.2017 GB — D: codex-siatki-pomiar-s25
- 9.3958 GB — D: codex-ktl-q5-19-s25
- 8.8991 GB — C: codex-pomiar-bez-zdjec-s25
- 8.7688 GB — E: codex-ktl-q12-obraz-s25
- 8.4841 GB — C: agent-a1e9a7a0a869fb425
- 8.3533 GB — C: codex-ktl-profile-drog-s25
- 8.0255 GB — C: tile-podlaskie-062-099-s25
- 7.9653 GB — C: tile-podlaskie-090-138-s25
- 7.8965 GB — E: tile-podlaskie-089-153-s25
- 7.7534 GB — C: tile-podlaskie-088-151-s25
- 7.7449 GB — E: tile-podlaskie-091-136-s25
- 7.6332 GB — C: tile-podlaskie-062-099-r2-s25
- 7.3853 GB — C: tile-dk65-grajewo-22-s25
- 7.3731 GB — D: tile-podlaskie-067-106-r2-s25
- 7.3320 GB — D: tile-podlaskie-079-085-r2-s25

### Artefakty (do 30 największych)

- 13.5017 GB — C: codex-kafle-przebudowa12-s25
- 4.9348 GB — C: codex-dw669-publikacja-s25
- 4.5864 GB — C: codex-main-unity-s25
- 3.1575 GB — C: codex-przeglad-szerokosci3-s25
- 2.8805 GB — C: codex-siatki-integracja-s25
- 2.7617 GB — C: codex-main-unity4-s25
- 2.4289 GB — C: codex-bramy-dw669-s25
- 2.4185 GB — C: codex-main-unity2-s25
- 2.2243 GB — C: codex-petla-odbior3-s25
- 1.8253 GB — C: codex-limity-predkosci-s25
- 1.2574 GB — C: codex-odbior-nowe-kafle-s25
- 1.0750 GB — C: codex-tekstury-wspolne-s25
- 0.9790 GB — C: tile-podlaskie-115-077-s25
- 0.9039 GB — C: codex-ktl-q10-odbior-s25
- 0.7568 GB — C: codex-ktl-q5-02-s25
- 0.7552 GB — C: codex-dojazd-do-doku-s25
- 0.7237 GB — C: codex-siatki-pomiar-s25
- 0.6467 GB — C: tile-podlaskie-097-122-r2-s25
- 0.4950 GB — C: tile-podlaskie-072-101-s25
- 0.4788 GB — C: tile-podlaskie-086-136-s25
- 0.3666 GB — C: codex-ktl-q4-05-s25
- 0.3544 GB — C: lead-s25
- 0.3141 GB — C: codex-grajewo-naprawa-s25
- 0.2334 GB — C: codex-ktl-q15-ladowanie-s25
- 0.2140 GB — C: codex-disk-cleanup73-s25
- 0.2087 GB — C: codex-truck-merge-s25
- 0.2064 GB — C: neon-paving-s24-out
- 0.2063 GB — C: fields2-s24
- 0.2030 GB — C: codex-odbior-g39-g41-s25
- 0.1985 GB — C: neon-farfield-s24

### Library (do 30 największych)

- 48.9421 GB — E: build12-s25
- 18.8309 GB — C: win-build
- 3.5077 GB — D: codex-kafle-poprawki-s25
- 2.8783 GB — C: agent-a492e5af856a32ed3
- 0.5810 GB — C: agent-a1e9a7a0a869fb425
