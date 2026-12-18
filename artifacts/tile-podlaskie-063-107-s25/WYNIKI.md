# Karta 328 · ADR 0714 · połączenie 13

Wynik częściowy, baza 7a1553630c8aaa92e4e48fb9e5a699640199351e, kontrola 1b7e2f0ae3, pomiar d28321d626. Rejestr obecny. CheckOnly exit 1 (check.log). Brak katalogu prep5 pod podaną ścieżką. W lokalnym Data/raw przez junctiony dostępny 1/12 plików. Brak 4 ASC 2025, 4 TIFF 2024, BDOT10k i obu LoD powiatu 2006. input.csv zawiera rozmiary i SHA256 z manifestów oraz wynik kontroli. PBF 77939164 B zgodny. Zachowano sources.authored.json. Bez odpinania derived i bez zapisów do cache.

Plan DK63 359,9 m, pomiar 359,944 m. EPSG:2180 S 063-106 (701340,571 / 609535), W 062-107 (701195 / 609864,191), luka 0 m na obu, bez przecięć N/E dla way 287235536. Brak bezpośrednich relacji restriction i tagów oneway, hgv, construction na way. S–W i W–S kandydaci, maxaxleload=10 do sprawdzenia. Dowód seams.py i seams.log. Brak podstaw do decyzji o kaflu kontekstowym.

Cztery zestawy GIS 77 passed w 102,55 s, exit 0 (tests.log). To testy bazowe. Zero nowych produktów świata. UNVERIFIED ingest, graf i check-route, szwy sąsiadów i wysokości, orto, zabudowa i bramy, rastry, chunki, kolizje i eksport. Import Win64 czeka na uzgodnienie. Brak PNG High clear/overcast przed i po oraz pomiarów playera.

Lider powinien przywrócić cache prep5 lub podać aktualną ścieżkę. Po sukcesie kontroli powtórzyć z -DetachDerived zamiast -CheckOnly i sprawdzić izolację przed build_region --offline-index.

    pwsh scripts/stage-podlasie.ps1 -Region podlaskie-063-107 -CacheRoot 'C:\Users\matma\Documents\Claude\kamion\.claude\worktrees\codex-podlasie-prep5-s25\artifacts\codex-podlasie-prep5-s25\cache' -CheckOnly
