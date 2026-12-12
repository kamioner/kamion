# Źródła organizacji ruchu

- Uchwała powiatu X/100/2025 potwierdza Białostocką w Grabówce (1429B). Dokument opisuje przystanki powiatowe. [Dziennik Urzędowy](https://edziennik.bialystok.uw.gov.pl/WDU_B/2025/515/oryginal/akt.pdf)
- Porozumienie z 8 kwietnia 2025 potwierdza, że w rejonie Pieczurek część Ciołkowskiego należy do Powiatu Białostockiego. [Dziennik Urzędowy](https://edziennik.bialystok.uw.gov.pl/WDU_B/2025/1938/oryginal/akt.pdf)
- Powiat publikuje właściwość komórki zatwierdzającej organizację ruchu. Aktualne znaki, dopuszczalny tonaż, wysokość, dostęp do placów i promienie manewru pozostają UNVERIFIED do czasu weryfikacji na odcinku lub uzyskania dokumentacji organizacji ruchu. [Powiat Białostocki](https://samorzad.gov.pl/web/powiat-bialostocki/samodzielne-stanowisko-ds-zarzadzania-ruchem-na-drogach-powiatowych-i-gminnych)

## Plac i drogi dojazdowe

Odczyt API OSM obejmuje 21 wayów. Przemysłowa 81710303, Ciołkowskiego 614216220, Białostocka 430998458 i wskazane łączniki tertiary mają po dwa pasy w OSM. Dla tych wayów odpowiedź nie zawiera limitu tonażu, wysokości ani zakazu HGV. Wiśniowa 163054273 ma maxweight=8, a dojazd 305159860 access=private. Graf z przypiętego PBF zachowuje oba wpisy. [Odczyt znaczników i wersji](osm-current-ways.json)

| Way OSM | Pow. w polu | Graf i ortofoto GUGiK 2024 | Ocena |
| --- | ---: | --- | --- |
| 764576064 | 72 330,2 m² | Utwardzone dojazdy między halami. Way 1306675020 dochodzi do Przemysłowej i ma powierzchnię przypisaną jako asfalt w grafie. Inne dojazdy prowadzą od Alejkowej lub są gruntowe. | Pierwszy kandydat na fikcyjne zlecenie. Dostęp i promień skrętu UNVERIFIED. |
| 686846915 | 58 951,8 m² | Way 1012348101 łączy plac ze Świętego Marka. Graf podaje 6,0 m dla way 1012348101 i 3,0–7,0 m na pobliskich odcinkach Świętego Marka z płyt lub piasku. Orto pokazuje składowisko i zastawione części placu. | Wjazd i wolna powierzchnia manewru UNVERIFIED. |
| 686846911 | 2 244,7 m² | Mały klin przy lesie. Oś Świętego Marka biegnie 5,5 m od obrysu. Graf nie pokazuje wjazdu przecinającego obrys, a pobliski way 305159860 ma access=private. | Bez kwalifikacji do zlecenia. Wjazd i promień skrętu UNVERIFIED. |

Promień użytkowy i skrajnia wymagają określenia wolnej powierzchni oraz przejazdu zestawu z naczepą. Pomiary pól i odległości odnoszą się do geometrii OSM w EPSG:2180. Kadry pokazują stan z nalotu, a tagi OSM same nie rozstrzygają obowiązującego oznakowania. W zadaniu nie przypisano żadnej rzeczywistej marki ani firmy.

## Krawędzie

W grafie jest 32 węzły cięcia (N 5, E 7, S 15, W 5). E obejmuje siedem wayów residential i żadnego tertiary. Zachód i północ mają przebiegi osi widoczne na ortofoto. Pomiary między kaflami wymagają grafu, kontekstu i produktów mesha sąsiada. W bazie worktree brak obu sąsiednich regionów.
