# Porządki 24.12.2026 — disk-guard 97

Odzyskano 0 B. Nie usunięto żadnego worktree, gałęzi ani katalogu. Zmiany netto obejmują równoległą pracę. GB = 10⁹ B.

| Dysk | Przed GB | Po GB | Zmiana GB |
|---|---:|---:|---:|
| C | 73,396 | 79,765 | +6,369 |
| D | 54,735 | 54,735 | 0,000 |
| E | 77,502 | 78,975 | +1,473 |

## Decyzje i ograniczenia

- Po kontroli przekazania lidera, kolejek, list tymczasowych (p2 brak), statusów i scalenia brak dostępnych kandydatów do rmwt. cleanup96 i podlasie-produkty71 zniknęły z rejestru podczas kontroli. git worktree prune -n -v bez wyników.
- Poza rejestrem pozostają chroniony tile-bialystok-dojlidy-gorne-s25 oraz codex-game-triage126-s25 (exit=0, niescalony). D:/kamion-archive i D:/kamion-backup nie istnieją.
- Wszystkie niepuste Library są chronione lub aktywne. W sprawdzonych zakończonych katalogach poza ochroną nie znaleziono game/Temp ani game/obj. uv cache prune bez zbędnych wpisów. Automatyczna kontrola zablokowała kasowanie .pytest_cache w codex-kafle-ogon-s25 i codex-podlasie-produkty72-s25 (po 7158 B). Nie wykonano pełnego przeglądu zagnieżdżonych __pycache__. W artifacts/*/cli-try*.log brak plików ponad 50 MB. Głębszych logów nie zweryfikowano. Bez ZIP.
- Lider może sprawdzić wynik codex-publikacja13-s25 przed scaleniem i potwierdzić stan codex-kafle-poprawki-s25 na D (started, 43,84 GB). Zachować prywatne produkty. Następna kontrola przez git worktree list --porcelain.
- Bez Unity, visual-qa i testów GIS. Zgodnie z poleceniem commit obejmuje tylko raport.

## Pomiar katalogów

Rozmiary logiczne w GB bez dowiązań, z fizycznymi celami na C, D i E. Pomiar w trakcie pracy innych zleceń może pomijać niedostępne pliki. Library wliczono do worktree.

### Worktree

| Dysk | Katalog | GB |
|---|---|---:|
| E | build12-s25 | 203,836 |
| C | win-build | 67,417 |
| E | codex-kafle-komplet-s25 | 47,599 |
| D | codex-kafle-poprawki-s25 | 43,837 |
| C | codex-kafle-ogon-s25 | 29,258 |
| D | codex-publikacja13-s25 | 27,148 |
| E | codex-odbior-nowe-kafle-s25 | 22,088 |
| E | codex-ktl-q13-player-s25 | 17,610 |
| E | codex-grajewo-build-s25 | 13,515 |
| E | codex-ktl-q16-zimny-start-s25 | 13,183 |
| C | agent-a492e5af856a32ed3 | 11,824 |
| D | codex-ktl-q15-ladowanie-s25 | 11,465 |
| E | codex-ktl-q14-knyszyn-s25 | 11,463 |
| D | codex-ktl-odbior-unity-s25 | 11,281 |
| C | mistral-runnery-net-s25 | 10,314 |
| D | codex-siatki-pomiar-s25 | 10,202 |
| D | codex-ktl-q5-19-s25 | 9,396 |
| E | codex-ktl-q12-obraz-s25 | 8,769 |
| C | agent-a1e9a7a0a869fb425 | 8,484 |
| C | codex-ktl-profile-drog-s25 | 8,353 |
| C | tile-podlaskie-062-099-s25 | 8,025 |
| C | tile-podlaskie-090-138-s25 | 7,965 |
| E | tile-podlaskie-089-153-s25 | 7,897 |
| C | tile-podlaskie-088-151-s25 | 7,753 |
| E | tile-podlaskie-091-136-s25 | 7,745 |
| C | tile-podlaskie-062-099-r2-s25 | 7,633 |
| C | tile-dk65-grajewo-22-s25 | 7,385 |
| D | tile-podlaskie-067-106-r2-s25 | 7,373 |
| D | tile-podlaskie-079-085-r2-s25 | 7,332 |
| D | tile-podlaskie-063-107-r2-s25 | 7,176 |

### Artifacts

| Dysk | Katalog | GB |
|---|---|---:|
| C | codex-kafle-przebudowa12-s25 | 13,502 |
| C | codex-dw669-publikacja-s25 | 4,935 |
| C | codex-main-unity-s25 | 4,586 |
| C | codex-przeglad-szerokosci3-s25 | 3,157 |
| C | codex-siatki-integracja-s25 | 2,880 |
| C | codex-main-unity4-s25 | 2,762 |
| C | codex-bramy-dw669-s25 | 2,429 |
| C | codex-main-unity2-s25 | 2,418 |
| C | codex-petla-odbior3-s25 | 2,224 |
| C | codex-limity-predkosci-s25 | 1,825 |
| C | codex-tekstury-wspolne-s25 | 1,075 |
| C | tile-podlaskie-115-077-s25 | 0,979 |
| C | codex-ktl-q10-odbior-s25 | 0,904 |
| C | codex-ktl-q5-02-s25 | 0,757 |
| C | codex-dojazd-do-doku-s25 | 0,755 |
| C | codex-siatki-pomiar-s25 | 0,724 |
| C | tile-podlaskie-097-122-r2-s25 | 0,647 |
| C | tile-podlaskie-072-101-s25 | 0,495 |
| C | tile-podlaskie-086-136-s25 | 0,479 |
| C | codex-ktl-q4-05-s25 | 0,367 |
| C | lead-s25 | 0,354 |
| C | codex-grajewo-naprawa-s25 | 0,314 |
| C | codex-ktl-q15-ladowanie-s25 | 0,233 |
| C | codex-disk-cleanup73-s25 | 0,214 |
| C | codex-truck-merge-s25 | 0,209 |
| C | neon-paving-s24-out | 0,206 |
| C | fields2-s24 | 0,206 |
| C | codex-odbior-g39-g41-s25 | 0,203 |
| C | neon-farfield-s24 | 0,199 |
| C | codex-b268-s25 | 0,198 |

### game/Library

| Dysk | Katalog | GB |
|---|---|---:|
| E | build12-s25 | 48,942 |
| C | win-build | 18,831 |
| D | codex-kafle-poprawki-s25 | 3,508 |
| C | agent-a492e5af856a32ed3 | 2,878 |
| C | agent-a1e9a7a0a869fb425 | 0,581 |

## Niescalone gałęzie z końcowym exit= (224)

- codex-b092-s25 — exit=0
- codex-b092fix-s25 — exit=0
- codex-b103-s25 — exit=0
- codex-b106-s25 — exit=0
- codex-b113-s25 — exit=0
- codex-b113fix-s25 — exit=0
- codex-b116-s25 — exit=0
- codex-b116fix-s25 — exit=0
- codex-b131-s25 — exit=0
- codex-b134-s25 — exit=0
- codex-b135-s25 — exit=0
- codex-b135fix-s25 — exit=0
- codex-b136-s25 — exit=0
- codex-b136fix-s25 — exit=0
- codex-b137-s25 — exit=0
- codex-b137fix-s25 — exit=0
- codex-b138-s25 — exit=0
- codex-b139-s25 — exit=0
- codex-b141-s25 — exit=0
- codex-b142-s25 — exit=0
- codex-b144-s25 — exit=0
- codex-b146-s25 — exit=0
- codex-b147-s25 — exit=0
- codex-b152-s25 — exit=0
- codex-b153-s25 — exit=0
- codex-b154-s25 — exit=0
- codex-b155-s25 — exit=0
- codex-b155fix-s25 — exit=0
- codex-b156-s25 — exit=0
- codex-b156fix-s25 — exit=0
- codex-b157-s25 — exit=0
- codex-b157fix-s25 — exit=0
- codex-b158-s25 — exit=0
- codex-b158fix-s25 — exit=0
- codex-b162-s25 — exit=0
- codex-b163-s25 — exit=0
- codex-b165-s25 — exit=0
- codex-b165fix-s25 — exit=0
- codex-b167-s25 — exit=0
- codex-b168-s25 — exit=0
- codex-b169-s25 — exit=0
- codex-b169fix-s25 — exit=0
- codex-b170-s25 — exit=0
- codex-b171-s25 — exit=0
- codex-b171fix-s25 — exit=0
- codex-b172-s25 — exit=0
- codex-b173-s25 — exit=0
- codex-b174-s25 — exit=0
- codex-b175-s25 — exit=0
- codex-b176-s25 — exit=0
- codex-b177-s25 — exit=0
- codex-b181-s25 — exit=0
- codex-b186-s25 — exit=0
- codex-b188-s25 — exit=0
- codex-b189-s25 — exit=0
- codex-b189fix-s25 — exit=0
- codex-b190-s25 — exit=0
- codex-b191-s25 — exit=0
- codex-b192-s25 — exit=0
- codex-b193-s25 — exit=0
- codex-b194-s25 — exit=0
- codex-b195-s25 — exit=0
- codex-b195fix-s25 — exit=0
- codex-b196-s25 — exit=0
- codex-b197-s25 — exit=0
- codex-b198-s25 — exit=0
- codex-b199-s25 — exit=0
- codex-b199fix-s25 — exit=0
- codex-b200-s25 — exit=0
- codex-b201-s25 — exit=0
- codex-b206-s25 — exit=0
- codex-b207-s25 — exit=0
- codex-b208-s25 — exit=0
- codex-b209-s25 — exit=0
- codex-b210-s25 — exit=0
- codex-b211-s25 — exit=0
- codex-b212-s25 — exit=0
- codex-b213-s25 — exit=0
- codex-b229-s25 — exit=0
- codex-b231-s25 — exit=0
- codex-b234-s25 — exit=0
- codex-b239-s25 — exit=0
- codex-b240-s25 — exit=0
- codex-b241-s25 — exit=0
- codex-b243-s25 — exit=0
- codex-b246-s25 — exit=0
- codex-b247-s25 — exit=0
- codex-b249-s25 — exit=0
- codex-b250-s25 — exit=0
- codex-b252-s25 — exit=0
- codex-b254-s25 — exit=0
- codex-b255-s25 — exit=0
- codex-b256-s25 — exit=0
- codex-b257-s25 — exit=0
- codex-b258-s25 — exit=0
- codex-b259-s25 — exit=0
- codex-b260-s25 — exit=0
- codex-b261-s25 — exit=0
- codex-b262-s25 — exit=0
- codex-b263-s25 — exit=0
- codex-b264-s25 — exit=0
- codex-b266-s25 — exit=0
- codex-b267-s25 — exit=0
- codex-b268-s25 — exit=0
- codex-b269-s25 — exit=0
- codex-b270-s25 — exit=0
- codex-b271-s25 — exit=0
- codex-b272-s25 — exit=0
- codex-b455-s25 — exit=0
- codex-b549-s25 — exit=0
- codex-b551-s25 — exit=0
- codex-b556-s25 — exit=0
- codex-etap3-plan-s25 — exit=0
- codex-g11-polskie-nazwy-s25 — exit=0
- codex-g121-b9712-s25 — exit=0
- codex-g50-b2609-s25 — exit=0
- codex-g51-b2701-s25 — exit=0
- codex-g51-b2702-s25 — exit=0
- codex-g51-b2715-s25 — exit=0
- codex-g54-b3001-s25 — exit=0
- codex-g56-b3201-s25 — exit=0
- codex-g56-b3207-s25 — exit=0
- codex-g56-b3210-s25 — exit=0
- codex-g56-b3214-s25 — exit=0
- codex-g63-b3903-s25 — exit=0
- codex-g63-b3907-s25 — exit=0
- codex-g70-b4614-s25 — exit=0
- codex-g71-b4703-s25 — exit=0
- codex-g80-b5601-s25 — exit=0
- codex-g91-b6703-s25 — exit=0
- codex-game-triage126-s25 — exit=0
- codex-grajewo-build-s25 — exit=0
- codex-kafle-ogon-s25 — exit=0
- codex-ktl-eksport-001-s25 — exit=0
- codex-ktl-eksport-002-s25 — exit=0
- codex-ktl-eksport-004-s25 — exit=0
- codex-ktl-eksport-007-s25 — exit=0
- codex-ktl-eksport-008-s25 — exit=0
- codex-ktl-eksport-010-s25 — exit=0
- codex-ktl-eksport-012-s25 — exit=0
- codex-ktl-eksport-014-s25 — exit=0
- codex-ktl-eksport-016-s25 — exit=0
- codex-ktl-eksport-018-s25 — exit=0
- codex-ktl-eksport-020-s25 — exit=0
- codex-ktl-eksport-027-s25 — exit=0
- codex-ktl-eksport-030-s25 — exit=0
- codex-ktl-eksport-031-s25 — exit=0
- codex-ktl-eksport-032-s25 — exit=0
- codex-ktl-eksport-033-s25 — exit=0
- codex-ktl-eksport-034-s25 — exit=0
- codex-ktl-eksport-035-s25 — exit=0
- codex-ktl-eksport-036-s25 — exit=0
- codex-ktl-eksport-037-s25 — exit=0
- codex-ktl-eksport-038-s25 — exit=0
- codex-ktl-eksport-039-s25 — exit=0
- codex-ktl-eksport-040-s25 — exit=0
- codex-ktl-eksport-042-s25 — exit=0
- codex-ktl-luki-naprawa-s25 — exit=1
- codex-ktl-odbior-unity-s25 — exit=0
- codex-ktl-profile-drog-s25 — exit=0
- codex-ktl-q11-las-szwy-s25 — exit=0
- codex-ktl-q12-obraz-s25 — exit=0
- codex-ktl-q13-player-s25 — exit=0
- codex-ktl-q14-knyszyn-s25 — exit=0
- codex-ktl-q15-ladowanie-s25 — exit=0
- codex-ktl-q16-zimny-start-s25 — exit=0
- codex-ktl-q5-19-s25 — exit=0
- codex-oferty-przebudowa-s25 — exit=0
- codex-petla-fix-01-s25 — exit=0
- codex-place-odbioru-s25 — exit=0
- codex-playmode-ktl-s25 — exit=0
- codex-podlasie-produkty72-s25 — exit=0
- codex-post12-integ-s25 — exit=0
- codex-post12-integ2-s25 — exit=0
- codex-post12-integ3-s25 — exit=0
- codex-post12-integ4-s25 — exit=0
- codex-przeglad-galezi-s25 — exit=0
- codex-publikacja13-s25 — exit=0
- codex-rozwidlenia-znak-s25 — exit=0
- codex-siatki-pomiar-s25 — exit=0
- codex-siatki-wspolne-s25 — exit=0
- codex-slepe-pasy-s25 — exit=0
- codex-szerokosci-reszta-s25 — exit=0
- codex-tykocin-obrys-s25 — exit=0
- grok-przeglad-tekstury-s25 — exit=0
- helium-budynki-na-jezdni-s25 — exit=0
- helium-dzialki-szybkosc-s25 — exit=0
- helium-ktl-092-092-s25 — exit=0
- helium-ktl-droga-teren-s25 — exit=0
- helium-starty-ofert-s25 — exit=0
- helium-strzalki-pasow-s25 — exit=0
- helium-znaki-miejsca-s25 — exit=0
- helium-znaki-naprawa-s25 — exit=0
- mistral-backlog-stan-s25 — exit=0
- mistral-domy-na-drodze-s25 — exit=0
- mistral-limity-tras-s25 — exit=0
- mistral-place-odbioru-s25 — exit=0
- mistral-review-integration2-s25 — exit=0
- mistral-review-w20-vqa-s25 — exit=0
- mistral-runnery-net-s25 — exit=0
- mistral-start-kursu-przeglad-s25 — exit=0
- mistral-szerokosc-poprawki-s25 — exit=0
- mistral-szerokosc-poprawki2-s25 — exit=0
- mistral-waskie-drogi-pomiar-s25 — exit=0
- mistral-zatrzymania-obrazu-s25 — exit=0
- mistral-zdjecia-kafli-a-s25 — exit=0
- mistral-zdjecia-kafli-b-s25 — exit=0
- mistral-zdjecia-kafli-c-s25 — exit=0
- mistral-znaki-oferty-s25 — exit=3
- mistral-znaki-poprawki-s25 — exit=0
- opus-przeglad-dzialki-s25 — exit=3
- tile-dk65-grajewo-22-s25 — exit=0
- tile-dk65-grajewo-23-s25 — exit=3
- tile-podlaskie-062-099-r2-s25 — exit=0
- tile-podlaskie-062-099-s25 — exit=0
- tile-podlaskie-063-107-r2-s25 — exit=0
- tile-podlaskie-067-106-r2-s25 — exit=0
- tile-podlaskie-069-118-s25 — exit=0
- tile-podlaskie-079-085-r2-s25 — exit=0
- tile-podlaskie-088-151-s25 — exit=0
- tile-podlaskie-089-153-s25 — exit=0
- tile-podlaskie-090-138-s25 — exit=0
- tile-podlaskie-091-136-s25 — exit=0
- tile-podlaskie-104-151-r2-s25 — exit=0
