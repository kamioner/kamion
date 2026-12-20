# KTL 023 — eksport wstrzymany

Na bazie 1f5707047a brakuje Q4-08 (887849e9c2) i końca codex-etap3-plan-s25 (31c5b6f86e). Jest export_batch.py z seam i schema.decode, brak check_offline.py. Zakaz scalania.

Kontrola --check trwała 36,194 s (kod 1). Ze 100 ID w tiles.txt gotowy jest tylko podlaskie-096-095. 99 BLOCKED z powodu braków NMT, w tym 68 również BDOT. Próba podlaskie-096-151 i podlaskie-096-059 BLOCKED przez NMT i BDOT, podlaskie-096-113 BLOCKED przez NMT. Szczegóły w blocked.log i check.log. SHA-256 lokalnego check.log (CRLF) 3157F7EFB9B0B897529EB659527F1712C674090C55C3050977F043D3D79A92F6.

OK po eksporcie 0. Na F: zastano 0 plików partii, dodano 0 (0 B). Min/max i SHA KTL oraz czas eksportu nie dotyczą. Bez zapisu manifest.json i last-run.json, bez dekodowania. Bez Unity i build_world zgodnie z kartą. Cztery zestawy budżetowe przeszły (77 testów, 120,31 s, tests.log).

Lider powinien zintegrować obie zależności z zachowaniem seam, udostępnić zaktualizowaną bazę i ponowić eksport z tiles.txt oraz kontrolę offline gotowego kafla. W tej wersji należy ustawić PYTHONPATH na artifacts/codex-etap3-plan-s25/deps dla lz4 4.4.5.
