# Wstępny odbiór danych i dojazdów

- Graf zachował 24 wyjścia, w tym 4 N, 8 E, 7 S i 5 W. Współrzędne, OSM ID, kierunki i wysokości NMT są w `seam-exits.csv`. Na W znajdują się dwa wyjścia oddalone o 0,453 m, way 461131659 i 538815014. Oba prowadzą do węzła 5214814013 wewnątrz kafla. Kontrola zapór przed ich łączeniem wykazała 0 podejrzanych par.
- Podstawowy powiat w rejestrze to 2061. Pomiar uproszczonego PRG daje 25,00% rdzenia dla 2061 i 75,00% dla 2002. Oba powiaty pokrywają również cały bbox far field ±4200 m. Odpowiednie paczki są w stagingu.
- Bieżące rekordy OSM pobrane 11.12.2026 pokazują `maxaxleload=11.5` na wszystkich 10 odczytanych wayach trunk. Nie wykazały dodatkowych tagów dostępu HGV i ograniczeń wymiarowych na tych wayach. Obowiązujące oznakowanie i kwalifikacja zestawu pozostają `UNVERIFIED`. Serwisowy 1279979853 ma `oneway=yes` i wymaga zachowania kierunku. [API OSM](https://api.openstreetmap.org/api/0.6/ways.json?ways=70546013,70546087,1279979837,1279979853)
- Oficjalna informacja UM dotyczy remontów zakończonych w październiku 2026. Mapa tonażowa z 2018 r. pokazuje plan, a status aktualnych znaków przy obu placach wymaga osobnego sprawdzenia. [Komunikat miasta](https://www.bialystok.pl/pl/dla_mieszkancow/drogi_i_inwestycje/utrudnienia-drogowe/utrudnienia-w-ruchu-na-ulicach-i-drogach-rowerowych-remonty-nawierzchni.html), [uchwała z 2018 r.](https://www.bip.bialystok.pl/resource/38536/LI-794-18.pdf#page=23)

| Plac OSM | Pomiar w polu | Porównanie głównych dojazdów |
| --- | ---: | --- |
| 264843214 | 25 826,6 m² | Na orto widać naczepy i utwardzony plac. Way 1432555867 łączy się z DK19 przy E i pozwala dojść w grafie do asfaltowych `driveway`; droga 1432555868 przechodzi w grunt. Część placu i co najmniej dwa serwisowe wyjścia leżą na E. |
| 1432555870 | 6 690,0 m² | Way 268373782 łączy DK19 z drogą gruntową wzdłuż ogrodzenia. Oś mija wielokąt o 2,20 m. Na orto widać plac składowy i odrębne zjazdy po obu stronach DK19. Brak podpiętej osi wewnętrznej dla wybranego placu. |

DMC i wymiary zestawu dopuszczone na wjazdach, dostęp prywatny, bramy i promień skrętu pozostają `UNVERIFIED`. Sama szerokość modelu drogi i układ widoczny z góry nie potwierdzają przejazdu zestawu z naczepą. Kandydat 264843214 ma podstawy do dalszego odbioru fikcyjnego zlecenia po domknięciu E i sprawdzeniu obwiedni manewru. Kadry `ortho-osm-*.png` obejrzano. Różowy oznacza bieżący obrys OSM, żółty i niebieski osie z przypiętego PBF.
