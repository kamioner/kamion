# ADR 0999 — Przekroje tras ofert w D94

Status proponowany, 24.12.2026. Powiązane ADR 0095, 0233, 0275, 0301 i 0306.

## Powód

Na w257355873 i w249740771 9 m występuje lokalnie. Podstawowy przekrój ma 11,5 m.
Sumowanie całych krawędzi o niskim minimum zawyża długość przewężeń.
Szerokość na dojazdach ogranicza też tor przez skrzyżowanie, nawet gdy odległość od budynku pozwala poszerzyć prostą.

## Decyzja

- Zakres to zamknięta lista krawędzi pięciu ofert z pomiaru s25. Wpisy w overrides.yaml wskazują pełne identyfikatory edge. Po zmianie grafu lub tras ponowić pomiar i sprawdzić overrides_stale.
- Na zachodnich jezdniach Maczka i Kleeberga lane_edges i center_offset opisują ortofoto GUGiK przed snapshotem widening_clearance. Odległości od lewej krawędzi wyznaczono z median po odrzuceniu przekrojów z inną liczbą wykrytych pasów. Podział reszty na równe opaski jest WORKING_VALUE. D94 nadal chroni rzeczywistą medianę.
- Przy włączonym D94 offer_route ustala minimum 3,25 m dla dwóch pasów dwukierunkowych i 3,00 m dla jednokierunkowych (WORKING_VALUE). Wzrost obejmuje zwykły dodatek D94. Nie zmieniamy klasy ani liczby pasów w grafie. Przy rozwidleniu taper_forks ogranicza zwężenie. Gdy po wygładzeniu brakuje miejsca, lane_layout i oznakowanie zaczynają kolejny pas dopiero po uzyskaniu pełnej szerokości. Standardowe seam_taper nadal uzgadnia przekrój na granicy.
- offer_clearance_m to limity w metrach od nieposzerzonej krawędzi, lewa i prawa strona w kierunku krawędzi. null pozostawia limit wyznaczony przez sąsiada. Wpisy oparto na pomiarze obrysów i próbach toru. Przecięcie z linią bramy nie wyklucza poszerzenia. Nie ma globalnego automatycznego detektora bram.
- Na w967906969 offer_taper_end wygasza dodatkowy przyrost szerokości i przesunięcie osi między 75% a 85% długości (WORKING_VALUE). Zwykłe D94 przy węźle pozostaje. Na dojeździe do n2292951691 pełne poszerzenie powodowało dwa lane_blind_end, dlatego odtworzono wcześniejszy przekrój.
- curve_widen obejmuje wskazane L/D z dotychczasowym limitem D94, ochroną skrzyżowań i granic kafla oraz dostępnym miejscem po obu stronach. gameplay_widen_limited_m opisuje niezrealizowany wzrost całej jezdni. offer_curve_shortfall_m to oszacowanie niedoboru dla pasa w etapie łuków, przed końcowym dopasowaniem. Brak pola nie stanowi dowodu przejezdności.

## Weryfikacja

Prywatne buildy dw669-wiadukt i dw669-bacieczki, porównanie sieci na dziewięciu kaflach, testy test_offer_width_0999 i test_road_widen_0306. Dowody i ograniczenia w artifacts/codex-szersze-drogi-s25/WYNIKI.md. Przed integracją pozostałych kafli wymagana ocena geometrii skrzyżowań i toru na gotowych siatkach. Pełny przejazd pięciu kursów pozostaje UNVERIFIED.
