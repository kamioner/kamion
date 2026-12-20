# KTL 015 · kontrola dostępności
Gałąź codex-ktl-eksport-015-s25, kod b36e8c90c5. Tryb --check, kod 1, czas ścienny 46,040 s.
OK 0, BLOCKED 100. Brak NMT dla 100, w tym 64 z brakami BDOT. Lista i przyczyny w tiles.txt i blocked.log.
Próbki podlaskie-087-088, podlaskie-087-111, podlaskie-087-126 są BLOCKED przez NMT. Brak zamienników do schema.decode.
Na F przed zapisem znaleziono 0 plików partii. Utworzono 0 plików KTL, 0 B. Min/max i SHA-256 kafli nie mają zastosowania.
SHA-256 tiles.txt AB3A6346F1E91359071B4028C153DC429003A47CA213BB4ACAF0B35340C3C66E
Scalenie 0a53c81d20 obejmuje wcześniejszy plan. Brak 31c5b6f86e (w tym check_offline.py) i Q4-08 887849e9c2 w historii HEAD. Lokalny schema.decode istnieje.
Wstrzymano właściwy eksport. Bez zmian manifest.json i last-run.json na F. Bez Unity i build_world.
Cztery zestawy budżetowe GIS przeszły, 77 testów w 157,47 s.
Lider powinien zintegrować Q4-08 i końcówkę planu z zachowaniem poprawek Q4-05, sprawdzić dostępność NMT i BDOT i ponowić w tym worktree po aktualizacji gałęzi.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-015-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie
