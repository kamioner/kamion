# Kontrola szwów 03

Przejazd w playerze UNVERIFIED. W izolowanym projekcie zaimportowano tylko 03. W aktywnych YAML i JSON route_links brak 03. CSV kandydatów zawiera 02 E i Sowlany N jako UNVERIFIED. Brak 03 N.

| Granica | Wynik kontroli offline |
|---|---|
| W · 02 | 7/7 zgodnych way, E, N i wysokości gruntu w zapisanej precyzji. Audyt 02 potwierdza kierunki i liczbę pasów. Wlot 518601635 na N 598880,289 oraz powrót 674080046 na N 598895,085. |
| N · 04 | 10 przejść po stronie 03. DW676 way 350968544 kończy się na E 783745,408. Start planu 04 na E 783745,411642 przy wspólnym N 599295. Różnica ok. 4 mm dotyczy grafu i planu. |
| S · Bagnówka-Sowlany | 2 przejścia po stronie 03. Karakule i Bagnowska wymagają obu profili. Historyczny log sąsiada kończy się AttributeError. |
| E | 4 lokalne przejścia poza zakresem sąsiadów ADR 0385. |

Porównano [graf 03](../dw676-suprasl-03/seam-graph.csv), [portale 02](../dw676-suprasl-02/seams-source.json) i [plan 04](../../Data/Regions/dw676-suprasl-04/route_endpoints.json). Eksport 03 ma zgodne skrajne graph_nodes W i N. Punkty jazdy są odsunięte od granic odpowiednio o 1,337 i 1,493 m. NMT nie mierzy uskoku nawierzchni.

Po integracji sprawdzić w obu kierunkach ciągłość asfaltu, kolizje, zapory oraz ładowanie sąsiadów na 02–03–04 i Sowlany–03.
