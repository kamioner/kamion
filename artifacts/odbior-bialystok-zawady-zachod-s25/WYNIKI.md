# Białystok Zawady Zachód — DO POPRAWY

Import Win64 przeszedł. Brakuje przejazdu przez trzy szwy, a wspólny test typologii jest czerwony. Nie zatwierdzać kafla do jazdy na podstawie samego dopasowania grafów.

## Pomiary

| Próba | Przed | Po dodaniu kamer |
|---|---:|---:|
| build_world | [681,2 s](build.log) | [690,2 s](build2.log) |
| Import Win64 Low + High | [64 fragmenty, 33 w korytarzu](import.log) | [64, w tym 33](import2.log) |
| Zasoby High według importera | 181,8 MB | 181,8 MB |
| Ściany terenu powyżej 0,15 m | 0 | 0 |
| lane_blind_end na trasie / poza | 0 / 2 | 0 / 2 |
| High PC clear | [56](clear.png) | [59](po-clear.png) |
| High PC overcast | [56](overcast.png) | [59](po-overcast.png) |

[Trasa](export.log) ma 1073 punkty i 2146 m po zaokrągleniu. Eksport zgodny z route_start.json. [SHA-256 NMT](terrain.log) zgodne z manifestem. [Testy miasta](city.log) 2/2 i [lokalne](seams.log) 2/2. [Cztery pliki budżetowe](budget.log) przed zmianą kamer 76/77. test_typology_0238.py:524 liczy wszystkie regiony, 57 640 rekordów, mediana 1,38 m wobec BASE_M 1,50 m, różnica 0,12 m przy wymaganej poniżej 0,10 m. Lider powinien sprawdzić kalibrację na obecnym zbiorze. Nie zmieniano testu ani stałej.

## Porównanie

Od lewej ortofotomapa GUGiK z 27.05.2024, High clear, High overcast. Źródło danych Główny Urząd Geodezji i Kartografii (www.geoportal.gov.pl), otwarte dane PGiK art. 40a. Szczegóły w research/refs-bialystok-zawady-zachod/manifest.csv. Kamery perspektywiczne, przybliżony zasięg WORKING_VALUE. Północ u góry.

![O21](para-O21.png)

O21. Widać skrzyżowanie bez ronda i zakrzywiony wlot północny. W grze mniej drzew i brak wyraźnego ciągu pieszego po wewnętrznej stronie łuku. [Widok z drogi](O21.png) patrzy już za skrzyżowanie.

![O22](para-O22.png)

O22. Ramiona rozdzielone, lecz na granicy widać ostre uskoki obrysu asfaltu i urwane linie. Zweryfikować po załadowaniu DK8. Porównać pas drzew po zachodniej stronie łuku i położenie zjazdu. [Widok z drogi](O22.png).

![O38](para-O38.png)

O38. Skośny przebieg Lodowej i wlot Sopelkowej czytelne. Zapory ograniczają oba końce krótkiego odcinka. [Znak zasłania środek kadru](O38.png). Sprawdzić ciągłość chodników z sąsiadami.

## Integracja dla codex-bialystok-integ2-s25

Kafel pozostaje kandydatem w build_regions.bialystok-full.json. Po włączeniu scen odświeżyć katalog i menu, zweryfikować i aktywować trzy wpisy z Data/Streaming/route_links.bialystok-candidates.csv w YAML i eksporcie runtime. W aktywnych route_links brak wpisów. [Porównanie końców osi](seams.log) wykazało zgodność way, XY i flag oneway przy odległości 0 m dla 4 par z Bacieczkami Północ (W), 4 z Maczka (S) i 5 z dk8-wasilkow-01 (E).

1. W playerze przejechać od Maczka Lodową przez Bacieczki Północ i wrócić zachodnim wlotem na ciąg do DK8. Lodowa i Sopelkowa poza główną składową, zgodnie z ADR 0375. Nie dodawać skrótu.
2. Sprawdzić otwieranie zapór 204927487 i 99899724, oba dozwolone kierunki łącznic, kolizje na końcu trasy 0,481 m poza E i trzy przejścia przekroju z ADR 0375. Wyjaśnić lane_blind_end na 99900627 i 562326330.
3. Przejazd, wysokości styków w fizyce, legalność manewrów, FPS i działka UNVERIFIED. VQA wykonano w edytorze Win64 na pojedynczym kaflu. Brak zdjęcia asphalt_detail_photo, importer pominął wariant opcjonalny.

Zmiana regionu ograniczona do control_cameras_place.authored.json (3 dodatkowe kamery). Geometria bez zmian. Generacja i import w prywatnej kopii lab w artifacts. Przy integracji odtworzyć generated/control_cameras.json przez build_world. Pełne PNG w katalogach clear, overcast, po-clear, po-overcast w kopii dowodów poza Git. Slot heavy zwolniony.
