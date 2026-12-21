# Sprzątanie C, D i E — 21.12.2026

## Stan przed
- C 314,918334 GB wolne
- D 169,127338 GB wolne
- E 252,798448 GB wolne

Rozmiary logiczne w GB (10⁹ B), bez punktów ponownej analizy. Aliasy z .claude/worktrees liczone raz pod fizyczną ścieżką. C lokalne oznacza .claude/worktrees, pozostałe dyski i C zewnętrzne oznaczają kamion-wt. D:/kamion-archive i D:/kamion-backup nie istnieją. Poprzedniego WYNIKI.md brak w obu lokalizacjach.

## 30 największych worktree i pozostałości
- 203,835877 GB · E · build12-s25
- 67,416577 GB · C lokalne · win-build
- 11,823904 GB · C lokalne · agent-a492e5af856a32ed3
- 8,705436 GB · C lokalne · codex-ktl-q4-08-s25
- 8,484100 GB · C lokalne · agent-a1e9a7a0a869fb425
- 8,025496 GB · C zewnętrzne · tile-podlaskie-062-099-s25
- 7,965310 GB · C lokalne · tile-podlaskie-090-138-s25
- 7,896502 GB · E · tile-podlaskie-089-153-s25
- 7,753422 GB · C zewnętrzne · tile-podlaskie-088-151-s25
- 7,744861 GB · E · tile-podlaskie-091-136-s25
- 7,633204 GB · C zewnętrzne · tile-podlaskie-062-099-r2-s25
- 7,538237 GB · C zewnętrzne · tile-podlaskie-068-116-s25
- 7,385310 GB · C lokalne · tile-dk65-grajewo-22-s25
- 7,373053 GB · D · tile-podlaskie-067-106-r2-s25
- 7,331982 GB · D · tile-podlaskie-079-085-r2-s25
- 7,176157 GB · D · tile-podlaskie-063-107-r2-s25
- 6,894483 GB · C lokalne · tile-dk65-grajewo-23-s25
- 6,736592 GB · C zewnętrzne · codex-petla-fix-01-s25
- 6,269332 GB · D · codex-audyt-k02-sprzatanie-s25
- 6,268108 GB · E · codex-disk-cleanup58-s25
- 6,245348 GB · D · codex-etap3-dane-s25
- 6,243752 GB · C lokalne · codex-ktl-eksport-036-s25
- 6,243751 GB · C lokalne · codex-ktl-eksport-040-s25
- 6,243749 GB · C lokalne · codex-ktl-eksport-039-s25
- 6,243749 GB · C lokalne · codex-ktl-eksport-038-s25
- 6,243745 GB · C lokalne · codex-ktl-eksport-035-s25
- 6,243743 GB · C lokalne · codex-ktl-eksport-031-s25
- 6,243742 GB · C lokalne · codex-ktl-eksport-037-s25
- 6,243741 GB · C lokalne · codex-ktl-eksport-033-s25
- 6,243741 GB · C lokalne · codex-ktl-eksport-032-s25

## game/Library — wszystkie niepuste
- 48,942055 GB · build12-s25 (chronione)
- 18,830891 GB · win-build (chronione)
- 2,878327 GB · agent-a492e5af856a32ed3 (chronione)
- 0,580965 GB · agent-a1e9a7a0a869fb425 (chronione)

## 30 największych katalogów artifacts
- 0,978972 GB · tile-podlaskie-115-077-s25
- 0,646678 GB · tile-podlaskie-097-122-r2-s25
- 0,494979 GB · tile-podlaskie-072-101-s25
- 0,478765 GB · tile-podlaskie-086-136-s25
- 0,366550 GB · codex-ktl-q4-05-s25
- 0,349907 GB · lead-s25
- 0,208673 GB · codex-truck-merge-s25
- 0,206380 GB · neon-paving-s24-out
- 0,206299 GB · fields2-s24
- 0,202978 GB · codex-odbior-g39-g41-s25
- 0,198532 GB · neon-farfield-s24
- 0,197774 GB · codex-b268-s25
- 0,195728 GB · codex-odbior-g45-g47-s25
- 0,192485 GB · codex-b975-s25
- 0,188812 GB · codex-odbior-g42-g44-s25
- 0,187588 GB · codex-odbior-g48-g50-s25
- 0,186736 GB · monument2-s24
- 0,186196 GB · codex-pc-low-ab-s25
- 0,185509 GB · codex-odbior-g51-g53-s25
- 0,180890 GB · codex-odbior-g36-g38-s25
- 0,179463 GB · rut-far-s24
- 0,178892 GB · tykocin-plaza-s24
- 0,178780 GB · codex-b978-s25
- 0,175055 GB · codex-odbior-g21-s25
- 0,174604 GB · codex-backlog-r305-s25
- 0,173781 GB · codex-dash-items-s24
- 0,172929 GB · forest-height-s24
- 0,172331 GB · night-polish-s24
- 0,171590 GB · codex-g5-opor-s25
- 0,171577 GB · neon-tykocin-facades-s24

## Scalenia i statusy
Sprawdzono git merge-base --is-ancestor względem main 8b1b71c709. Brak zakończonych scalonych worktree. Usunięto 0, bez rmwt i prune. Kolejki lead-s25 sprawdzone, /tmp/p i /tmp/p2 nieobecne w Git Bash i na C:/tmp. Wykluczono started, brak statusu oraz nazwy chronione.

### Niescalone gałęzie z exit= (183)
Dopasowanie po nazwie lokalnej gałęzi i artifacts. Kod różny od zera wymaga sprawdzenia.

- codex-audyt-k02-sprzatanie-s25 · exit=0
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
- codex-game-triage122-s25 · exit=0
- codex-game-triage126-s25 · exit=0
- codex-ktl-20-ktl_gate-s25 · exit=0
- codex-ktl-eksport-001-s25 · exit=0
- codex-ktl-eksport-002-s25 · exit=0
- codex-ktl-eksport-003-s25 · exit=0
- codex-ktl-eksport-004-s25 · exit=0
- codex-ktl-eksport-006-s25 · exit=0
- codex-ktl-eksport-007-s25 · exit=0
- codex-ktl-eksport-008-s25 · exit=0
- codex-ktl-eksport-009-s25 · exit=0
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
- codex-ktl-q4-08-s25 · exit=0
- codex-petla-fix-01-s25 · exit=0
- codex-post12-integ-s25 · exit=0
- codex-post12-integ2-s25 · exit=0
- codex-post12-integ3-s25 · exit=0
- codex-post12-integ4-s25 · exit=0
- mistral-review-integration2-s25 · exit=0
- mistral-review-w20-vqa-s25 · exit=0
- tile-dk65-grajewo-22-s25 · exit=0
- tile-dk65-grajewo-23-s25 · exit=3
- tile-podlaskie-062-099-r2-s25 · exit=0
- tile-podlaskie-062-099-s25 · exit=0
- tile-podlaskie-063-107-r2-s25 · exit=0
- tile-podlaskie-067-106-r2-s25 · exit=0
- tile-podlaskie-068-116-s25 · exit=0
- tile-podlaskie-069-118-s25 · exit=0
- tile-podlaskie-079-085-r2-s25 · exit=0
- tile-podlaskie-088-151-s25 · exit=0
- tile-podlaskie-089-153-s25 · exit=0
- tile-podlaskie-090-138-s25 · exit=0
- tile-podlaskie-091-136-s25 · exit=0
- tile-podlaskie-104-151-r2-s25 · exit=0

## Katalogi poza rejestrem
Usunięto 0. Na D i E brak. Na C zachowano chroniony tile-bialystok-dojlidy-gorne-s25 i codex-game-triage126-s25 (0,483346 GB, exit=0, niescalona gałąź, pozostały m.in. game i scripts).

## Cache i logi
W 54 zakończonych worktree poza wyłączeniami nie znaleziono __pycache__ ani .pytest_cache. Library, Temp i obj w game bez danych do usunięcia. uv cache prune zwrócił No unused entries found. Brak cli-try*.log > 50 MiB, bez kompresji.

## Stan po
Odzyskano po 0 GB na każdym dysku. Zmiany wolnego miejsca obejmują całą maszynę.

- C 314,901582 GB wolne, zmiana -0,016753 GB
- D 169,127252 GB wolne, zmiana -0,000086 GB
- E 252,798239 GB wolne, zmiana -0,000209 GB

## Decyzja lidera
Sprawdzić 182 wyniki exit=0 oraz błąd tile-dk65-grajewo-23-s25 (exit=3). Po integracji ponowić kontrolę statusów i kolejek. Łączny rozmiar logiczny 54 worktree poza wyłączeniami wynosi ok. 271,75 GB na C, 39,92 GB na D i 17,17 GB na E. Twarde dowiązania mogą zmniejszyć faktyczny odzysk. Przed usunięciem pozostałości triage126 potwierdzić odbiór plików.
Bez zmian gry, uruchamiania Unity, visual-qa i testów GIS.
