# Leńce • research 2 • 12.12.2026

**Cel lokalny niezrealizowany.** Zdjęcia uliczne z pola 0 → 0 z wymaganych 30. Manifest 35 → 40 unikalnych ID. Zachowano 35 okien orto, dodano 5 obejrzanych PNG spoza pola, wszystkie ścieżki sprawdzone. Opisy, autorzy, licencje i URL w [pakiecie](../../research/refs-bialystok-bacieczki-lence/README.md) i manifest.csv. Zmieniono też lokalny STATUS.md. Dowody i skrypty w katalogu raportu.

## Pokrycie

- EPSG:2180 jak w regions.py. Obwiednia WGS84 zachód, południe, wschód, północ 23.086097, 53.187696, 23.118442, 53.207120. Mapillary Graph /images 0, także dla 23.07,53.174,23.134,53.218. Kontrola 23.15,53.12,23.17,53.14 zwróciła 10 przy limicie 10. Panoramax api.panoramax.xyz/api/search dla obwiedni 0 features.
- KartaView /2.0/photo/ przy 774103 / 599484 w promieniu 500 m zwróciło 0. Dodatkowo 16 środków kwadratów 512 m, promień 500 m, 16 pustych list przy HTTP 200 i apiCode 600 (kv.txt). Wyniki dotyczą zapytań w dniu badania.
- Flickr search z filtrem 4,5,9 oraz Openverse images by,by-sa,cc0. Frazy Leńce, Lence Bialystok, Leńce Dobrzyniewo, Nowe Aleksandrowo, Kolonia Leńce, Podleńce, Leńce Podlaskie. Flickr zwracał m.in. obce homonimy, brak potwierdzonej lokalizacji w polu. Z Openverse zweryfikowano pięć zdjęć krajobrazu i posesji w Commons. Najbliższe R2-05 ma E 771956, ok. 919 m na zachód od granicy. Nie potwierdzają wjazdów.
- Testy przez wgpy.cmd, test_budget_0221, test_typology_0238, test_world_v31, test_hero_bridge — 77 zaliczonych, tests.txt. Bez zmian generatora i regionu, bez Unity, build_world i VQA. ADR 0382 nie znaleziono w gałęzi.

Lider powinien pozostawić kafel jako kandydata kontekstowego i pozyskać lokalne ujęcia L26 oraz L10 według README przed decyzją o trasie. Brak podstaw do zatwierdzenia zleceń.
