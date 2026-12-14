# Kolno • etap 2 • 14.12.2026

Od zera do 17 zdjęć, 1 mapy, 8 wariantów zabudowy i 3 adresów przemysłowych. Zmienione pliki w research/podlasie/kolno to 01–15 oraz 31–32.jpg, attribution.csv, typologia.csv, mapa.py, mapa.png i WYNIKI.md. W repo także STATUS.md i docs/LICENSES.md.

![Drogi i adresy w Kolnie](mapa.png)

## Przejazd przez kafel

- DK63 od strony Pisza prowadzi przez Wojska Polskiego, plac Wolności i Księcia Janusza I w stronę Łomży. Zachować rondo Jana z Kolna (OSM way 292658152, zdjęcie 06 pokazuje obwiednię, strzałki i niskie nasadzenia) oraz rondo św. Jana Pawła II (620286873 i 1185668670). Most na Księcia Janusza I ma ID 722938037.
- DW647 Łyse – Stawiski omija centrum od południa i wschodu. [Otwarcie 30.04.2026](https://www.gov.pl/web/uw-podlaski/otwarcie-obwodnicy-kolna). W grze prowadzić tranzyt po łuku między rondami przy Mickiewicza, DK63 i wylocie wschodnim. Most 1292666238. Odcinki Mickiewicza nadal mają ref=647 w OSM. Dla mleczarni zostawić dojazd od zachodniego ronda. Osobną [obwodnicę DK63](https://umkolno.pl/wiadomosc/trwaja-intensywne-prace-przy-budowie-obwodnicy-kolna-w-ciagu-drogi-wojewodzkiej-647-stawiski-lyse/pdf) traktować jako projekt.
- [Wycinek OSM](https://api.openstreetmap.org/api/0.6/map?bbox=21.875,53.375,21.985,53.432) zawiera 6115 obiektów way, w tym 1324 z highway. Na węzłach, drogach i relacjach 0 kluczy zaczynających się od maxweight, maxheight lub hgv. Tonaż, skrajnia i dopuszczenie ciężarówek UNVERIFIED. Mapa służy do projektowania gry. Zapisz XML jako wide.tmp obok mapa.py i uruchom skrypt przez wgpy.cmd w tym katalogu. Kolor dróg wynika z ref. © OpenStreetMap contributors, [ODbL](https://www.openstreetmap.org/copyright).
- S oznacza stacje przy Wojska Polskiego 75 i 51 (węzły 2961949773 i 2963338548). Dodatkowo budynek stacji 532748563 przy A. Dostęp dla zestawów, parking TIR i publiczny dostęp do stacji przy A pozostają UNVERIFIED.

## Zlecenia

Litery wskazują adresy. Rodzaje ładunków i stanowisk to propozycje gry. Nazwy i logotypy zastąpić fikcyjnymi.

| Punkt i źródło adresu | Zadanie | Manewr do sprawdzenia |
|---|---|---|
| A [Kolejowa 1](https://agrocentrum.pl/kontakt/) • 3458560417 | zboże na przyjęcie, pasza luzem na wyjazd | przejazd pod zasobnikiem, sprawdzić wysokość łącznika ze zdjęcia 01 i aktualność produkcji pod adresem spółki |
| B [Mickiewicza 34](https://mlekpol.com.pl/index.php/kontakt/zaklady/) • 3458565207 | cysterna z mlekiem, odbiór chłodnią | rozdzielić rozładunek płynów od cofania pod dok magazynu |
| C [Wojska Polskiego 56](https://zmkolno.pl/kontakt/) • 11294019494 | dostawa stali, odbiór skrzyń z częściami | boczny rozładunek na placu, wyjazd na DK63 |

## Wskazówki dla lidera

W typologia.csv wysokości to wartości robocze brył bez kominów i silosów. Pierwszeństwo mają LoD2 i funkcja BDOT10k wg docs/WORLD_GENERATION.md. Zdjęcia 03 i 12–13 pokazują zieleń, 04–05 granicę pól i zabudowy, 07 przewody i chodnik, 10–11 podwórza oraz parkowanie. Widoki z wieży częściowo się pokrywają. Nie wyprowadzać z nich udziału klas. Licencje i SHA-256 w attribution.csv. Zdjęcia pobrano bezpośrednio z Commons.

Dowody obejmują obejrzaną mapę PNG i testy.txt (77 zaliczonych w 165,48 s, cztery wskazane moduły GIS). Bez Unity, visual-qa i zmian generatora świata. Brakuje potwierdzonych zdjęć nowej obwodnicy, wiaduktów, baz, stacji i parkingów TIR. Następny krok dla lidera to sprawdzenie bram A–C, placów, ramp i promieni skrętu na ortofoto GUGiK oraz znaków w aktualnych zdjęciach terenowych przed ustawieniem tras.
