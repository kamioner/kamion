# Bacieczki Północ — DO POPRAWY

ADR 0374. Kafel przeszedł import i kontrolę grafów. Odbiór jazdy Win64 pozostaje otwarty. Brak aktywnych połączeń w Data/Streaming/route_links.yaml. Wszystkie cztery pary w route_links.bialystok-candidates.csv mają status UNVERIFIED. Nie wykonano przejazdu przez szwy.

## Wyniki przed i po scaleniu main

- [Poprzedni zestaw](offline.log) 572 PASS, 1 FAIL mediany BASE_M. [Powtórka](retest.log) obejmowała sześć plików, 100 PASS i 1 FAIL. Zielone budget_0221, typology_0238, world_v31, hero_bridge i bialystok_seams_s25. W test_bialystok_full.py:35 pierwszy rozjazd CSV to Antoniuk–Bema. Eksporter oczekuje pustej ostatniej kolumny. Zestawy różnią się zakresem.
- [Staging](stage.log), [teren](region.log), [build_world](world.log), [eksport](export.log) i [import Win64](import-result.txt) z poprzedniego WIP w prywatnym o/. Build 580 s, trzy lane_blind_end poza trasą. Import OK Low+High, 64 fragmenty, 11 w korytarzu. Log o/artifacts/logs/import-region-*.log zawiera też DirectoryNotFoundException dla zasobów edytora. VQA wykonano przez krótki alias do tej kopii. Nie przebudowano jej z kodu po merge.
- [Przed](graph.log) 19/20, [po](graph-after.log) 20/20. [Pomiary](szwy.csv) potwierdzają XY i OSM way dla E Zawady Zachód 4/4, S Kleeberga 10/10, N Leńce 5/5, W Dobrzyniewo 1/1 (wcześniej 0/1). Maksymalna różnica z_terrain wynosi 0 m w zapisanej precyzji. Pomiar nie obejmuje nawierzchni ani kolizji.
- Trasa 1034,06 m, 518 próbek. Końce wystają za E o 1,591 i 1,044 m. Oba wymagają sąsiada.

## Obrazy High Win64

[Clear](clear.log) i [overcast](overcast.log) po 55 PNG 2340 × 1080 w o/clear i o/overcast. Poniżej 13 kamer perspektywicznych w obu pogodach. Brak osobnego ortho_tile. Bez lokalnych zmian wizualnych, jeden stan świata. Nie ma drugiej serii po poprawkach.

![Clear po lewej i overcast po prawej](high.jpg)

Kolejność od góry odpowiada tabeli, dalej edge-east, west, north, south. [Skrypt](pary.ps1) odtwarza lokalne zestawienia JPG z ortofotami GUGiK po lewej. Pliki noszą nazwy kamer. Ortofoto służy do oceny okolicy z góry, nie stanowi widoku z tej samej kamery. Źródła i ograniczenia w [manifeście](../../research/refs-bialystok-bacieczki-polnoc/manifest.csv). Ze względu na LEGAL_REVIEW_REQUIRED w Git zapisano wyłącznie planszę gry. Zdjęcia M są poza polem.

| Kamera | Ref | Obserwacja |
|---|---|---|
| lodowa-east-seam | O01 | Widać zebrę i znak, naczepa zasłania lewą stronę. Drugiej zebry i czerwonego przejazdu nie da się potwierdzić. |
| route-s0173 | O03 | Widoczny koniec zwartej zabudowy i otwarty teren. |
| lodowa-osowicze | O04 | Domy po lewej, osobny ciąg po prawej. |
| route-s0518 | O06 | Ciąg oddzielony trawą. Zjazd polny wymaga bliższej kontroli. |
| route-s0864 | O07 | Nie potwierdzono obu przystanków. |
| osowicze-east-seam | O10 | Łuk i osobna droga widoczne, na jezdni zapora w obu pogodach. |
| kleeberga-szyszkowa | O21 | Zabudowa przy obu stronach ulicy, wyraźna granica nawierzchni. |
| spacerowa-west-seam | O29 | Wąska droga między zabudową a otwartym terenem. |
| lence-north-seam | O30 | Rozwidlenie i zapora na wprost. |

## Dla codex-bialystok-integ2-s25

1. Odświeżyć wspólny CSV przez scripts/export-bialystok-seams.py i powtórzyć test_bialystok_full. Sprawdzić dostępność sąsiadów w katalogu, menu i buildzie.
2. Zweryfikować i włączyć publiczne portale w route_links. Pozostawić prywatny wjazd 222579337 zamknięty. Przejechać w obu kierunkach oba końce E oraz dostępne S, N i W. Sprawdzić streaming, kontakt kół i zapory S 552414357 oraz 707108023.
3. Powtórzyć kadr Lodowej po przestawieniu zestawu i sprawdzić oznakowanie. Nie korygowano overrides na podstawie zasłoniętego widoku.
