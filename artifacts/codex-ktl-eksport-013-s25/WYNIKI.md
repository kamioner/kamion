# Partia 013 — BLOCKED przed eksportem

HEAD wejściowy b36e8c90c5. Git merge-base --is-ancestor zwrócił 1 dla codex-etap3-plan-s25 (31c5b6f86e) i codex-ktl-q4-08-s25 (887849e9c2). HEAD zawiera schema.decode i inną wersję export_batch.py, brakuje check_offline.py. Bez scalania.

Kontrola --check z lokalnym lz4 4.4.5 objęła 100 unikalnych ID. Kod 1. Gotowy 1 (podlaskie-085-116), BLOCKED 99 z brakami NMT, w tym 49 z brakami BDOT. Szczegóły w check.log.
SHA-256 lokalnego tiles.txt (CRLF) 6D9C69655C28D4980207BAE77FA5A2820E2F14463A9DA3CCDCDD13AB3DDBB310.

Eksport OK 0. Pliki partii na F przed 0, po 0. Zapisano 0 B. Min/max, SHA-256 KTL i czas eksportu niedostępne. Nie uruchomiono zapisu ani aktualizacji manifest.json i last-run.json.
Kontrola offline BLOCKED z powodu braków NMT dla podlaskie-085-082, podlaskie-085-124 i podlaskie-085-107. Brak wyeksportowanego zamiennika.

Cztery zestawy budżetowe, 77 zaliczonych w 195,15 s (tests.log). Bez Unity, visual-qa i build_world.
Zmiany obejmują STATUS.md, tiles.txt, check.log, tests.log i WYNIKI.md.

Lider powinien zapewnić integrację obu gałęzi, uzupełnić dane z check.log i ponowić eksport oraz kontrolę offline. Przy obecnym stanie danych kandydatem do kontroli jest podlaskie-085-116.

    cmd /c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd tools/worldgen/ktl/export_batch.py --list-file artifacts/codex-ktl-eksport-013-s25/tiles.txt --out F:\kamion-archiwum\ktl-podlasie
