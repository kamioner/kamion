# Hajnówka · etap 2 · research-podlasie-hajnowka-s25

Stan na 14.12.2026. Od pustego katalogu do 25 zdjęć, 25 wpisów licencyjnych, 8 wariantów zabudowy, jednej mapy OSM i 5 kandydatów na zlecenia. Materiały w research/podlasie/hajnowka. README.md opisuje korytarze, identyfikatory OSM i metodę liczenia. Bez zmian generatora i gry.

![Hajnówka i cele kursów](mapa.png)

© [współtwórcy OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL. Najpierw proponuję kurs z Bielska do C przez Górną i Wrzosową. [Powiat potwierdza połączenie DW689 z DW685](https://samorzad.gov.pl/web/powiat-hajnowski/wojewoda-podlaski-jacek-brzozowski-z-wizyta-w-powiecie-hajnowskim). Drugi wariant prowadzi od Narwi do A i B. W centrum obie DW współdzielą odcinek. Wykluczyć [fragment Zina](https://www.openstreetmap.org/way/46836761) z hgv=no. Poza tym znaleziono trzy tagi dotyczące braku oznakowania, zero liczbowych limitów masy lub wysokości. Przed trasowaniem sprawdzić szczególnie wiadukt nad Bielską.

## Miejsca do zleceń

Wszystkie adresy w Hajnówce. Nazwy podmiotów wyłącznie do identyfikacji źródeł. W grze stosować fikcyjne firmy. Kolumna manewru to projekt misji, fizyczne rampy, bramy i dopuszczenie zestawu pozostają UNVERIFIED.

| Mapa i obrys OSM | Zakład i źródło adresu | Ładunek w grze | Proponowany manewr |
|---|---|---|---|
| A [145421882](https://www.openstreetmap.org/way/145421882) | [Gryfskand, zakład nr 3](https://gryfskand.pl/), Białostocka 1 | odbiór węgla aktywnego na paletach | załadunek bokiem przy hali, bez cofania na DW |
| B [453421209](https://www.openstreetmap.org/way/453421209) | [Buduj.pl, materiały budowlane](https://buduj.pl/kontakt/), Białostocka 54 | dostawa płyt izolacyjnych | wózek na placu, otwarcie kurtyny |
| C [174547582](https://www.openstreetmap.org/way/174547582) | [Okręgowa Spółdzielnia Mleczarska](https://www.gov.pl/attachment/0bb97443-761b-479a-8dd7-00acc84f36bd#page=4), Warszawska 108 | przywóz mleka lub odbiór [nabiału](https://osmhajnowka.pl/dla-biznesu/partner-dla-handlu/) | oddzielić stanowisko cysterny od rampy chłodni |
| D [185716144](https://www.openstreetmap.org/way/185716144) | [Runo](https://runo.pl/contact-us/), Białowieska 40 | dostawa suszu, odbiór kartonów herbat | cofanie pod zadaszoną bramę magazynu |
| E [453116968](https://www.openstreetmap.org/way/453116968) | [Zakłady Maszynowe Hamech](https://hamech.pl/kontakt), Armii Krajowej 3 | dostawa stali, odbiór maszyny | platforma ustawiana wzdłuż hali |

Nie zakładać stałej wysyłki mebli bez aktualizacji profilu fabryki po [komunikacie miasta o reorganizacji](https://www.hajnowka.pl/aktualnosc/komunikaty/8091-informacja-grupy-forte-sa-dotyczaca-zmian-organizacyjnych-w-fabryce-w).

## Dowody i ograniczenia

- Mapa PNG obejrzana, źródło i skrypt w katalogu research. Fotografie wybrane po przeglądzie miniatur. 25/25 JPEG przeszło kontrolę odczytu, unikalności SHA-256 i pól attribution.csv. Licencje CC0, CC BY lub CC BY-SA. Bez NC/ND.
- testy.txt — 77 passed in 155.88s. Uruchomiono test_budget_0221.py, test_typology_0238.py, test_world_v31.py i test_hero_bridge.py przez wgpy.cmd.
- Brak potwierdzonych ujęć bazy transportowej, stanowiska paliwowego dla TIR i wiaduktu nad Bielską. Most LK52 to osobna referencja konstrukcyjna. Wysokości metryczne WORKING_VALUE. Bez Unity, build_world i porównania renderów.
- Lider przed integracją powinien zestawić obrysy A–E z ortofoto GUGiK i LoD2, sprawdzić bramy, geometrię placów i skrajnię, a następnie zapisać zweryfikowane odstępstwa jako authored_overrides.
