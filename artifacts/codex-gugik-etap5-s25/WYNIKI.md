# GUGiK · etap 5 · DK8 Katrynka–Korycin

Gałąź codex-gugik-etap5-s25. Pobrano 65 plików z oficjalnych adresów GUGiK, łącznie 2 561 624 614 B, maksymalnie trzy połączenia. Wolne na C: przed transferem 198 635 958 272 B, przy odbiorze 156539379712 B.
NMT 1 m: 2 → 33 lokalne godła, wszystkie z 2025 r. Ortofoto RGB 0,25 m: 2 → 33 (32 z 2024 r., jedno z 2025 r.).
Paczki powiatowe: 6 → 9. Dla 2011 pobrano BDOT10k GPKG, LoD1 2024 i LoD2 2017. CRC poprawne dla 3030 wpisów w dziewięciu ZIP.
Lokalne wiersze arkuszy: 6 → 140/140. Lokalne wiersze paczek: 84 → 120/120. Cache: 6 ścieżek → 66, po jednej na parę produkt–godło.
Pełne pokrycie rdzenia obwiedniami obu produktów: 0/17 → 17/17. Audyt masek NMT na siatce 1 m z marginesem 32 m: 17/17 PASS, 0 brakujących węzłów przed naprawą.
Sześć nowych JSON w Data/SourceManifests dokumentuje URL, czas pobrania UTC, rozmiar, SHA-256, podstawę wykorzystania i atrybucję. Status przeglądu prawnego zachowano ze źródłowych manifestów projektu.
Zmienione: Data/Plans/d67-etap5/{arkusze,cache,pokrycie,paczki-powiatowe}.csv, PLAN.md, Data/SourceManifests, STATUS.md i dowody zadania. Dane surowe dopisano pod Data/raw/gugik.
Dowody: plan.json i XML skorowidza, weryfikacja.csv (77 plików, także dwie istniejące kopie rastrów), audit.csv i audit.log (17 kafli), budzety.txt (63 PASS), etap5.txt (21 PASS).
Unity, build_world i visual-qa pominięto zgodnie ze zleceniem. Odbiór wizualny pilota 02–03 pozostaje po stronie lidera.
Następny krok lidera przed integracją: git diff --stat d15187556^..codex-gugik-etap5-s25
