# KTL 006 — eksport wstrzymany przed klasyfikacją

Scalono main 0296e5ce74 w 6b5cafdda7. Po testach main nadal wskazywał ten sam commit. Poza HEAD pozostają codex-etap3-plan-s25 (8aa98dc579, 733f04305c) i codex-ktl-q4-05-s25 do codex-ktl-q4-09-s25. W tools/worldgen/ktl brak export_batch.py, check_offline.py i funkcji schema.decode. Szczegóły w braki.txt.

Lista ma 100 unikalnych ID. SHA-256 tiles.txt wynosi 52F4593EA1C7E3BE30A2F9A615F87FE83A978474C67076466F44E414E5FCD453.
Od poprzedniej kontroli do końca wznowienia w F:\kamion-archiwum\ktl-podlasie dla tej partii liczba plików KTL 0 → 0, ID w manifest.json 0 → 0. Bez zapisu na F:. Nie uruchomiono eksportera. OK i BLOCKED nieustalone, 100 niesprawdzonych. Brak pomiaru czasu eksportu, min/max bajtów i SHA-256 kafli. Brak wyniku last-run.json dla tej próby.
Bez odczytu offline podlaskie-074-121, podlaskie-075-119 i podlaskie-073-124. Bez Unity, visual-qa i build_world.

Zainstalowano lokalnie lz4 4.4.5 dla 3.12. Cztery zestawy GIS przez wgpy.cmd dały 77 zaliczeń w 122,19 s (tests-resume.log).
Własne zmiany w Git obejmują STATUS.md i ten raport. Lista i logi w katalogu raportu.
Lider powinien zintegrować wymienione gałęzie na main i wznowić partię 006 od git merge main.
