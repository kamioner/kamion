# ADR 0386 — Podlaskie 104-096, pilot DK19

Status proponowany, 2026-12-14. Siatka ADR 0203 (4, −4), EPSG:2180 [785163, 587007, 787211, 589055], kotwica [786187, 588031]. Powiat 2002, gmina 2002143. Wysokość PL-EVRF2007-NH pozostaje UNVERIFIED.

## Decyzja robocza

Prowadzimy trasę DK19 od zachodu na południe. Koniec trasy bialystok-dojlidy-zabludowska [785163, 587932.956] zgadza się z przecięciem osi PBF [785163, 587932.956262] do 1 mm. Południowe przecięcie [785955.673, 587007] prowadzi do podlaskie-104-095. Wschód podlaskie-105-096 i północ podlaskie-104-097 poza osią DK19. Zgodność wysokości, jezdni, dojazdów i kolizji na wszystkich czterech szwach UNVERIFIED.

Wycinek OSM podlaskie-261108 obejmuje 7 way DK19, 1219,61 m i 26 węzłów. Graf z geometrii i oneway jest silnie spójny. Z 14 bocznych połączeń w badanych klasach wykluczyć dla ciężarówki jednokierunkową drogę 89796629 (access=no, psv=yes). Na osi maxaxleload=11.5, początkowo maxspeed=50, dalej występuje maxspeed:hgv=70. Zachować kierunkowe tagi na 1279979874 i 1279979875. To odczyt danych OSM, bez walidacji relacji zakazów skrętu i profilu pojazdu. © OpenStreetMap contributors, ODbL.

## Warunki odbioru

Wymagany wpis Region i prywatne wejścia. Sąsiad przypina NMT 2025. Przed przypięciem potwierdzić komplet arkuszy, SHA i brak NoData. Sprawdzić trasę w obu kierunkach w generatorze i playerze według ADR 0166 oraz PERFORMANCE_BUDGETS. Nie ekstrapolować kosztów do czasu pomiaru.
