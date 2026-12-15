# ADR 0477 — Augustów, południowe obrzeże, podlaskie-092-136

15.12.2026 • karta 92 • decyzja GIS, odbiór Win64 oczekuje.

## Przebieg kontrolny

Zgodnie z ADR 0203 i 0166 wybieramy DK8 Białostocką W–S. Na 848,261 m OSM 70991485 ma dwa pasy, 60 km/h i limit 11,5 t/oś. W obu kierunkach graf przechodzi przez 6 węzłów. Brak danych potwierdzających skrajnię i dopuszczenie konkretnego zestawu. DK16 łączy się z kartą 91, ale ma 8 t/oś i na 301,108 m limit 14 t (1085382100 i 209239605). Nie prowadzić tędy cięższego zestawu. DW664 ma jednokierunkowe łącznice. Nie dopisujemy brakujących ograniczeń na podstawie domysłów.

## Dane i zabudowa

EPSG:2180, pole (-8,36), kotwica 761611 669951 121,21 m PL-EVRF2007-NH. GUGiK BDOT10k 2001, NMT 2025 i orto 2024, OSM podlaskie-261108 © OpenStreetMap contributors ODbL. Indeks offline i źródła w manifestach regionu. Z sześciu porównań BDOT–orto wybrano blok przy 761030 670416. Obrys L, funkcja mieszkalna wielorodzinna i pięć kondygnacji z BDOT, płaski dach widoczny na orto. Kremowy tynk wg typologii Augustowa 17 jest WORKING_VALUE. Brak potwierdzenia koloru szczytów. Przy 762113 670474 orto pokazuje plac budowy, zachowujemy obrys z BDOT bez stylizacji.

## Konsekwencje

Szew N z kartą 91 wymaga odbioru 3D, szwy W, E i S wymagają także porównania grafów. Obie końcowe próbki bez nawierzchni leżą poza rdzeniem. Sprawdzić ciągłość DK8 z 091-136 i 092-135, drogę 278058129 przy północnej granicy oraz kamerę roundabout_01_above. Szczegóły w artifacts/tile-podlaskie-092-136-s25/WYNIKI.md.
