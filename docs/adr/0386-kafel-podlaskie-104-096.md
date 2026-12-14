# ADR 0386 — Podlaskie 104-096, pilot DK19

Status proponowany, 2026-12-14. Siatka ADR 0203 (4, −4), EPSG:2180 [785163, 587007, 787211, 589055], kotwica [786187, 588031]. Powiat 2002, gmina 2002143. Wysokość PL-EVRF2007-NH wynosi 155,25 m na kotwicy.

## Decyzja robocza

Prowadzimy trasę DK19 od zachodu na południe. Koniec trasy bialystok-dojlidy-zabludowska [785163, 587932.956] zgadza się z przecięciem osi PBF [785163, 587932.956262] do 1 mm. Południowe przecięcie [785955.673, 587007] prowadzi do podlaskie-104-095. Wschód podlaskie-105-096 i północ podlaskie-104-097 poza osią DK19. Zgodność wysokości, jezdni, dojazdów i kolizji w playerze UNVERIFIED.

Wycinek OSM podlaskie-261108 obejmuje 7 way DK19, 1219,61 m i 26 węzłów. Graf z geometrii i oneway jest silnie spójny. Z 14 bocznych połączeń w badanych klasach wykluczyć dla ciężarówki jednokierunkową drogę 89796629 (access=no, psv=yes). Na osi maxaxleload=11.5, początkowo maxspeed=50, dalej występuje maxspeed:hgv=70. Zachować kierunkowe tagi na 1279979874 i 1279979875. To odczyt danych OSM, bez walidacji relacji zakazów skrętu i profilu pojazdu. © OpenStreetMap contributors, ODbL.

## Wynik offline 14.12.2026

Przyjęto kafel trasowy. Prywatny staging sprawdził SHA 12 plików. NMT 2025 i orto 2024 po 4 arkusze, pokrycie pełne wg coverage.csv. Ingest rozpoznał gotowy indeks i zakończył kodem 1 z instrukcją --offline-index. build_region z tym indeksem przeszedł. Bbox zgodny, NMT 2049² bez braków, orto 8192². Przed generacją brak świata. Plan 17,2996 km i ok. 275 budynków (WORKING_VALUE), po przycięciu graf 17,228118 km, 115 węzłów, 116 krawędzi i 305 budynków.

Centroidy w granicach BDOT10k OT_ADMS_A na tym polu — Kuriany 188, Protasy 77, Halickie 8, Płoskie 5 (wsie), Białostoczek 27 (kolonia). Źródło GUGiK, geoportal.gov.pl.

Obie strony DK19 w grafie mają 18 węzłów i 1219,609 m. Eksport 611 punktów, 1219,9 m. KRTG ma 2 krawędzie jednokierunkowe, 17 z limitami, 0 relacji skrętu. Legalność każdego manewru dla konkretnego zestawu UNVERIFIED. Poza główną składową 6 węzłów i 5 krawędzi (m.in. Zaciszna). Cztery lane_blind_end poza trasą na w1279979871, w264842815, w264845564 i w725622626 do kontroli. Zero podejrzanych par zamknięć, kolizji i przeszkód wizualnych na trasie. Trzy próbki bez nawierzchni poza polem (dwie W, jedna S).

Szew zachodni 8 dróg, 0 FAIL, 0 UWAGA, 2 przejścia. DK19 Z 153,63 m, szerokość 9 m po obu stronach, ΔXY 0. Pozostałe granice bez grafów sąsiadów w tej rewizji, kontrole par UNVERIFIED. Punkty EPSG:2180 w map.log (S 7, N 4, E 1). Oględziny orto i rzutów GLB potwierdzają przebieg DK19, uproszczona geometria pętli przy włączeniu 640500734 wymaga kontroli z poziomu kabiny.
