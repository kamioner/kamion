# KTL 019 — eksport wstrzymany

Kontrola --check na b36e8c90c5 trwała 44,805 s (kod 1). Ze 100 kafli 99 ma BLOCKED z powodu braku NMT, w tym 65 także z brakiem BDOT. Jedynie podlaskie-091-105 ma gotowe dane. Szczegóły w check.txt.

Eksport OK 0. Pliki partii na F przed i po kontroli 0 → 0. Zapisano 0 B. Min/max, SHA-256 KTL i czas eksportu nie dotyczą tej kontroli. Nie aktualizowano manifest.json ani last-run.json.

Próba 20261238 — podlaskie-091-140, podlaskie-092-080 i podlaskie-091-159 mają BLOCKED (NMT i BDOT). Brak pliku do schema.decode.

Git wykazuje niescalone zmiany codex-ktl-q4-08-s25 (do 56ab4daa5b) i codex-etap3-plan-s25 (8aa98dc579, 733f04305c). Istnieje schema.decode, ale brakuje check_offline.py. Lokalny eksport wskazuje deps Q4-05. Dla kontroli użyto PYTHONPATH z lz4 4.4.5 z katalogu planu.

Cztery zestawy testów budżetowych przeszły (77 w 185,68 s, tests.txt). Bez Unity i build_world zgodnie z D107 i zleceniem.

Lider powinien zintegrować obie gałęzie, wznowić eksport z tiles.txt i sprawdzić offline podlaskie-091-105, jeśli zostanie zapisany.
