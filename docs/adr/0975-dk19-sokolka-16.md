# ADR 0975 — DK19 Wasilków – Sokółka, odcinek 16

## Decyzja

Pozostawiamy definition_only do odbioru Win64. Etap d67-etap9, ADR 0203, 0166, 0209 i 0960. Użyto prywatnego katalogu artifacts/tile-dk19-sokolka-16-s25/private w worktree, bez zapisów przez junctiony. Wygenerowany region.yaml po buildzie odzyskał flagę i polecenie offline, z aktualizacją SHA w build_manifest.json. Przy regeneracji należy zachować tę decyzję do odbioru.

## Wynik i pomiary

- Przed pracą była definicja bez grafu, wysokości i bazowego renderu. Po budowie kotwica EPSG:2180 (794379, 618751) ma 157,94 m PL-EVRF2007-NH. NMT 2025 na wszystkich czterech arkuszach i w pinach 15–17. Brakujących próbek NMT 0, pikseli orto 2024 brakujących 0. Zgodne SHA256 15/15. Ingest rozpoznał zaakceptowany indeks, build_region działał z --offline-index.
- 228 budynków, 33 węzły, 32 krawędzie, jedna silnie spójna składowa. Kontrola trasy przeszła przez 5 węzłów. Eksport 755 punktów, długość osi 1508,862 m. Świat z --context --refresh-restrictions, 64 GLB, High 419 MiB, Low 158 MiB. Brak ścian terenu powyżej 0,15 m. Część materiałów zastępcza z powodu brakujących skanów.
- Punkty planu zgodne z końcami tras sąsiadów. W obu kierunkach te same cztery krawędzie dwukierunkowe. Na zachodzie (793355, 618389.344) błąd 0,213 mm i kąt 66,104° do normalnej, na północy (793952.170, 619775) 0,155 mm i 23,452°. Via od osi 0,292 mm. Są to odchyłki zapisu grafu względem planu, bez pomiaru dokładności terenowej.
- © OpenStreetMap contributors, ODbL 1.0, podlaskie-261108. Na DK19 maxaxleload 11,5 t, na 407794628 maxspeed:hgv 70 km/h, na 569731240 i 569731243 prędkości kierunkowe 90/60 i 60/90. Brak tagu zakazu HGV i relacji zakazów skrętu. W skanie dróg OSM w bbox brak oznaczeń mostów i budowy. Stan rzeczywisty i egzekwowanie limitów w playerze UNVERIFIED.
- 77 testów w czterech wskazanych modułach przeszło. Pierwszy build przed eksportem oznaczył przypadek lane_blind_end jako poza trasą. Powtórny z trasą i sześcioma kamerami wykazał go na trasie przy j:n2083312487. Sonda E=-1024,2 N=-355,5 wypada 0,2 m poza kaflem, końcowa krawędź ma 2,64 m. Nie wyciszano ostrzeżenia.

## Odbiór

Lider po uzgodnieniu importu Win64 powinien udostępnić prywatne produkty w środowisku odbiorowym, przejechać 15–16–17 w obie strony i sprawdzić ciągłość pasa przy zachodniej granicy. Następnie High clear i overcast, kontrola PNG i materiałów. Brak importu, jazdy i zrzutów playera. Nie zdejmować flagi przed odbiorem.
