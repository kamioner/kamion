# S27 · Pętla Białystok–Knyszyn–Tykocin–S8–Białystok na PC

**Warunek odbioru przez lidera w #12/#13** — z kabiny przyjąć kurs, przejechać kolejne węzły bez powrotu do menu, wznowić ten sam przejazd po zapisie, dojechać do właściwej bramy i odebrać jedną wypłatę. Najpierw porównać przejazd ciągły z odtworzonym na makiecie. Przejezdność i wydajność prawdziwego świata pozostają UNVERIFIED.

## Co już jest i czego brakuje

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [bramki 2 oraz 5–8](../03_ETAPY_I_BRAMKI.md) wyznaczają kolejność od zachowania zestawu przez płatną dostawę do długiej jazdy. [Architektura §2–3](../10_ARCHITEKTURA_I_DLC.md) wymaga stabilnych ID i globalnych współrzędnych double. Testujemy build z regionami, bez migracji treści.
- Baza d5ae0a9a7. WorldStreamer ma FollowRoute i PrefetchVisit. RoutePrefetch przyjmuje postęp wizyty. Wyszukanie `new RoutePrefetch` i `new LoadPhaseTrace` poza Tests w _Project nie zwróciło trafień. B-801/802 spinają te mechanizmy z GPS i zapisem przebiegu. B-803 chroni budżet odczytów spekulacyjnych. Pełny budżet rezydentów nadal kontroluje StreamingPolicy.
- P1 według `artifacts/codex-petla-maczka-s25/WYNIKI.md` w #12 High. S8 load 120773 ms, aktywacja 554 ms, Ready 27 m. Tykocin odpowiednio 1336 ms, 469 ms i 352 m. To dwa różne przebiegi. Przyczyna rozrzutu UNVERIFIED. Bajty procesu nie są bajtami pojedynczej sceny.
- [D102, D103, D105](../11_DECYZJE_WLASCICIELA.md) obowiązują. PLN i stała cena z danych, jedna firma na profil, odblokowanie po trzech opłaconych dostawach, doba symulacji. [AI](../design/RUCH-AI.md) 05–10 ma już klasy w Gameplay/Traffic. Kolejne numery AI oznaczają realizację tego projektu na makietach bez pieszych i aut zaparkowanych. [UI](../design/UI-SYSTEM.md) i [skórki](../design/UI-SKORKI.md) wykorzystują jeden model stanu. Dyspozytornia domyślna, List przewozowy alternatywny.
- RG i RA oznaczają odpowiednio [Grajewo](../../research/podlasie/grajewo/WYNIKI.md) i [Augustów](../../research/podlasie/augustow/WYNIKI.md). Branże pochodzą z researchu, relacje handlowe są propozycjami. Fikcyjne firmy, makiety bram, żadnych deklaracji o prawdziwych wjazdach.

## Jak czytać plan

Ścieżki względem `game/Assets/_Project/` wskazują punkty integracji. Każdy numer w zależnościach bez prefiksu oznacza B-. GPS, graf pętli i tor F to istniejące moduły z syntetycznymi danymi. Każdy odbiór wykonujemy offline w EditMode z atrapami lub na izolowanej scenie Unity dla fizyki, audio i widoków. Bez importu regionów. S/M/L to WORKING_VALUE dla zmiany lokalnej, integracji i pracy wielosystemowej. „Nie” dotyczy implementacji próby. Nowe strojenie, ocena brzmienia i odczucia na sprzęcie pozostają u właściciela.

## Fala 18 · integracja przed przejazdem

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-801 | Wczytać właściwy wylot z Maczki | `Gameplay/NavStreamFollower.cs`, `World/Runtime/Streaming/RoutePrefetch.cs` | Na rozwidleniu ustaw kolejno S8 i Tykocin przed progiem. Do FollowRoute trafia ostatni plan, UpdateProgress dostaje bieżącą wizytę, odczyt tylko wybranego ramienia. Bez GPS zachowaj tryb bazowy. | L | P1 | nie |
| B-802 | Powiązać oczekiwanie z konkretnym przejazdem | `World/Runtime/Streaming/WorldStreamer.cs`, `World/Runtime/Streaming/LoadPhaseTrace.cs` | Połącz próbki operacji z ID wizyty, celem, tierem i odległością do szwu w chwili Ready. W powtórce z dwoma przejazdami przez Maczkę odróżnij anulowany od ukończonego, brak I/O oznacz jako nieznany. | M | P1 | nie |
| B-803 | Nie zgubić budżetu przy zawróceniu | `World/Runtime/Streaming/LoadCommitments.cs`, `World/Runtime/Streaming/LoadPromotion.cs` | Wymuś zmianę A→B na A→C po starcie B. Do zwrotu B suma rezerwacji mieści się w limicie, spóźniony wynik B nie zatwierdza C, C rusza po zwrocie. | M | P1 | nie |
| B-804 | Dokończyć okrążenie bez fałszywej mety | `World/Runtime/Streaming/LapCursor.cs`, `Core/Navigation/RouteTracker.cs` | Na Białystok→Knyszyn→Tykocin→S8→Białystok przejedź przez promień mety na starcie i po S8. Tylko ostatnia wizyta kończy kurs, także po zmianie początku świata. | M | graf pętli | nie |
| B-805 | Usłyszeć skręt za granicą mapy | `Core/Navigation/NavVoice.cs`, `Core/RouteBookmark.cs` | Przekaż ten sam manewr przez dwa sąsiednie grafy. Jedna zapowiedź na wizytę, ponowny przejazd w następnym okrążeniu znów ją emituje. | M | GPS | nie |
| B-806 | Wznowić właściwe okrążenie | `Core/DriveCheckpoint.cs`, `Core/SaveCohort.cs` | Zapisz drugi wjazd do Białegostoku podczas odczytu sąsiada. Po restarcie odtwórz numer wizyty i kierunek bez uchwytów ładowania. Starszy zapis bez wizyty nie zgaduje odnogi. | L | graf pętli | nie |
| B-807 | Zachować cenę przy nalewaniu przez północ | `Gameplay/FuelQuote.cs`, `Gameplay/FuelLedger.cs` | Po dolaniu części paliwa zmień plik ceny i przekrocz północ. Wykaż w PLN litry i stawkę każdej zaakceptowanej części, suma zgadza się z obciążeniem. Nie przeliczaj historii. | M | D102 | nie |
| B-808 | Ochronić firmę przed spóźnionym kwitem | `Gameplay/CompanyProfile.cs`, `Gameplay/DeliveryReceipt.cs` | Po przełączeniu profilu A na B dostarcz wynik A o tym samym lokalnym ID kursu. Saldo i postęp B bez zmian, po powrocie A odbiera kwit raz. | M | D102 | nie |
| B-809 | Przejechać przez skrzyżowanie z AI | `Gameplay/Traffic/TrafficConnector.cs`, `Gameplay/Traffic/TrafficColumn.cs` | Zrealizuj AI 11. Zablokuj wyjazd i usuń blokadę. Środek pozostaje wolny do odblokowania, drugi wlot rusza dopiero po ogonie. Odwróć kolejność rejestracji przy tych samych ID. | L | AI 07+10 | nie |
| B-810 | Odzyskać kierowanie bez szarpnięcia po pauzie | `Input/ForceFeedback.cs`, `Input/SteeringColumn.cs` | Na atrapie wyjścia FFB zatrzymaj grę pod obciążeniem, wyprostuj koła i wznów. Podczas pauzy wyjście zerowe, pierwsza próbka po powrocie zgodna ze świeżym stanem. | M | D56 | nie |
| B-811 | Uniknąć niechcianej redukcji po zamknięciu mapy | `Input/HShifterMapper.cs`, `Input/DriverInputMixer.cs` | Przesuń lewarek H podczas przechwycenia wejścia przez mapę. Brak komend w menu i zaległej redukcji po powrocie, następne świadome przejście przez luz działa raz. | M | D56 | nie |
| B-812 | Słyszeć obciążenie po zmianie biegu | `Audio/DrivelineSfx.cs`, `Vehicle/Physics/Components/AmtController.cs` | Podaj ślad AMT z przerwaniem i powrotem momentu przy stałej prędkości. Warstwa napędu odpuszcza i wraca zgodnie z momentem, anulowana zmiana nie generuje drugiego uderzenia. | M | tor F | nie |
| B-813 | Zachować akustykę kabiny pod wiaduktem | `Audio/UnderpassMix.cs`, `Gameplay/CabinBusFilter.cs` | W środku przejazdu przełącz kabina→zewnątrz→kabina. Po wyjeździe wzmocnienia wracają do wartości kontrolnych, powtórzenie nie nakłada filtrów. | M | tor F | nie |
| B-814 | Rozpoznać wznowioną wizytę w obu skórkach | `UI/Skins/Journey.cs`, `UI/Skins/ScreenModels.cs` | Podaj dwie wizyty o tej samej nazwie i różnych ID. Po zmianie skórki oba widoki oznaczają tę samą drugą wizytę oraz następny wyjazd, bez nowego StartTrip. | M | D105 | nie |
| B-815 | Utrzymać płynność przy kolejce aktywacji | `World/Runtime/Streaming/ActivationQueue.cs`, `Core/FrameTimeStats.cs` | Na zegarze testowym dodaj pilny kafel pod zestawem wśród detali. Zmierz oczekiwanie wg klasy, pilny wygrywa następny wolny slot, po opróżnieniu brak pominiętych detali. | M | P1 | nie |

## Dalsza jazda po Podlasiu i postoje

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-816 | Uczyć prefetch z porównywalnych przejazdów | `World/Runtime/Streaming/PrefetchWindow.cs`, `World/Runtime/Streaming/LoadPhaseTrace.cs` | Wstrzyknij wolną próbę High i szybką Low. Kolejny High rozpoczyna wcześniej niż kontrola, Low bez zmiany. Odrzuć przerwany odczyt. | L | 801+802 | nie |
| B-817 | Nie czekać na detale przed wjazdem | `World/Runtime/Streaming/StreamingContentChoice.cs`, `World/Runtime/Streaming/WorldStreamer.cs` | Na atrapach oddziel gotowość kontaktu od dekoracji. Opóźnienie dekoracji nie blokuje przejazdu, brak kolizji zawsze blokuje. Zachowaj komplet po doładowaniu. | L | 815 | nie |
| B-818 | Utrzymać drogę przy cofaniu przez szew | `World/Runtime/Streaming/AxleResidency.cs`, `World/Runtime/Streaming/PortalReserve.cs` | Cofnij zestaw tyłem z B do A, zatrzymaj okrakiem i zmień GPS. Oba podłoża pozostają do zejścia ostatniej osi także po zmianie kierunku. | M | 803 | nie |
| B-819 | Ominąć niedostępny wylot przez miasteczko | `Core/Navigation/RoutePlanner.cs`, `World/Runtime/Streaming/TileRetryGate.cs` | Zasymuluj trwałą odmowę odczytu odnogi i dostępną drogę przez wieś. Nowy plan zachowuje cel i zakazy dla zestawu. Po zamknięciu obu jawny brak objazdu. | L | 801 | nie |
| B-820 | Wskazać powrót z objazdu przez wieś | `Core/Navigation/TownPassage.cs`, `UI/Navigation/NavText.cs` | Opuść plan w połowie wsi i dołącz w sąsiednim miasteczku. Lista GPS pomija ominięte wsie, zachowuje kolejny planowy wjazd do pierwszej oraz nie ogłasza fałszywego przyjazdu. | S | GPS | nie |
| B-821 | Wrócić z postoju na właściwą jezdnię S8 | `Gameplay/SideBay.cs`, `Core/Navigation/RouteRestriction.cs` | Na dwóch równoległych jezdniach podsuń bliższy wyjazd pod prąd. Plan z parkingu używa legalnej łącznicy lub odmawia trasy. | M | GPS | nie |
| B-822 | Wybrać stację z dostępnym wyjazdem | `Core/Navigation/ReachableStop.cs`, `Gameplay/TruckBayFit.cs` | Porównaj przejezdny dystrybutor z bliższym ślepym dla zestawu. GPS rekomenduje pierwszy, po odpięciu przelicza listę dla ciągnika. | M | 821 | nie |

## Firmy, zlecenia i kariera

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-823 | Dowieźć rury do wodociągów w Augustowie | `Gameplay/CompanyDirectory.cs`, `Gameplay/SideBay.cs` | Porównaj dwie długości rur z danymi stanowiska. Odrzuć wystający ładunek przed akceptacją, zgodny odbierz wyłącznie bokiem na placu. | M | RA | tak, rury i dopuszczalne wymiary |
| B-824 | Rozdzielić dostawy w mleczarni | `Gameplay/CargoFit.cs`, `Gameplay/GateRedirect.cs` | Wspólna brama prowadzi chłodnię do doku i cysternę na stanowisko. Zamiana typów blokuje oba rozładunki. | M | RG | tak, typy naczep |
| B-825 | Zabrać płyty do dwóch hal w Białymstoku | `Gameplay/BackhaulIndex.cs`, `Gameplay/CompanyDirectory.cs` | Na danych Grajewo–Białystok wybierz spośród dwóch hal odbiorcy tę z dostępem z właściwego boku. Po zamknięciu hali wyklucz kurs zamiast zmieniać stronę ładunku. | M | RG | tak, sieć klientów |
| B-826 | Rozpoznać klienta po zmianie nazwy oddziału | `Gameplay/PaidClients.cs`, `Gameplay/ClientProgress.cs` | Po dwóch wypłatach zmień etykietę oddziału, zachowaj ID klienta. Trzecia otwiera oferty, firma o starej nazwie i innym ID pozostaje zablokowana. | S | D102 | nie |
| B-827 | Rozliczyć noc z otwartym kursem | `Gameplay/CompanyDaySeries.cs`, `Gameplay/MidnightSettlement.cs` | Zatankuj przed północą, zapisz otwarty kurs i oddaj rano. Porównaj oba raporty z jazdą ciągłą. Zakup tylko w pierwszym dniu, wypłata tylko w drugim, oba powiązane z kursem. | M | D102 | nie |
| B-828 | Ocenić ofertę po zmianie ceny paliwa | `Gameplay/OfferMargin.cs`, `Gameplay/QuoteArchive.cs` | Dwie identyczne oferty przed i po zmianie danych pokazują różny szacunek PLN, archiwalna kalkulacja i kwit pozostają stałe. | M | 807 | nie |
| B-829 | Znaleźć różnicę w kosztach pustego powrotu | `Gameplay/EmptyMileage.cs`, `Gameplay/FuelAttributionTrace.cs` | Przenieś sprzęgnięcie między dwiema próbkami przebiegu. Oznacz odcinek o nieznanym podziale, suma części i reszty odtwarza dystans bez podwójnego kosztu. | M | D102 | nie |

## Ruch AI po rezerwacji skrzyżowania

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-830 | Ustąpić AI na skrzyżowaniu wsi | `Gameplay/Traffic/TrafficConnector.cs`, `Gameplay/Traffic/TrafficLane.cs` | AI 12. Zamień pierwszeństwo znakiem, wymuś STOP i równoczesny dojazd. Zweryfikuj kolejność, pełny postój i opróżnienie wlotów. | L | 809 | nie |
| B-831 | Wyjechać z ronda w Knyszynie na makiecie | `Gameplay/Traffic/TrafficRoute.cs`, `Gameplay/Traffic/TrafficConnector.cs` | AI 13. Zablokuj zjazd, przepuść pojazd na obwiedni, odblokuj. Auto kończy właściwym wylotem bez cięcia pasa. | L | 830 | nie |
| B-832 | Przejechać obok sygnalizacji przy firmie | `Gameplay/Traffic/TrafficTick.cs`, `Gameplay/Traffic/TrafficConnector.cs` | AI 14. Zmień fazę podczas przejazdu. Pojazd wewnątrz opuszcza środek, kolejny nie wjeżdża na zajęty wylot mimo zielonego. | L | 830 | nie |
| B-833 | Wycofać naczepę przed autem AI | `Gameplay/Traffic/TrafficBody.cs`, `Vehicle/Physics/CombinationModel.cs` | AI 15. Cofnij ogon na zwolniony wcześniej pas. Agent ponownie hamuje przed obrysem, po usunięciu przeszkody jedzie dalej. | L | 809 | nie |
| B-834 | Spotkać ruch na dwupasowej S8 | `Gameplay/Traffic/TrafficProfiles.cs`, `Gameplay/Traffic/TrafficLane.cs` | AI 16. Zajmij lukę tuż przed wyprzedzaniem. Agent rezygnuje, po odzyskaniu luki mija i wraca z odstępem. Na pasie przeciwnym brak próby. | L | 830+833 | nie |

## Zestaw, pogoda i dźwięk

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-835 | Poczuć ciężar przy ruszaniu pod górę | `Vehicle/Physics/Components/ServiceLine.cs`, `Vehicle/Physics/CombinationModel.cs` | Na tej samej rampie opóźnij zwolnienie hamulca naczepy. Porównaj siłę w siodle i drogę z kontrolą, po wyrównaniu ciśnień brak trwałego oporu. | L | tor F | nie |
| B-836 | Utrzymać zjazd po ręcznej zmianie biegu | `Vehicle/Physics/Components/DescentHold.cs`, `Vehicle/Physics/Components/AmtController.cs` | Na spadku przy aktywnym podtrzymaniu zadaj bieg ręcznie. Bez równoległego polecenia automatu, po powrocie do auto regulator używa aktualnego przełożenia. | M | tor F | nie |
| B-837 | Rozpoznać poślizg jednej strony na mokrym poboczu | `Vehicle/Physics/Components/WheelGroup.cs`, `Core/RoadWetness.cs` | Zahamuj na dwóch różnych przyczepnościach i zamień strony. Znak momentu odchylającego odwraca się, na symetrycznej próbie efekt znika. | L | tor F | nie |
| B-838 | Dokończyć cykl wycieraczek po wznowieniu | `Vehicle/Runtime/WiperDrive.cs`, `Core/RainTransition.cs` | Zapis w połowie ruchu podczas wygaszania deszczu. Porównaj fazę i pozycję parkowania z ciągłą próbą bez dodatkowego cyklu. | M | 806 | nie |
| B-839 | Zachować porę świtu po zmianie kafla | `UI/CabDisplays/SolarClock.cs`, `Core/RenderState.cs` | Przejdź szew przy wschodzie słońca. Przy tym samym czasie zegar kabiny i stan światła odpowiadają kontroli bez przełączenia, także po powrocie. | S | graf pętli | nie |
| B-840 | Usłyszeć najazd kolejnych osi na dylatację | `Gameplay/TruckAudioController.cs`, `Vehicle/Physics/Components/WheelState.cs` | Podaj impuls kontaktu dla każdej osi zestawu. Odstępy wynikają z przejazdu, zdublowana próbka szwu nie tworzy drugiego impulsu. | M | tor F | nie |
| B-841 | Odtworzyć szum po wyjściu z pauzy na mokrym | `Audio/SprayTail.cs`, `Audio/AmbientAudio.cs` | Zatrzymaj symulację w trakcie zaniku szumu wody i zmień kamerę. Po wznowieniu obwiednia w czasie gry zgadza się z kontrolą, brak drugiej pętli. | M | tor F | nie |

## Skórki, ustawienia i płynność

| ID | Cel dla gracza | Pliki | Odbiór | Rozmiar | Zależności | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-842 | Nie stracić komunikatu o objeździe po zmianie skórki | `UI/Skins/SkinCatalog.cs`, `Core/Navigation/NavVoicePlayer.cs` | Zmień motyw podczas zapowiedzi objazdu. Oba widoki pokazują ten sam cel, odtwarzacz nie restartuje ani nie ucina frazy. | M | 819+D105 | nie |
| B-843 | Porównać wynik firmy z kwitem w obu skórkach | `UI/Skins/Modules/M05/LogbookView.cs`, `Gameplay/TripNetSummary.cs` | Po zmianie stawki otwórz historyczny kwit w obu motywach. Koszt, znak wyniku i grosze odpowiadają archiwum także dla straty. | M | 828+D105 | nie |
| B-844 | Rozdzielić ustawienia kierownicy i wyglądu | `Input/WheelSettings.cs`, `UI/Skins/SkinCatalog.cs` | Wczytaj profil z nieznanym motywem i poprawną kalibracją. Wraca Dyspozytornia, osie bez zmian. Uszkodzenie osi nie resetuje Listu przewozowego. | S | D105+D56 | nie |
| B-845 | Zapobiec narastaniu pamięci mapy po okrążeniach | `World/Runtime/Streaming/RegionPageCache.cs`, `UI/CabDisplays/NavMapData.cs` | Powtórz identyczny ślad po rozgrzaniu. Rejestruj żywe strony po każdym powrocie. Przy stałym limicie brak wzrostu referencji, aktywna mapa dostępna. | M | 804 | nie |
| B-846 | Zachować płynność luster przy doładowaniu | `Vehicle/Runtime/MirrorRefreshSchedule.cs`, `World/Runtime/Streaming/ActivationQueue.cs` | Zderz termin odświeżenia lustra cofania z serią detali. W śladzie każda wymagana aktualizacja dochodzi do skutku, detale kończą się po ustaniu obciążenia. | M | 815 | nie |

## Kontrola powtórek

W tabelach S21 i S22 policzono unikalne ID z początku wiersza (wzorzec `^\| (B-\d{3}) `). [S21](BACKLOG-S21.md) ma 253, [S22](BACKLOG-S22.md) ma 45. Porównanie zakresów według zdarzenia i oczekiwanego wyniku dało następujące granice.

| Wcześniejszy zakres | Nowy warunek |
|---|---|
| S21 B-157, 175, 178, 212, S22 B-306, 320, 321, 344–345 | B-801–806 i 815–820 wiążą odczyt, komunikat i metę z wizytą na zamkniętej trasie. Inna wizyta na tym samym kaflu ma osobny wynik. |
| S21 B-154–158, 161, S22 B-301–310, 316–325, 331–333, 337 | B-807–808 i 821–829 dodają granice między profilami, cenami i dobami oraz dobór wyjazdu lub hali według kierunku obsługi. |
| S21 B-186–187, S22 B-334–335 | B-809 i 830–834 korzystają z kolumny oraz łączników. Odbiór dotyczy konfliktów wlotów, faz i zmiany pasa. |
| S21 B-144–147, 164–166, 182, 190–191, 232–233, S22 B-311–314, 326–330, 339–342 | B-810–813 i 835–841 sprawdzają przejścia między stanami urządzenia, napędu, akustyki i pogody. |
| S21 B-106, 155, 177, 225, 250, S22 B-315, 336, 338, 343–344 | B-814 i 842–846 kontrolują ciągłość konkretnej wizyty, komunikatu, danych i zasobów. Przejrzano UI-01–18 z codex-ui-projekt-s25. Nie zlecamy budowy ekranów, motywu ani układu. |

Granice z późniejszymi falami — B-801 wymusza zmianę celu podczas planowania na bazie B-516, B-802 koreluje ślad B-515 z wizytą, B-815 mierzy oczekiwanie klas z B-520. B-809 rozwija scenariusz B-411 o deterministyczną rezerwację z AI 11. B-813 dokłada przełączenie perspektywy do pogłosu B-539. B-806 dotyczy przejazdu podczas odczytu, B-701 postoju na placu. Przed przydziałem porównać testy po integracji fal 26–27.

## Propozycja fali 18

Numer fali zgodny ze zleceniem, identyfikatory kart g27 odróżniają ją od historycznych fal. Karty w `artifacts/codex-game-backlog27-s25/zadania/B-801.md` do `B-815.md`.

1. Najpierw B-802, 803 i 815. Zachować ślad kontrolny bez wymuszenia prefetchu. Potem B-801 i powtórka przy identycznym harmonogramie odczytów.
2. B-804–806 i 814 sprawdzić na tym samym planie z powtórzonym Białymstokiem. B-807–808 dołączyć przed próbą płatnego kursu. B-809 pozostaje na makiecie.
3. B-810–813 odebrać na torze F. Następnie lider w playerze porównuje z C oba cele s8 i tykocin z `-stream 1 -autopilot route -speed 80 -nav_log 1` według raportu P1. Oddzielić zimny i ciepły odczyt oraz obciążenie równoległe. Zanotować wersję, p95/p99 klatki, pamięć, odczyty procesu, aktywację i zapas Ready. Osobno przejechać pełną pętlę z zapisem i bez. Zatrzymanie na niegotowej drodze, utrata podłoża, zła wizyta lub podwójna wypłata blokują odbiór. Progi wydajności według docs/03 pozostają WORKING_VALUE.

