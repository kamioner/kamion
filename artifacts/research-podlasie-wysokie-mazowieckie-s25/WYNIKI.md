# Wysokie Mazowieckie • etap 2 • 14.12.2026

Materiały znajdują się w [katalogu badań](../../research/podlasie/wysokie-mazowieckie/README.md). Najpierw warto zbudować zachodni objazd i mleczarnię. Zestaw 39, 41, 28 i 34 pozwala rozdzielić halę, zbiorniki i komin. Kadr 40 daje odniesienie dla zestawu ciężarowego. Zdjęcia z 2011 r. poprzedzają [otwarcie małej obwodnicy](https://www.gov.pl/web/uw-podlaski/otwarcie-tzw-malej-obwodnicy-wysokiego-mazowieckiego).

![Mapa OSM](mapa.png)

| Wynik | Przed | Po |
|---|---:|---:|
| Unikalne JPEG z autorem, licencją i SHA-256 | 0 | 24 |
| Obiekty w rejestrze OSM | 0 | 75 |
| Warianty typologii | 0 | 16 |
| Adresy zleceń | 0 | 3 |

Przed rozpoczęciem brak katalogu miasta. Po przeglądzie 24/24 JPEG i mapy PNG. Licencje [w CSV](../../research/podlasie/wysokie-mazowieckie/attribution.csv) obejmują 22 CC BY-SA 3.0, jedną CC BY-SA 4.0 i jedną CC BY 3.0. [Arkusz podglądowy](kadry.jpg) zawiera pomniejszenia z numerami odpowiadającymi CSV, prawa do poszczególnych zdjęć według CSV. Mapa i rejestr © OpenStreetMap contributors, ODbL 1.0.

DK66 przez Zambrowską i 1 Maja, DW678 przez Warszawską. Zachodni łuk al. Samorządu Terytorialnego łączy się z al. Niepodległości. W wycinku OSM odczytano 22 odcinki z maxweight, 31 z maxaxleload, 3 kierunkowe hgv=no i 0 wpisów maxheight. Skrajnia UNVERIFIED.

## Zlecenia do prototypu

- A · [Ludowa 122](https://mlekovita.com.pl/oddzialy) — przyjęcie mleka z cysterny, osobny dok dla chłodni.
- B · [Długa 101](https://www.rolteks.com.pl/) — skład budowlany, boczny rozładunek palet.
- C · [Szpitalna 5](https://www.openstreetmap.org/way/282476778) — dostawa pralnicza mniejszym autem na zaplecze.

Adresy potwierdzone. Rampy i manewry to propozycje. Przed włączeniem zleceń lider powinien zweryfikować bramy na ortofoto GUGiK i sprawdzić znaki B-5 na dojazdach. Potrzebne dodatkowe zdjęcia DK66, rond, wiaduktów, bazy przewoźnika, stacji i parkingu TIR, bloków oraz domów. Tabela obejmuje 472 opisane obrysy. Wysokości w metrach, dachy i barwy pozostają WORKING_VALUE do weryfikacji LoD i BDOT10k.

Zmieniono STATUS.md, dodano README.md, mapa.py, mapa.png, osm.csv, typologia.csv, zdjecia.py, attribution.csv i JPEG w katalogu miasta oraz ten raport z dowodami. [Testy GIS](testy.txt) obejmują test_budget_0221, test_typology_0238, test_world_v31 i test_hero_bridge. Wynik 77/77. Bez Unity, renderów High, zmian generatora świata, push i scalania.
