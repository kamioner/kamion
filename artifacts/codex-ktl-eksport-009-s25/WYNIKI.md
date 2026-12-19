# KTL 009 — BLOCKED przed eksportem

Po git merge main (fast-forward do 601f6d29dd) brakuje tools/worldgen/ktl/export_batch.py, check_offline.py i schema.decode. Polecenie git branch --no-merged main --list 'codex-ktl-q4-*s25' codex-etap3-plan-s25 wskazało codex-etap3-plan-s25 oraz codex-ktl-q4-05-s25, codex-ktl-q4-06-s25 i codex-ktl-q4-07-s25.

- 100 unikalnych ID w tiles.txt. SHA-256 lokalnej listy z CRLF C251AD4596E60C6326DAEFCA97B4F3AEC97FDFFA401BCBEC6BF4D326AC246396.
- W F:\kamion-archiwum\ktl-podlasie znaleziono 0 plików partii. Zapisano 0. OK potwierdzone 0, BLOCKED na etapie integracji 100. Status danych NMT/BDOT nieustalony dla wszystkich 100.
- Min/max bajtów, SHA-256 KTL i czas eksportu niedostępne. Nie uruchomiono eksportera, nie zmieniono manifest.json ani last-run.json.
- Kontrola offline BLOCKED dla podlaskie-080-095, podlaskie-080-091 i podlaskie-080-111. Brak plików zastępczych.
- Zainstalowano lokalnie lz4 4.4.5. Cztery zestawy budżetowe przeszły, 77 testów w 137,10 s (tests.log). Bez Unity, visual-qa i build_world.
- Zmiany zadania obejmują STATUS.md, tiles.txt i WYNIKI.md. Log testów w artefaktach.

Lider powinien zintegrować wymienione gałęzie na main. Następnie w tym worktree wykonać git merge main, powtórzyć kontrolę integracji i testy oraz uruchomić przez wgpy.cmd poniższe polecenia.

```
tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-009-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie
tools/worldgen/ktl/check_offline.py --dir F:\kamion-archiwum\ktl-podlasie podlaskie-080-095 podlaskie-080-091 podlaskie-080-111
```
