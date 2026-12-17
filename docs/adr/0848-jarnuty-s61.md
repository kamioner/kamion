# ADR 0848 — Jarnuty, podlaskie-062-098

Stan częściowy. Karta 462, siatka ADR 0203 (-38, -2). Generacja według ADR 0166 z prywatnego indeksu offline. Zachowujemy pin NMT 2025 i puste overrides. Parametry kamer są WORKING_VALUE.

## Wybór przejazdu

Start na drodze lokalnej od N (700331.877, 593151), koniec na S (700002.845, 591103). Graf daje 17 węzłów, eksport 2488 m. Kontrola bryły 1,2 m na stronę i 0,35–3,8 m nad nawierzchnią nie wykryła przeszkód ani luk. To wynik dla wygenerowanej geometrii. Znaki i przejazd zestawu w playerze pozostają UNVERIFIED.

S61 i DK63 współdzielą jezdnie. Nie ma łącznika do lokalnej sieci w polu. Nie łączyć dróg na różnych poziomach ani otwierać serwisowej 1178348554 (access=no, emergency=yes). Na północ prowadzi szew S x=700173.045 do N x=699156.373. Na południe prowadzi W y=593135.299 do S x=700156.166. Zachodni sąsiad jest konieczny do sprawdzenia drugiego kierunku.

## Blokada odbioru osi

Pierwszy build wykazał kolizje krawężnika i bariery pod wiaduktem w obu kierunkach. Do sprawdzenia przez lidera profil wysokości i kolidery w rejonie (699335, 592520), także beton przy początku trasy na północ. Nie zmieniano rzędnych bez pomiarów. Powtórzyć oba eksporty i route_obstacles po korekcie. Nie uznawać testu lokalnego za odbiór S61. Sprawdzić również lane_blind_end na w1086543105 poza trasą.

Porównanie z sąsiadami i odbiór Win64 oczekują. Dowody w artifacts/tile-podlaskie-062-098-s25/WYNIKI.md.
