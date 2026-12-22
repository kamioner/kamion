# KTL 006 — eksport wstrzymany przed zapisem

Gałąź codex-ktl-eksport-006-s25 po git merge main (fast-forward do b36e8c90c5).
Po testach git branch --no-merged main nadal wskazuje codex-etap3-plan-s25 (31c5b6f86e) oraz codex-ktl-q4-08-s25 (887849e9c2). Wersja z q4-05 zawiera export_batch.py i schema.decode, brak check_offline.py. Nie scalano gałęzi kart.

Kontrola --check przez wgpy.cmd trwała 55,059 s (kod 1). Spośród 100 unikalnych ID gotowe są podlaskie-074-094 i podlaskie-075-094. BLOCKED 98 z brakami NMT, w tym 6 również bez kompletu BDOT. Szczegóły w blocked.log i check.log.
Próba 20261225 — podlaskie-074-121, podlaskie-075-119 i podlaskie-073-124 mają status BLOCKED (NMT). Brak plików OK do zastępczego odczytu schema.decode.
Eksport OK 0, oczekują 2. Na F: pliki partii 0 → 0, wpisy manifestu 0 → 0. Bez zapisu manifest.json i last-run.json. Czas eksportu, min/max bajtów, SHA-256 KTL i zgodność z celem 2 MB pozostają niezmierzone.
SHA-256 tiles.txt 52F4593EA1C7E3BE30A2F9A615F87FE83A978474C67076466F44E414E5FCD453.
Cztery zestawy GIS przez wgpy.cmd — 77 zaliczeń w 167,81 s (tests.log). Bez Unity, visual-qa i build_world zgodnie z D107.
Zmiany w Git obejmują STATUS.md i WYNIKI.md. Dowody w artifacts/codex-ktl-eksport-006-s25.
Lider powinien zintegrować obie gałęzie z zachowaniem szwów q4-05, następnie wznowić od git merge main, eksportu i kontroli obu dostępnych kafli. Dla pozostałych uzupełnić arkusze i BDOT według blocked.log.
