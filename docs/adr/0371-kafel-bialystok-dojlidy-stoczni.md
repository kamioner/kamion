# ADR 0371 — Kafel Białystok Dojlidy–Stoczni Gdańskiej

Status: PROPOSED, odbiór lidera.

## Zakres

Pole (3, −3), 2048 × 2048 m. EPSG:2180 [783115, 589055, 785163, 591103]. Kotwica (784139, 590079, 138,97 m PL-EVRF2007-NH). Pole obejmuje części powiatów 2061 i 2002. Generacja obejmuje cały prostokąt z drogami po obu stronach granicy administracyjnej.

## Źródła i trasa

- NMT 2025 i ortofoto GUGiK RGB 2024, 0,25 m, po cztery arkusze. Graf z przypiętego PBF Podlaskiego 261108. Prywatny staging zweryfikował rozmiar i SHA-256 15 plików. Zestaw źródeł i konkretne SHA przypina manifest regionu.
- Trasa kontrolna prowadzi po DK19 od szwu W z Dojlidami-Kolonią do szwu S z Dojlidami-Zabłudowską. Boczną Stoczni Gdańskiej zachowano w grafie i objęto oddzielnymi kadrami. Dane OSM opisują limit osi 11,5 t na odcinkach DK19. Aktualne znaki, warunki dojazdu ciężarówką i dopuszczenie konkretnego zestawu pozostają UNVERIFIED.
- Ortofoto przy szwie W pokazuje dwie ciągłe wstęgi ruchu i oznakowanie w obszarze środkowym. Nowsze OSM way 210488456 ma deklarację trzech pasów z jednym pasem na kierunek oraz podział geometrii względem PBF. Interpretacja pasa środkowego i ciągłość oznakowania wymagają odbioru obu stron. Zachowano przekrój źródłowy PBF i zapisano rozbieżność.
- Teren 197347294 ma 22 085,07 m² w polu. W ortofoto są widoczne trzy dojazdy odpowiadające drogom serwisowym w grafie. Zagospodarowanie placów i brak danych o kontroli dostępu nie pozwalają potwierdzić wjazdu ani manewru zestawu. Promień skrętu, bramy, tonaż i zgoda właściciela pozostają UNVERIFIED. Kandydat nie został aktywowany jako zlecenie.

## Odbiór

Graf i rastry zbudowano lokalnie. Pomiary oraz stan bramek są w raporcie zadania i załączonych logach.
Po teście GIS zastosowano miejską regułę roof_weathering i ponowiono generację. Szew południowy przeszedł porównanie sieci. Zachodni wymaga grafu Kolonii. Produkty i wyniki opisuje artifacts/bialystok-dojlidy-stoczni/WYNIKI.md.
