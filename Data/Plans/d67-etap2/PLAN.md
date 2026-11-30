# Etap 2 · DW678 od Krywlan przez rejon Markowszczyzny do Łupianki Starej

Decyzja właściciela z 30 listopada 2026 r. Do kolejki po etapie 1 wchodzi 13 komórek EPSG:2180 po 2048 × 2048 m. Oś syntezy liczy 23,45 km. Pierwsze 1,043 km leży w Krywlanach, kolejne 1,270 km w komórce etapu 1 (-1,-3), a około 21,14 km w nowych komórkach. Liczba definicji w rejestrze rośnie z 69 do 82. Zestaw scen obejmuje d67-full, wspólny dw669-wiadukt oraz dw678-01…13. Pozostałe sceny etapu 1 są niezależne od tego przejazdu.

## Kolejność i odbiór szwów

[queue.csv](queue.csv) ustala kolejność od węzła Wiadukt. [szwy.csv](szwy.csv) podaje 14 przecięć osi z granicami, wraz z wejściem z Krywlan w kafel DW669. Wspólny kafel ma już własną trasę kontrolną DW669. Dla DW678 trzeba w nim przetestować przejazd od krawędzi wschodniej do południowej. Na węźle potwierdzić kierunki jezdni i łącznic. Synteza używała grafu nieskierowanego. Oś planistyczna i jej punkty via służą do doboru kafli; trasę kierunkową należy odebrać po imporcie w obu kierunkach.

Meta leży wewnątrz dw678-13, w punkcie (757689,82; 581964,23). Oś kończy się 337 m od punktu miejscowości użytego w syntezie. Dojazd do konkretnej bramy wymaga osobnego odbioru. Przedłużenia do Łap i Wysokiego Mazowieckiego pozostają poza zakresem tej kolejki.

## Dane przed pierwszą falą

[arkusze.csv](arkusze.csv) przypisuje do kafli godła 1:5000 wyznaczone z siatki geograficznej dla bboxu z marginesem 32 m (WORKING_VALUE). Po deduplikacji występuje 27 godeł dla każdego produktu. Lokalny cache zawiera po jednym, do pozyskania pozostaje po 26 NMT i ortofoto. Potwierdzić dostępność, rocznik, układ wysokościowy NMT i NoData w indeksie GUGiK przed pobraniem. [pokrycie.csv](pokrycie.csv) mierzy część powierzchni kafla pokrytą prostokątami lokalnych rastrów. Tylko dw678-01 ma pokrycie częściowe (30,23% NMT i 30,25% ortofoto).

[paczki-powiatowe.csv](paczki-powiatowe.csv) uwzględnia także zasięg far-field ±4200 m. BDOT10k, LoD1 2024 i LoD2 2017 dla 2002 i 2061 są lokalne. Pozyskać wszystkie trzy produkty dla 2013 przed dw678-10 (tło); dw678-13 obejmuje powiat również wewnątrz kafla. Zweryfikować aktualność brył w otoczeniu nowych zakładów.

## Zlecenia do rozpoznania

| Proponowana rola | Źródło OSM i punkt EPSG:2180 | Odbiór |
|---|---|---|
| Załadunek magazynowy w rejonie węzła | warehouse w1215425759 (776194, 589689) | Ustalić bramę, stronę dojazdu i wyjazd z naczepą. |
| Dostawa do zakładu przy trasie | works n5250143527 (769723, 584280) | Sprawdzić łącznik od DW678, ograniczenia i plac rozładunku. |
| Dostawa zaopatrzenia w rejonie mety | fuel n2411234821 (757305, 581753) | Zweryfikować dostęp dostawczy i miejsce manewru, uniknąć postoju na DW. |

Punkty to propozycje z pomiaru POI w buforze, z dostępem HGV oznaczonym UNVERIFIED. Nazwy i identyfikacja wizualna firm w grze powinny być fikcyjne.

## Źródła i odtworzenie

Oś i POI pochodzą z artifacts/codex-road-synthesis-s25/pomiary.json (DW678). Porównanie dłuższego wariantu zawiera artifacts/codex-road-dw-local-s25/WYNIKI.md. OSM © OpenStreetMap contributors, ODbL 1.0, wyciąg podlaski z 8 listopada 2026 r. Granice powiatów według lokalnego PRG. Generator artifacts/codex-etap2-plan-s25/plan.py odtwarza definicje i tabele w tym worktree przez wgpy.cmd. Wysokości kotwic wyznaczy NMT.

Po dostarczeniu danych rozpocząć od dw678-01 i szwu z Wiaduktem. Odbiór fali wymaga przejazdu zestawem i porównania PNG High clear/overcast po obu stronach szwu, w dalszej kolejności także na obiektach inżynierskich. Czas budowy i wydajność nowych scen pozostają UNVERIFIED.

## Ograniczenia ciężarowe

[hgv.csv](hgv.csv) zawiera 11 wpisów dla 9 obiektów z lokalnego PBF. Przeszukano drogowe ways i węzły w odległości do 100 m od osi (WORKING_VALUE), także tagi warunkowe z rodzin maxheight, maxweight i hgv. Odległość 0 m oznacza styk geometrii; droga boczna może przecinać oś na innym poziomie. Dwa takie miejsca wymagają identyfikacji odnogi i kierunku: w195465532 z maxweight=10 oraz w617685036 z hgv=no i maxweight=3.5. Oba obiekty bez ref. Na dojazdach są też trzy punkty maxheight (1,5 m, 2 m i 2,5 m). Dla zestawu o większych parametrach wykluczyć odpowiednie odnogi przy planowaniu zlecenia, aż do sprawdzenia bramy i oznakowania. Relacje skrętów i bieżące znaki pozostają UNVERIFIED. Osobny limit 10 t opisywany w pomiarze Roszek i Kruszewa dotyczy dalszego przebiegu w kierunku Wysokiego Mazowieckiego.
