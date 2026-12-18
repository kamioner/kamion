# ADR 0934 — Podlaskie 073-076, kontrola DK63

Propozycja do odbioru. ADR 0166 i 0203. Karta 548, siatka (-27, -24).

Trasa kontrolna S → E. Oba kierunki przechodzą --check-route po pięciu węzłach. OSM 261108 wskazuje maxaxleload=10 na obu odcinkach, 50 km/h na 341624226 i maxspeed:hgv=70 na 341624228. Brak relacji zakazu skrętu, tagów budowy i zakazu hgv na badanych drogach. Aktualne znaki i dopuszczenie konkretnego zestawu UNVERIFIED.

## Szwy EPSG:2180, Z terenu PL-EVRF2007-NH

- S (723140.729, 546047, 121.27), 341624226, poza planem. Uzgodnić start i zamknięcie.
- E (723723, 547293.775, 123.26), 341624228, karta 547. Przed otwarciem porównać NMT 2025 z 2018 i uzupełnieniem 2025 po stronie E, nawierzchnię, kierunki i zapory. Dwie próbki trasy bez podłoża są poza polem o 1.294 m na S i 1.550 m na E.
- W i N bez portali grafu. Nie oznacza to braku dróg w terenie.

## Dojazdy

Droga 393060121 włącza się w n1130387665. Na ortofoto biegnie dalej za końcem n1130438624. Zweryfikować pełny wyciąg po stronie mazowieckiej przed uzupełnieniem. Dojazd 796274152 łączy się w n7447022523, lecz przy n7447022521 występuje lane_blind_end. Podjazd 1168983234 jest osobną składową. Nie dodano połączeń ani wzorców zagród. Bramy i manewry wymagają pomiaru.

Mediana przesunięcia osi na zacienionym odcinku do n3487605818 wynosi +4.12 m przy IQR 9.88 m i odległości od BDOT 0.31 m. Na odcinku od wjazdu do drogi lokalnej odpowiednio -0.12, 11.0 i 0.21 m. Rozrzut i cienie nie uzasadniają przesunięcia osi. Pozostawiono overrides puste.
