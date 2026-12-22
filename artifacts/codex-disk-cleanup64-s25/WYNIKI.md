# Pomiar 21.12.2026

Wolne przed pracami w GB dziesiętnych
- C 313.543
- D 128.422
- E 241.956

Trzy scalone worktree mają łącznie 78 nieśledzonych plików .meta. Przed usunięciem wymagają zabezpieczenia.

## Worktree i katalogi fizyczne w GB (do 30 pozycji)

- 203,835877  E: build12-s25
- 67,416577  C: win-build
- 15,387606  E: codex-ktl-q8-08-s25
- 12,821876  D: codex-ktl-q7-08-s25
- 12,660872  C: codex-ktl-q7-09-s25
- 11,823904  C: agent-a492e5af856a32ed3
- 11,281089  D: codex-ktl-odbior-unity-s25
- 9,395794  D: codex-ktl-q5-19-s25
- 8,484100  C: agent-a1e9a7a0a869fb425
- 8,025496  C: tile-podlaskie-062-099-s25
- 7,965310  C: tile-podlaskie-090-138-s25
- 7,896502  E: tile-podlaskie-089-153-s25
- 7,753422  C: tile-podlaskie-088-151-s25
- 7,744861  E: tile-podlaskie-091-136-s25
- 7,633204  C: tile-podlaskie-062-099-r2-s25
- 7,538237  C: tile-podlaskie-068-116-s25
- 7,385310  C: tile-dk65-grajewo-22-s25
- 7,373053  D: tile-podlaskie-067-106-r2-s25
- 7,331982  D: tile-podlaskie-079-085-r2-s25
- 7,176157  D: tile-podlaskie-063-107-r2-s25
- 6,894483  C: tile-dk65-grajewo-23-s25
- 6,736592  C: codex-petla-fix-01-s25
- 6,282118  E: codex-ktl-q9-14-s25
- 6,274191  C: codex-ktl-q9-odbior-s25
- 6,274180  D: codex-disk-cleanup64-s25
- 6,274179  D: codex-ktl-q9-10-s25
- 6,269332  D: codex-audyt-k02-sprzatanie-s25
- 6,243752  C: codex-ktl-eksport-036-s25
- 6,243751  C: codex-ktl-eksport-040-s25
- 6,243749  C: codex-ktl-eksport-039-s25

## game/Library w worktree w GB (do 30 pozycji)

- 48,942055  E: build12-s25
- 18,830891  C: win-build
- 3,613504  E: codex-ktl-q8-08-s25
- 2,878327  C: agent-a492e5af856a32ed3
- 1,451406  D: codex-ktl-q7-08-s25
- 1,451406  C: codex-ktl-q7-09-s25
- 0,580965  C: agent-a1e9a7a0a869fb425

## artifacts w GB (do 30 pozycji)

- 0,978972  C: tile-podlaskie-115-077-s25
- 0,756773  C: codex-ktl-q5-02-s25
- 0,646678  C: tile-podlaskie-097-122-r2-s25
- 0,494979  C: tile-podlaskie-072-101-s25
- 0,478765  C: tile-podlaskie-086-136-s25
- 0,366550  C: codex-ktl-q4-05-s25
- 0,351577  C: lead-s25
- 0,208673  C: codex-truck-merge-s25
- 0,206380  C: neon-paving-s24-out
- 0,206299  C: fields2-s24
- 0,202978  C: codex-odbior-g39-g41-s25
- 0,198532  C: neon-farfield-s24
- 0,197774  C: codex-b268-s25
- 0,195728  C: codex-odbior-g45-g47-s25
- 0,192485  C: codex-b975-s25
- 0,188812  C: codex-odbior-g42-g44-s25
- 0,187588  C: codex-odbior-g48-g50-s25
- 0,186736  C: monument2-s24
- 0,186196  C: codex-pc-low-ab-s25
- 0,185509  C: codex-odbior-g51-g53-s25
- 0,180890  C: codex-odbior-g36-g38-s25
- 0,179463  C: rut-far-s24
- 0,178892  C: tykocin-plaza-s24
- 0,178780  C: codex-b978-s25
- 0,175055  C: codex-odbior-g21-s25
- 0,174604  C: codex-backlog-r305-s25
- 0,173781  C: codex-dash-items-s24
- 0,172929  C: forest-height-s24
- 0,172331  C: night-polish-s24
- 0,171590  C: codex-g5-opor-s25

Rozmiary logiczne bez punktów ponownej analizy. Aliasy policzono według lokalizacji fizycznej. D:\kamion-archive i D:\kamion-backup nie istnieją. Kopie 78 plików .meta w meta/ przy raporcie centralnym zweryfikowano przez SHA-256.

Usunięto D:\kamion-wt\codex-ktl-q7-08-s25 — 12821875676 B. Gałąź zachowana.

Usunięto E:\kamion-wt\codex-ktl-q8-08-s25 — 15387606330 B. Gałąź zachowana.

Usunięto C:\kamion-wt\codex-ktl-q7-09-s25 — 12660872229 B. Gałąź zachowana.

## Wyjątki i decyzje lidera

- Po pustej próbie wykonano git worktree prune. Brak cli-try*.log powyżej 50 MiB w pomiarze. Pozostałe Library są chronione.
- Automatyczna kontrola zablokowała usunięcie .pytest_cache w codex-ktl-q9-10-s25 i codex-ktl-q9-14-s25 (16 188 B łącznie). Nie znaleziono __pycache__ w sprawdzonych zakończonych worktree Codex. Przerwano własne uv cache prune podczas oczekiwania na blokadę. Powtórzyć po zakończeniu prac.
- Osierocone katalogi na C pozostawiono. tile-bialystok-dojlidy-gorne-s25 jest chroniony, a codex-game-triage126-s25 (0,483 GB) wymaga odbioru niescalonej gałęzi i porównania lokalnych plików.
- Po odbiorze lider może rozważyć archiwizację build12-s25 i win-build. Bez zmian w grze, bez Unity, visual-qa i testów GIS.

## Niescalone gałęzie lokalne z exit= według nazwy zlecenia

Kod różny od zera wymaga kontroli błędu przed odbiorem.

- codex-audyt-k02-sprzatanie-s25 exit=0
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
- codex-etap3-plan-s25 exit=0
- codex-g11-polskie-nazwy-s25 exit=0
- codex-g121-b9712-s25 exit=0
- codex-g50-b2609-s25 exit=0
- codex-g51-b2701-s25 exit=0
- codex-g51-b2702-s25 exit=0
- codex-g51-b2715-s25 exit=0
- codex-g54-b3001-s25 exit=0
- codex-g56-b3201-s25 exit=0
- codex-g56-b3207-s25 exit=0
- codex-g56-b3210-s25 exit=0
- codex-g56-b3214-s25 exit=0
- codex-g63-b3903-s25 exit=0
- codex-g63-b3907-s25 exit=0
- codex-g70-b4614-s25 exit=0
- codex-g71-b4703-s25 exit=0
- codex-g80-b5601-s25 exit=0
- codex-g91-b6703-s25 exit=0
- codex-game-triage122-s25 exit=0
- codex-game-triage126-s25 exit=0
- codex-ktl-eksport-001-s25 exit=0
- codex-ktl-eksport-002-s25 exit=0
- codex-ktl-eksport-003-s25 exit=0
- codex-ktl-eksport-004-s25 exit=0
- codex-ktl-eksport-006-s25 exit=0
- codex-ktl-eksport-007-s25 exit=0
- codex-ktl-eksport-008-s25 exit=0
- codex-ktl-eksport-009-s25 exit=0
- codex-ktl-eksport-010-s25 exit=0
- codex-ktl-eksport-012-s25 exit=0
- codex-ktl-eksport-014-s25 exit=0
- codex-ktl-eksport-016-s25 exit=0
- codex-ktl-eksport-018-s25 exit=0
- codex-ktl-eksport-020-s25 exit=0
- codex-ktl-eksport-027-s25 exit=0
- codex-ktl-eksport-030-s25 exit=0
- codex-ktl-eksport-031-s25 exit=0
- codex-ktl-eksport-032-s25 exit=0
- codex-ktl-eksport-033-s25 exit=0
- codex-ktl-eksport-034-s25 exit=0
- codex-ktl-eksport-035-s25 exit=0
- codex-ktl-eksport-036-s25 exit=0
- codex-ktl-eksport-037-s25 exit=0
- codex-ktl-eksport-038-s25 exit=0
- codex-ktl-eksport-039-s25 exit=0
- codex-ktl-eksport-040-s25 exit=0
- codex-ktl-eksport-042-s25 exit=0
- codex-ktl-odbior-unity-s25 exit=0
- codex-ktl-q5-19-s25 exit=0
- codex-ktl-q9-10-s25 exit=0
- codex-ktl-q9-14-s25 exit=0
- codex-petla-fix-01-s25 exit=0
- codex-post12-integ-s25 exit=0
- codex-post12-integ2-s25 exit=0
- codex-post12-integ3-s25 exit=0
- codex-post12-integ4-s25 exit=0
- mistral-review-integration2-s25 exit=0
- mistral-review-w20-vqa-s25 exit=0
- tile-dk65-grajewo-22-s25 exit=0
- tile-dk65-grajewo-23-s25 exit=3
- tile-podlaskie-062-099-r2-s25 exit=0
- tile-podlaskie-062-099-s25 exit=0
- tile-podlaskie-063-107-r2-s25 exit=0
- tile-podlaskie-067-106-r2-s25 exit=0
- tile-podlaskie-068-116-s25 exit=0
- tile-podlaskie-069-118-s25 exit=0
- tile-podlaskie-079-085-r2-s25 exit=0
- tile-podlaskie-088-151-s25 exit=0
- tile-podlaskie-089-153-s25 exit=0
- tile-podlaskie-090-138-s25 exit=0
- tile-podlaskie-091-136-s25 exit=0
- tile-podlaskie-104-151-r2-s25 exit=0

## Wolne po pracach i zmiana netto w GB

Równoległe zapisy wpływają na wynik. Suma logiczna usuniętych worktree wyniosła 40,870354235 GB.

- C 322,891 (zmiana 9,349)
- D 134,945 (zmiana 6,523)
- E 252,745 (zmiana 10,788)
