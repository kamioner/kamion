# KTL etap 3 · partia 003
Eksport wstrzymany przed kontrolą danych. Po aktualizacji do main 601f6d29dd w historii brakuje codex-etap3-plan-s25 (31c5b6f86e) oraz codex-ktl-q4-05/06/07-s25 (6503de9933, 6f3a3c0209, ebd3322c1f). Brakuje export_batch.py i check_offline.py. Zakaz scalania poza main wymaga integracji przez lidera lub osobnej zgody.

Lista zawiera 100 unikalnych ID. SHA-256 tiles.txt na dysku F39803CF57777592EE6EA7422370534C2445C61D11691DC25EEF02E4D6AF6277.
Na F przed próbą znaleziono 0 plików partii. Zapisano 0 plików. Manifest i last-run.json pozostawiono bez zmian.
OK i BLOCKED nieustalone, 100 niesprawdzonych. Min/max bajtów, SHA kafli i czas eksportu niedostępne.
Próba offline 066-089, 064-117, 064-101 niewykonana. Brak plików i czytnika w HEAD.
Cztery zestawy GIS przeszły, 77 testów w 128,97 s (budget.log). Unity i build_world pominięto zgodnie ze zleceniem.
Po integracji zależności przez lidera wykonać git merge main i ponowić eksport oraz kontrolę offline z karty 003.
