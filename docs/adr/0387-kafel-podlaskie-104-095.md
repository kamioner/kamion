# ADR 0387 — podlaskie-104-095, kontrola DK19 przed ingest

Status roboczy. Karta 02, siatka ADR 0203 (4, −5), EPSG:2180 [785163 584959 787211 587007], kotwica [786187 585983], TERYT 2002 / 2002143. Z i rocznik NMT PL-EVRF2007-NH pozostają UNVERIFIED.

## Decyzja

Kontrolować przejazd N ↔ E. W PBF podlaskie-261108 oś przecina północ w [785955.673, 587007] oraz wschód w [787211, 585272.315]. Graf z przyciętych linii ref=19 po uwzględnieniu oneway daje 2151,313 m w każdym kierunku. Wszystkie 9 odcinków ma maxaxleload=11.5. Nie znaleziono relacji restriction odwołujących się do tych dróg. Nie przesądza to o legalności zestawu w grafie gry.

Zachować dojazdy. Way 348516139 wyklucza HGV, 129304681 prowadzi do DK19, 129304684 od niej. Sprawdzić lewoskręty na 1279979890 i 1279979891. Pominąć projektowaną 1028944181 w trasowaniu. Punkty QA pochodzą z węzłów i przecięć, kamery z osi 45 m przed celem. Rozmiary kontroli i kadry są WORKING_VALUE.

## Warunki dalszej pracy

Jak w ADR 0166, wyznaczyć końce trasy na grafie generatora po build_region. Brak rejestracji, izolacji cache i przypiętych arkuszy uniemożliwia odbiór. Nie publikować jako grywalnego kafla. Dowody w artifacts/tile-podlaskie-104-095-s25.
