# Eksport KTL 026 — wstrzymany przed uruchomieniem

Na bazie 1f5707047a wcześniejsze scalenie planu 0a53c81d20 nie obejmuje zmian 8aa98dc579 i 733f04305c. export_batch.py różni się od wersji planu, schema.decode istnieje, brakuje check_offline.py. Poza historią jest też Q4-08 (887849e9c2).

- 100 unikalnych ID. SHA-256 tiles.txt (LF) 6F0815D37EBEF8C73599C02E30F9358C5A83CF5DFCC350140B986D2AD4461A4F
- Pliki partii na F: przed próbą 0, zapisano 0. Bez zmian manifest.json i last-run.json.
- OK i BLOCKED nieustalone dla wszystkich 100. Nie sprawdzano NMT ani BDOT. Brak pomiaru min/max bajtów, SHA-256 KTL i czasu eksportu.
- Próba offline podlaskie-100-065, podlaskie-100-055 i podlaskie-100-060 bez wyniku z powodu braku plików i skryptu.
- Cztery zestawy GIS przez wgpy.cmd, 77 zaliczonych w 90,67 s (pytest.log). Bez Unity, visual-qa i build_world zgodnie z D107 i zakresem zadania.

Lider powinien udostępnić bazę z obiema zależnościami i ponowić kartę 026. Kontrola historii przed eksportem:

    git branch --no-merged HEAD --list codex-etap3-plan-s25 codex-ktl-q4-08-s25
