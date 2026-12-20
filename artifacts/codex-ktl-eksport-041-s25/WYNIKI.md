# KTL 041 — kontrola danych po wznowieniu

Scalono main 973161b16f w 4568e4b841. Nadal brakuje zmian codex-etap3-plan-s25 (8aa98dc579, 733f04305c) i codex-ktl-q4-08-s25 (m.in. 56ab4daa5b). Brak check_offline.py. Zainstalowano lz4 4.4.5 w lokalnym katalogu planu.

## Wynik kontroli wstępnej

- Sprawdzono 0 → 100 unikalnych ID w 23,58 s przez export_batch.availability() z bieżącej gałęzi. OK 0, BLOCKED 100. Szczegóły w preflight.log.
- Dla 100 kafli brakuje co najmniej jednego arkusza NMT, dla 55 także BDOT OT_BUBD_A dla powiatu 2005. Wynik dotyczy ścieżek widocznych dla tej wersji biblioteki.
- Próbki podlaskie-122-106 i podlaskie-123-098 BLOCKED z powodu NMT. Podlaskie-123-083 BLOCKED z powodu NMT i BDOT. Brak zamienników do schema.decode.
- SHA-256 lokalnego tiles.txt wynosi 0CAE64CADA5BDA742B461BFF59A740FEA2EA999C40339CEDACDCD01535204B65.
- Nie uruchomiono eksportu przed integracją. Nowe KTL 0 → 0, zapisano 0 B. Min/max bajtów, SHA-256 KTL, czas i kod wyjścia eksportu nie dotyczą tej próby. Bez zmian manifest.json i last-run.json na F:.
- Cztery zestawy budżetowe przez wgpy.cmd, 77/77 w 67,71 s (poprzednio 77/77 w 117,11 s). Bez Unity, visual-qa i build_world zgodnie z D107 i zakresem.

## Następny krok lidera

Zintegrować plan i Q4-08, udostępnić NMT i BDOT z listy braków, następnie w odświeżonym worktree uruchomić poniższą komendę i zweryfikować last-run.json oraz próbki offline.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-041-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie
