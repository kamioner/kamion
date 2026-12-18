# ADR 0945 — DW651 na północ od Sejn

Status częściowy, WORKING_VALUE. Dla podlaskie-102-153 (2, 53) wybieramy W–S po OSM 254167413. EPSG:2180 [781067,703743,783115,705791], kotwica [782091,704767], Z 131,15 m. Pin NMT 2024 zgodny z południem, w osi S po obu stronach 140,13 m.

## Przebieg i zawracanie

Przecięcie osi z bbox daje 1637,515 m od [781067,704846.881] do [782198.856,703743]. Południe odpowiada grafowi 102-152 do 0,001 m. Zachód bez grafu. DW651 nie przecina N ani E. Pozostałe przecięcia zawiera osm.log. Brak tagów oneway, hgv, access, construction na tej way i relacji zakazu w polu w PBF 261108. Aktualny stan robót i legalność dla zestawu UNVERIFIED.

Sześć węzłów bocznych prowadzi na track lub service. Bez pomiarów bram i obwiedni nie wyznaczamy tam nawrotu. Graf skierowany 102-152 i 103-152 daje od szwu S do DW653 [783115,702571.160] 1821,64 m, powrót 1890,59 m. Kandydat do próby nawrotu poza polem od [783237.789,702602.989] przez 693807782 → 254161714 → 693807783 ma 144,902 m. Kontynuować ku 309782981. Zakaz no_u_turn z 693807783 na 693807782 oraz z 693807784 na 693807785 wyklucza bezpośrednie skróty. Wynik topologiczny, do sprawdzenia promienie, kolizje i dojazd do konkretnego celu.

## Odbiór offline po odtworzeniu danych

WFS 2024 potwierdził cztery godła i adresy dla każdego produktu. Wobec braku prep5 odtworzono prywatny cache z przypiętych URL GUGiK i lokalnego PBF. SHA 12/12. CheckOnly i DetachDerived zakończone kodem 0 w fizycznej ścieżce tego worktree. Użyto ścieżki ingestu offline z manifestów, bez ponownego indeksowania ingest.py. NMT 2049² i orto 8192² bez luk. Nakładki NMT 2024 dla a-2-3, a-3-2 i a-4-1 różnią się maksymalnie o odpowiednio 0,730, 0,360 i 1,130 m. Nie korygowano wysokości ręcznie.

Graf 26 węzłów i 18 krawędzi. Check-route W–S i S–W po 4 węzły, eksport W–S 819 punktów, 1636,5 m. Na szwie S trzy drogi, 0 FAIL i 0 UWAGA, DW651 szerokość modelu 7 m po obu stronach. High bez trafień w kolidery i obiekty wizualne. Brak podłoża w dwóch próbkach pasa poza bbox (W o 0,647 m, S o 0,950 m). Sprawdzić ciągłość kolizji z sąsiadami w playerze. Brak grafów W, N, E w tej kopii.

Porównanie orto–GLB 0–7 pokazuje brak części zjazdów polnych (zwłaszcza 1 i 4), przy 5 brak pełnego odwzorowania zachodniego wjazdu między zabudowaniami, przy 6 wschodni łuk wymaga kontroli pod koronami drzew. Automatyczne mediany przesunięcia +3,88 i −2,62 m mają IQR 1,28 i 5,88 m. Nie przesuwać globalnie osi na tej podstawie. Szerokość BDOT10k w obu próbach 5,5 m. Bramy, przystanki, dominanty i obwiednia zestawu UNVERIFIED. Bez przypisania wzorca gospodarstwa i bez zatwierdzenia nawrotu. Odbiór Win64 oczekuje na uzgodnienie z liderem.
