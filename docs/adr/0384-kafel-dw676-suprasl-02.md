# ADR 0384 — Kafel DW676 od Jaroszówki do Ogrodniczek

Status WIP, etap 4. Powiązane ADR 0203, 0208, 0209, 0219, 0275 i 0314.

## Decyzja

Budujemy cały kwadrat (2,1) w EPSG:2180 od (781067, 597247) do (783115, 599295). Kotwica ma współrzędne (782091, 598271, 152,28 m) w poziomie EPSG:2180 i w pionie PL-EVRF2007-NH. Z karty przyjmujemy 2061 jako powiat podstawowy i 2002 jako dodatkowy. Obydwa wchodzą do grafu, budynków i zasięgu ±4200 m. Baza rejestru używa odwrotnej kolejności zgodnie z udziałem powierzchni. Korektę zastosowano w prywatnej kopii generatora. Lider uzgadnia wpis w rejestrze i asercję kolejności powiatów w teście etapu 4.

Przypięty NMT 2025 ma po dwa wspólne arkusze z zachodnim i wschodnim sąsiadem. Południowa Bagnówka ma również pin NMT 2025. ORTO 0,25 m z planu etapu 4 służy do QA. Dane terenowe są z GUGiK. Graf i relacje skrętu pochodzą z przypiętego PBF, © OpenStreetMap contributors, ODbL 1.0.

Trasa startowa W→E wykorzystuje DW676 i prawą jezdnię. Współrzędne autorskich końców zachowują zgodność z szwy.csv. W grafie dopasowują się do W 1328547583 i E 518601635. Wymiana punktów pośrednich usuwa pętlę w rejonie rozjazdów. Trasa osiowa ma 20 węzłów i 2 755,001 m wobec 5 912,504 m dla starej listy via. W kierunku przeciwnym pomiar na ciągu głównym daje 2 779,183 m między 674080046 na E i 249686131 na W.

## Odbiór

- Zweryfikowano 15 wejść i 609 259 243 B. Dane regionu zawierają 424 węzły, 455 krawędzi i 1268 budynków. ORTO ma 8192² i 0 braków, heightmapa ma 2049², 8 396 802 B i 0 braków.
- Graf źródłowy po obu stronach daje zgodność XY, ID i kierunku dla 12/12 portali W, 7/7 E oraz 14/14 S. Na N są dwa odcinki residential i dwa service. Raport szwów źródłowych nie obejmuje siatek sąsiednich kafli.
- Oś ronda Janusza Kochana ma promień dopasowania 15,722 m z 27 wierzchołków OSM. Promień toru zestawu, wjazd na działkę i oznakowanie przy drodze pozostają UNVERIFIED. Miejski opis przebudowy potwierdza dwie jezdnie Raginisa i nowe skrzyżowania. Lista tonażu PZDW nie wykazuje DW676. Aktualna organizacja ruchu na obu jezdniach wymaga sprawdzenia znaków na miejscu. [Miasto Białystok](https://www.bialystok.pl/pl/aktualnosci/przebudowa-ulicy-raginisa-zakonczona.html), [PZDW](https://www.pzdw.bialystok.pl/?page_id=38).
- Odbiór wygenerowanego świata, testów i obrazu w raporcie zadania.

Po wznowieniu zbudowano 64 chunki na tier. Odbiór warunkowy ze względu na kolejność TERYT, progi rural_corridor oraz brak siatek sąsiadów. [Pomiary i procedura](../../artifacts/dw676-suprasl-02/WYNIKI.md).
