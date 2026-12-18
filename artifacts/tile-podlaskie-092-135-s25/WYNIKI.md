# Karta 262 · podlaskie-092-135 · ADR 0648

**GIS zbudowany. Odbiór ciężarówki i playera oczekuje.** Rewizje regionu 1bd72221ea, trasy e232ccede6, świata 1589d72fc5 i manifestu 9684f61f33. Zmieniono Data/Regions/podlaskie-092-135, manifest far-field tego ID, ADR 0648 i STATUS.md. KRTG przeniesiono z Nav do katalogu dowodów. Produkty binarne lokalne.

## Dane i pomiary

Brak wskazanego cache prep5 (check.log, exit 1). Odtworzono prywatny cache z adresów przypiętych w indeksach WFS i lokalnych paczek. Bez nowego zapytania WFS i sieciowego ingest. Pierwsze odłączenie przez alias odrzucone. Po wejściu ścieżką Git oba etapy stagingu exit 0. 12/12 zgodnych SHA i rozmiarów w verified.log. sha.log opisuje stan początkowy. products.log zawiera SHA i bajty produktów. Bez zapisu do wspólnych cache.

Offline-index, powiat 2001, NMT 2025 bez fallbacku i styku roczników wewnątrz pola, orto 2024. Bbox EPSG:2180 [760587,666879,762635,668927], kotwica [761611,667903,119.39] PL-EVRF2007-NH. NMT 2049² bez luk, orto 8192². Plan 242 budynki WORKING_VALUE, produkt 259 (+17). Plan 7295,9 m dróg, graf 7189,544 m (−106,356 m, przyczyna UNVERIFIED), DK8 2246,6 m zgodnie z planem. 89 węzłów i 91 krawędzi. High 64 GLB 391411820 B, Low 64 GLB 120750800 B. mesh_budget.violations_after 0. Region 91,20 s, świat 784,23 s, eksport 9,67 s. Szczegóły w region.log, world.log, export.log i times.log.

## Przejazd i wyjątki

W 273522063 → most → N 70991485, 8 węzłów, 821 punktów, 1641,6 m. OSM 261108, 7 krawędzi dwukierunkowych, brak oznaczenia budowy i zakazu hgv na ciągu, DK8 11,5 t/oś. KRTG odwzorował 3 z 4 relacji. 8691904 dotyczy dojazdu spoza pola. Ograniczenia 19141465–67 zachować na południu. Znaków i nośności nie potwierdzono. Powrót sprawdzony geometrycznie po odwróconej osi, bez symulacji przeciwnego pasa.

seams.md i seams.json obejmują 091-135 → 092-135 → 092-136. Trzy drogi, 0 FAIL i 0 UWAGA. Punkty wszystkich szwów w ADR. E/S UNVERIFIED. edges.log exit 1 dla zachodniej pary przed ResolveClosures. 12 uwag spójności dróg poza trasą (11 lane_blind_end, 1 arrow_no_exit). obstacles.json i audit.log wskazują zero trafień wizualnych i kolizji w analizie osi. Brak podłoża tylko poza bbox w [760586.725,667540.631] i [760785.069,668927.433]. Testy czterech modułów w tests.log, 75 zaliczonych, 2 pominięte.

Obejrzano zestawienia maps.png i contact.png z czterech map i sześciu porównań orto–GLB w views. Widoczny układ dojazdów między zabudowaniami i rozwidlenie W. Przy E boczna droga leśna widoczna na orto bez odpowiednika w widoku GLB. Korony drzew ograniczają ocenę włączenia do DK8. Szerokości bram, przystanek, dominanty i funkcje zabudowy UNVERIFIED. Bez wyboru typologii i korekt ręcznych.

## Lider

Uzgodnić import Win64 trzech pól po sprawdzeniu PHONE_RUN i zajęciu heavy. Zweryfikować zapory W, nawierzchnię i niweletę na końcach, legalność i przejazd w obu kierunkach. Brak wcześniejszej sceny tego pola. Bez uzgodnienia nie wykonano importu, High clear/overcast, pomiaru streamingu, VRAM ani tekstur. Dowody lokalne w worktree, bez zapisu do głównego checkoutu.
