# S22 · Od wyboru przewozu do wznowienia kursu na PC

Punktem odniesienia jest bb5639597. Najpierw zamykamy pętlę etapu 5 na syntetycznym placu. Rozszerzenia kariery i sieci firm są propozycjami na później. Odbiór na placu nie potwierdza przejezdności prawdziwej trasy ani wydajności klasy PC.

## Skąd ten zakres

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [bramki 2, 5–8](../03_ETAPY_I_BRAMKI.md) łączą manewr, ładunek, wypłatę i wznowienie. W Gameplay/DeliveryLedger.cs są Accept i ConfirmUnload. Wyszukanie DeliveryLedger w C# wskazuje tylko definicję i Tests/PlayMode/DeliveryLedgerTests.cs. Trzeba doprowadzić do księgi zdarzenia z jazdy.
- [Architektura §2–3](../10_ARCHITEKTURA_I_DLC.md) wyznacza stabilne ID, wersjonowanie i globalne współrzędne double. UI/Navigation/NavTrip.cs zawiera już cargoPreset, pickupX/Y, goalX/Y i odcinki trasy. Katalog firm ma je uzupełnić. Bez pobierania paczek.
- [Decyzje](../11_DECYZJE_WLASCICIELA.md) D56, D73, D90, D92 i D101 oraz [projekt HUD §2–5](../design/HUD-MENU-PC-0283.md) wyznaczają wejście PC, widok z fotela, poziom kabiny i kolejność prac. Traffic nie zawiera jeszcze plików C#. D101 blokuje również zaparkowane auta. Puste stanowisko do manewru gracza można badać osobno.

## Kontrola powtórzeń

Porównano cel i wynik odbioru z opisami 253 wierszy S21. Liczbę można odtworzyć poleceniem `rg -c '^\| B-\d{3} \|' docs/owner/BACKLOG-S21.md`. [S21](BACKLOG-S21.md) pozostaje rejestrem wcześniejszych usterek, także tych czekających na ponowny import według raportu triage14. Granice zakresu podano niżej.

| Sąsiednie pozycje S21 | Co odróżnia S22 |
|---|---|
| B-040, 154–158, 209, 220–221 | ID firmy, manewr i trwałe rozliczenie po wyborze oferty. Bez audytu bram, skanowania ofert ani poprawiania szwów. |
| B-071, 077, 142, 167–168, 244–248 | Ocena obrysu przy dostawie, przyjęcie paliwa i dni symulacji. Bez powtórki próby cofania, kalibracji spalania, korekty kotwicy słonecznej czy pomiaru hamowania. |
| B-037, 186–187 | Pusty parking gracza, a dopiero po D101 kolumna agentów i rezerwacja zatoki. [Ślady gracza](../traffic/B-187.md) dotyczą ronda, STOP i sygnalizacji. |
| B-181, 183–184 | [B-183](../reports/B-183-POGODA-I-PRZYCZEPNOSC.md) definiuje próbki stanów. Tu dochodzi czas przejścia i zapis fazy pogody, bez zmiany mapowania tarcia i pracy piór. |
| B-098, 100–105, 162–163, 188–193, 231–233 | Prowadzenie już na placu, dodatkowy przystanek, profile widoku, obsługa kursu i wygaszanie kolejki głosu. Bez naprawiania planera, nawigacji po ustawieniach czy miksu głosu. |
| B-115, 235–238, 249–253 | Przypisanie klatek do zdarzeń kursu i ograniczenie liczby wierszy UI. Bez zmian parsera, progów PC ani publikacji trendu. |

## Jak czytać plan

Ścieżki względem `game/Assets/_Project/`. Znak + oznacza nowy plik. W pierwszej fali drugi plik to kontekst tylko do odczytu. Do każdej pozycji dochodzi test o nazwie funkcji w Tests/EditMode lub Tests/PlayMode. S oznacza pojedynczą regułę, M współpracę kilku stanów lub komponentów, L integrację między systemami. To szacunki WORKING_VALUE. Zależności oznaczają wcześniejsze wyniki wymagane do odbioru. „Nie” dotyczy opisanego prototypu. „Tak” blokuje start do rozstrzygnięcia wskazanej sprawy, również gdy zależność pośrednia jej wymaga.

Domyślnie test offline w EditMode z danymi w pamięci i plikami tymczasowymi. Jazdę, audio i widoki sprawdzaj w PlayMode na syntetycznym placu DrivingLab. Poza B-344 nie wyciągaj wniosków o wydajności PC z edytora. Przy zmianach wizualnych obowiązuje [bramka wizualna](../06_GRAFIKA_ANTI_AI_SLOP.md) i porównanie PNG High clear/overcast przed i po. Kwoty, czasy, geometria, progi i ceny w próbach to WORKING_VALUE. Nazwy miejsc wyznaczają scenariusz, lokalizacje i dostęp drogowy są UNVERIFIED.

### Elementy pętli do niezależnego odbioru

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-301 | **Kolejność czynności** — Przejść od przyjęcia przez sprzęgnięcie i dojazd do rozładunku bez pominięcia etapu. | + `Gameplay/DeliveryFlow.cs`, `Gameplay/DeliveryLedger.cs` | Odtwórz sekwencję przyjęcie, sprzęg, rampa, potwierdzenie. Przed sprzęgiem rampa niczego nie odblokowuje. Odpięcie przed rozładunkiem cofa do sprzęgania. Powtórzenie zdarzenia nie przesuwa dalej. | M | — | Nie |
| B-302 | **Właściwa naczepa** — Rozpoznać, czy podpięto naczepę przypisaną do kursu. | + `Gameplay/TrailerMatch.cs`, `Vehicle/Physics/Components/FifthWheel.cs` | Podaj wymagane ID i obserwowane ID oraz Coupled. Tylko zgodna para przy zamkniętym siodle daje gotowość. Zmiana ID podczas postoju i brak ID ją odbierają. | S | — | Nie |
| B-303 | **Obrys pod rampą** — Wiedzieć, kiedy cała naczepa mieści się na stanowisku. | + `Gameplay/DockEnvelope.cs`, `Vehicle/Physics/Definitions/TrailerDefinition.cs` | Na obróconym prostokącie sprawdź cztery narożniki rzutu i kierunek tyłu. Przyjmij obrys na granicy, odrzuć wystający narożnik oraz wjazd przodem. Przesunięcie obu figur zachowuje wynik. | M | — | Nie |
| B-304 | **Bezpieczny rozładunek** — Uniknąć oddania towaru przy przejeździe przez stanowisko. | + `Gameplay/UnloadGate.cs`, `Vehicle/Physics/VehicleModel.cs` | Podaj zgodność rampy, obrys, postój i hamulec postojowy jako niezależne sygnały. Zmień każdy z prawdziwego na fałszywy osobno. Każda próba blokuje potwierdzenie i zwraca właściwy powód. | S | — | Nie |
| B-305 | **Kwit wypłaty** — Odczytać kwotę za konkretny kurs również po restarcie. | + `Gameplay/DeliveryReceipt.cs`, `Gameplay/DeliveryLedger.cs` | W pliku tymczasowym przyjmij dwa kursy tej samej definicji, opłać jeden. Po ponownym Read pokaż kwotę tylko dla opłaconego GUID. Oddziel wypłatę zerową od oczekującej i obcego ID. Odczyt nie zmienia pliku. | S | — | Nie |
| B-306 | **Punkt wznowienia** — Zachować miejsce zestawu mimo przesunięcia początku świata. | + `Core/DriveCheckpoint.cs`, `Core/FloatingOrigin.cs` | Zapisz wersję, region, drogę, pas, globalne pozycje double i kierunki obu członów oraz ID kursu. Po przejściu przez JSON odtwórz przy innym początku. Porównaj globalne dane i względny kąt. Odrzuć brak regionu i NaN i nieskończoności. | M | — | Nie |
| B-307 | **Ochrona nowszej kariery** — Nie utracić postępu po otwarciu zapisu starszym buildem. | + `Core/SaveVersionGate.cs`, `Core/Settings/UserJson.cs` | Wczytaj nagłówki znanej, przyszłej i brakującej wersji. Tylko obsługiwana wersja dopuszcza zapis. Po próbie autozapisu porównaj bajty obu chronionych plików i powód odmowy. | S | — | Nie |
| B-308 | **Wjazd do firmy** — Trafić do właściwego wjazdu magazynu w Białymstoku. | + `Gameplay/CompanyDirectory.cs`, `Gameplay/RegionCatalog.cs` | Utwórz wersjonowany katalog dwóch fikcyjnych firm z tym samym lokalnym numerem bramy. Klucz region, firma, brama wybiera właściwą pozycję globalną. Duplikat pełnego klucza zgłoś przed rozpoczęciem kursu. | M | — | Nie |
| B-309 | **Miejsce na odpoczynek** — Wybrać pustą zatokę, która mieści cały zestaw. | + `Gameplay/TruckBayFit.cs`, `Gameplay/DrivingLabLayout.cs` | Dla syntetycznego parkingu na wylocie z Białegostoku porównaj długość, szerokość i zadany zapas. Odrzuć zatokę za krótką lub za wąską, przyjmij dokładne minimum. Bez symulacji innych aut. | S | — | Nie |
| B-310 | **Bilans tankowania** — Wiedzieć, ile paliwa faktycznie dolano na stacji. | + `Gameplay/RefuelVolume.cs`, `Vehicle/Physics/VehicleModel.cs` | Dla podanych pojemności, stanu i żądania zwróć dolaną objętość oraz stan końcowy. Przelew ogranicz do wolnego miejsca, pełny zbiornik daje zero. Ujemne żądanie nie zmienia stanu. Bez cennika. | S | — | Nie |
| B-311 | **Narastanie deszczu** — Poczuć stopniową zmianę warunków podczas opadu i schnięcia. | + `Core/RainTransition.cs`, `Core/RoadWetness.cs` | Dla podanych czasów zwilżania i schnięcia porównaj jeden krok z podzielonym krokiem w granicy precyzji float. Odwróć opad w połowie bez skoku. Pauza zatrzymuje przebieg, wynik mieści się w zakresie RoadWetness. | S | — | Nie |
| B-312 | **Zegar kursu** — Zachować porę dnia po pauzie i przejeździe przez północ. | + `Input/TripClock.cs`, `Input/CabInstrumentModels.cs` | Oprzyj licznik dni na GameClock. Podaj czas startu i upływ symulacji. Przejdź z 23.59 do 00.01 i sprawdź zmianę dnia. Pauza nie dodaje minut. Po serializacji ułamka minuty kontynuacja daje ten sam wynik co ciągły przebieg. | S | — | Nie |
| B-313 | **Ostatni odcinek do rampy** — Rozróżnić dotarcie pod bramę od zakończenia dostawy. | + `Core/YardGuidance.cs`, `UI/Navigation/NavTrip.cs` | Dla pozycji poza placem, za bramą i pod rampą zwróć kolejno cel drogowy, identyfikator stanowiska i instrukcję postoju. Wyjazd bez dostawy przywraca cel drogowy. Żaden stan nie ogłasza wypłaty. | S | — | Nie |
| B-314 | **Sygnał zatrzaśnięcia** — Usłyszeć pojedyncze potwierdzenie zamknięcia siodła. | + `Gameplay/CouplingCueGate.cs`, `Vehicle/Physics/Components/FifthWheel.cs` | Zasil bramkę stanami otwarte, zamknięte, zamknięte, otwarte, zamknięte. Oczekuj dwóch impulsów zamknięcia. Inicjalizacja już sprzęgniętego zestawu po wczytaniu pozostaje cicha. Bez dodawania próbek. | S | — | Nie |
| B-315 | **Płynność przy dostawie** — Wykryć przycięcia dokładnie w chwili przyjęcia i wypłaty. | + `Telemetry/DeliveryFrameWindow.cs`, `Telemetry/PcMetricsMath.cs` | Przypisz syntetyczne czasy klatek do nazwanych przedziałów od początku włącznie do końca wyłącznie. Wstrzyknięty skok na granicy ma trafić tylko do kolejnego etapu. Raportuj liczbę i maksimum, pusty etap oznacz jako brak danych. | M | — | Nie |

### Integracja zlecenia i zapisu

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-316 | **Przyjęcie przewozu** — Zarezerwować kurs z mapy bez podwójnego wpisu. | `Gameplay/NavStreamFollower.cs`, `Gameplay/DeliveryLedger.cs` | Potwierdź dwukrotnie tę samą ofertę przed odświeżeniem UI. Jest jeden GUID w księdze i w aktywnym kursie. Wycofanie przed potwierdzeniem nie tworzy wpisu. | M | B-301 | Nie |
| B-317 | **Odbiór na placu** — Podjechać ciągnikiem pod wyznaczoną firankę i ruszyć z nią. | `Gameplay/DrivingLabBootstrap.cs`, `Vehicle/Runtime/TrailerBody.cs` | Na placu podjedź poza tolerancją siodła, następnie w osi. Dopiero fizyczne sprzęgnięcie właściwego egzemplarza przełącza kurs na dojazd. Rozpięcie cofa etap. | L | B-302, B-316 | Nie |
| B-318 | **Masa z manifestu** — Poczuć różnicę między pustym powrotem a pełnym kursem. | `Vehicle/Physics/CombinationModel.cs`, `UI/Navigation/NavTrip.cs` | Przez adapter Gameplay załaduj dwa presety cargoPreset na postoju. Porównaj sumę reakcji po ustaleniu z ciężarem zestawu w tolerancji solvera. Rozładunek przywraca tarę. Nie dodawaj zależności Vehicle od UI. | L | B-317 | Nie |
| B-319 | **Oddanie przy rampie** — Dokończyć manewr i odebrać wynagrodzenie. | `Gameplay/DrivingLabBootstrap.cs`, `Gameplay/DeliveryLedger.cs` | Na placu przejedź przez cel, potem zaparkuj i potwierdź dwa razy. Tylko druga faza daje wypłatę, przyrost salda równy jednej kwocie testowej i zwolnienie ładunku. | L | B-303, B-304, B-305, B-318 | Nie |
| B-320 | **Powrót po awarii** — Wznowić przerwany kurs bez ponownego zarobku. | `Gameplay/GameBootstrap.cs`, `Gameplay/DeliveryLedger.cs` | Wstrzyknij przerwanie przed ConfirmUnload i po nim przed zapisem etapu. Uruchom świeżą sesję z plików. W pierwszej można dokończyć, w drugiej kwit zamyka kurs. Saldo po obu ścieżkach identyczne. | L | B-306, B-307, B-319 | Nie |
| B-321 | **Brak regionu** — Wrócić bezpiecznie do bazy po zmianie zestawu regionów. | `Gameplay/RegionCatalog.cs`, `Gameplay/GameBootstrap.cs` | Usuń region z atrapy katalogu. Zaproponuj bazę, zachowaj oryginalny slot i wstrzymaj kurs bez wypłaty. Przywróć region i otwórz pierwotny zapis. | M | B-320 | Nie |

### Ekonomia, kariera i firma po decyzji właściciela

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-322 | **Koszt paliwa** — Ocenić zysk z przewozu po zakupie paliwa. | `Gameplay/DeliveryLedger.cs`, + `Gameplay/DeliveryReceipt.cs` | Dla zadanej ceny i objętości zaksięguj jeden paragon mimo powtórzenia ID. Zysk kursu odpowiada wypłacie minus suma przypisanych paragonów. Obcy kurs nie zmienia wyniku. | M | B-310, B-319 | Tak — model kosztów i waluta |
| B-323 | **Stali klienci** — Otwierać kolejne oferty dzięki udanym dostawom. | + `Gameplay/CompanyDirectory.cs`, `Gameplay/DeliveryLedger.cs` | Dla progu testowego licz unikatowe opłacone GUID u danego klienta. Poniżej progu oferta zamknięta, na progu otwarta także po restarcie. Inny klient bez zmian. | M | B-308, B-320 | Tak — zasady progresji |
| B-324 | **Własna firma** — Prowadzić osobne przedsiębiorstwa na jednym komputerze. | `Gameplay/GameBootstrap.cs`, `Gameplay/DeliveryLedger.cs` | Załóż dwa profile o takiej samej nazwie wyświetlanej. Zmiana firmy przełącza saldo, kurs i historię według ID. Po restarcie żaden kwit nie przechodzi między profilami. | L | B-320 | Tak — zakres zarządzania firmą |
| B-325 | **Raport dnia** — Sprawdzić wynik firmy po zakończeniu dnia jazdy. | `UI/Navigation/FullMapView.cs`, `Gameplay/DeliveryLedger.cs` | Przypisz dwa kwity po różnych stronach północy do dni symulacji. Podsumowania sumują się do zmiany salda firmy, otwarty kurs nie daje przychodu. | M | B-312, B-322, B-324 | Tak — rozliczanie dni |

### Jazda, skrzynia i warunki na trasie

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-326 | **Powód odmowy biegu** — Zrozumieć, dlaczego skrzynia nie przyjęła redukcji. | `Vehicle/Physics/Components/AmtController.cs`, `UI/CabDisplays/CabDisplayState.cs` | Wymuś redukcję grożącą nadmiernymi obrotami i dozwoloną redukcję. Pierwsza zwraca przyczynę przy wzroście RejectedShiftCount, druga czyści komunikat. Zachowaj przełożenia. | M | — | Nie |
| B-327 | **Ćwiczenie cofania** — Po manewrze sprawdzić, gdzie naczepa ścięła łuk. | `Gameplay/DrivingLabLayout.cs`, `Vehicle/Physics/TrailerModel.cs` | Zapamiętaj ślad wewnętrznego tylnego narożnika i pokaż pierwsze przekroczenie linii po zatrzymaniu. Dla lustrzanej próby strona zmienia się, dla czystego przejazdu brak naruszeń. | M | B-303 | Nie |
| B-328 | **Trening pracy sprzęgła** — Porównać nagrzewanie podczas pełzania i postoju. | `Gameplay/DrivingLabBootstrap.cs`, `Vehicle/Physics/Components/AmtController.cs` | Na końcu ćwiczenia pokaż przyrost ClutchEnergyJ i maksimum ClutchTempC zgodne ze śladem solvera. Ponowienie resetuje statystykę bez zerowania temperatury fizycznej. | M | — | Nie |
| B-329 | **Zmierzch w trasie** — Dojechać do magazynu przy stopniowo gasnącym świetle. | `Gameplay/GameBootstrap.cs`, `UI/CabDisplays/SolarClock.cs` | Na scenie testowej przejdź przez kotwice dnia i zmierzchu z zegarem kursu. Sprawdź ciągłość kierunku słońca i brak zmiany na pauzie. Wznowienie przywraca tę samą fazę bez zmiany D100. | L | B-312, B-320 | Nie |
| B-330 | **Deszcz w połowie kursu** — Przejechać powtarzalny odcinek z opadem, przerwą i schnięciem. | `Gameplay/DrivingLabBootstrap.cs`, `Core/RoadWetness.cs` | Podłącz harmonogram do zegara placu. Zapis w trakcie schnięcia i wznowienie odtwarzają ten sam ciąg próbek co przejazd ciągły. Zachowaj oddzielne wejścia szyby i drogi z B-183. | M | B-311, B-312, B-320 | Nie |

### Białystok i Podlasie

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-331 | **Dostawa na Podlasiu** — Wybrać kurs z przemysłowego Białegostoku do fikcyjnego odbiorcy w Wasilkowie. | + `Gameplay/CompanyDirectory.cs`, `UI/Navigation/NavTrip.cs` | Na grafie testowym połącz magazyn i odbiorcę, rozróżnij bramę wjazdową i rampę. Zamiana kierunku wymaga osobnego wpisu odbioru. Bez aktywowania prawdziwych ofert. | M | B-308, B-316 | Nie |
| B-332 | **Postój na trasie** — Przerwać kurs na parkingu i ruszyć dalej z tego samego stanowiska. | `Gameplay/DrivingLabBootstrap.cs`, `Gameplay/GameBootstrap.cs` | W zatoce zatrzymaj cały zestaw i wznów po zamknięciu sceny. Odtwórz identyfikator miejsca, pozycję i ładunek. Sam wjazd kabiny nie zapisuje postoju ani dostawy. | M | B-309, B-320 | Nie |
| B-333 | **Dystrybutor na stacji** — Uzupełnić paliwo podczas przewozu bez kończenia kursu. | `Gameplay/DrivingLabLayout.cs`, `Input/CabInstrumentModels.cs` | Na syntetycznej stacji pod Knyszynem sprawdź zasięg wlewu i wyłączenie silnika. Poza zasięgiem lub podczas pracy silnika stan bez zmian. Poprawna operacja aktualizuje zbiornik i paragon. | L | B-310, B-322 | Tak — zasady tankowania |
| B-334 | **Kolumna AI** — Jechać obok ruchu, który płynnie rusza po zatorze. | + `Gameplay/Traffic/FollowingController.cs`, `Gameplay/DrivingLabLayout.cs` | Na prostej ustaw kolumnę agentów bez gracza. Zatrzymaj prowadzącego, potem rusz. Kolejność pozostaje stała, obrysy nie zachodzą na siebie, ostatni agent wznawia jazdę. | L | — | Tak — odblokowanie D101 |
| B-335 | **Zjazd z pasa** — Bezpiecznie ominąć kolejkę AI wjeżdżającą na parking. | + `Gameplay/Traffic/BayQueue.cs`, + `Gameplay/Traffic/FollowingController.cs` | Przydziel ostatnią wolną zatokę dwóm agentom w tym samym kroku. Wjazd dostaje tylko jeden, drugi pozostaje na trasie. Po wyjeździe rezerwacja znika. | L | B-309, B-334 | Tak — odblokowanie D101 |

### HUD, nawigacja, audio i ustawienia PC

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-336 | **Panel manewru** — Odczytać z fotela, co blokuje rozładunek. | `UI/Driving/DrivingHud.Desktop.cs`, + `Core/YardGuidance.cs` | Na placu pokaż kolejno złą rampę, brak postoju i gotowość. Na 16:9 i 32:9 tekst mieści się poza lusterkami, pasek w wyposażonej kabinie pozostaje ukryty zgodnie z D90. | M | B-313, B-319 | Nie |
| B-337 | **Przystanek po drodze** — Poprowadzić zestaw przez parking bez utraty odbiorcy. | `UI/Navigation/FullMapView.cs`, `UI/Navigation/NavTrip.cs` | Na grafie z objazdem wstaw i usuń punkt pośredni. Po minięciu parkingu następnym celem jest odbiorca. Brak legalnego dojazdu pozostawia pierwotną trasę i GUID. | L | B-309, B-316 | Nie |
| B-338 | **Lista czynności na padzie** — Obsłużyć przyjęcie i rozładunek bez myszy. | `UI/Navigation/FullMapView.cs`, `Input/Display/MenuCommandMap.cs` | Na atrapach ofert przejdź padem od wyboru do potwierdzenia. Anulowanie przywraca fokus tej samej ofercie. Przytrzymanie przycisku nie zatwierdza kolejnego okna. | M | B-319 | Nie |
| B-339 | **Dźwięk sprzęgu w kabinie** — Usłyszeć zatrzaśnięcie z perspektywy kierowcy i z zewnątrz. | `Gameplay/TruckAudioController.cs`, + `Gameplay/CouplingCueGate.cs` | Podepnij własny impuls testowy. W rejestracji PCM jest jeden początek na sprzęgnięcie, zmiana kamery nie odtwarza go ponownie. Zweryfikuj drogę przez filtr kabiny bez zmiany celu D92. | M | B-314, B-317 | Nie |
| B-340 | **Cisza na placu** — Uniknąć spóźnionych poleceń głosowych przy cofaniu. | `Gameplay/NavStreamFollower.cs`, `Core/Navigation/NavVoicePlayer.cs` | Wstaw oczekujący skręt przed wjazdem. W trybie rampy usuń zaległy komunikat. Po wyjeździe słychać dopiero nowe polecenie, preferencje głośności bez zmian. | M | B-313, B-316 | Nie |
| B-341 | **Profile manewrowe** — Zapamiętać osobne ustawienie lusterek do cofania. | `UI/Settings/PcSettingsPanel.cs`, `Core/Settings/PcSettingsData.cs` | Zapisz różne ustawienia dla jazdy i cofania. Sekwencja D–R–D przywraca poprzedni widok. Starszy plik dziedziczy aktualny zestaw w obu trybach. Sprawdź po restarcie. | M | — | Nie |
| B-342 | **Próba osi przed kursem** — Sprawdzić pedały w menu bez poruszania pojazdem. | `UI/ControlSettingsPanel.cs`, `Input/WheelAxis.cs` | Podaj syntetyczne minimalne, środkowe i maksymalne sygnały, także odwrócone. Podgląd pokazuje wyjście po kalibracji, odłączenie wygasza odczyt. Brak komend do napędu. | M | — | Nie |

### Wydajność i stabilność wznowienia

| ID | Cel gracza | Pliki | Odbiór | Rozmiar | Zależy od | Decyzja właściciela |
|---|---|---|---|---|---|---|
| B-343 | **Budżet historii kursów** — Przewijać długą listę kwitów bez tworzenia całej listy widoków. | `UI/Navigation/FullMapView.cs`, + `Gameplay/DeliveryReceipt.cs` | Zwiększ liczbę wpisów przy stałym oknie. Liczba utworzonych wierszy pozostaje ograniczona widocznymi i jawnym buforem. Po przewinięciu pierwszy i ostatni GUID zgadzają się z księgą. | M | B-305, B-319 | Nie |
| B-344 | **Pomiar pętli PC** — Wskazać etap dostawy odpowiedzialny za najdłuższą klatkę. | `Telemetry/PcFrameMetricsRecorder.cs`, + `Telemetry/DeliveryFrameWindow.cs` | Na placu w Windows Player zapisz osobny plik etapów i porównaj maksima z surowym CSV dla tych samych ramek. Niepełny etap oznacz jako niepełny. Bez zrzutów w przebiegu pomiarowym. | M | B-315, B-319 | Nie |
| B-345 | **Wznowienie fizyki** — Po wczytaniu na pochyłym stanowisku uniknąć skoku naczepy. | `Vehicle/Runtime/VehicleBody.cs`, `Vehicle/Runtime/TrailerBody.cs` | Na pochyłym placu porównaj krok po odtworzeniu z ciągłą próbą postoju. Sprawdź Coupled, postojowy i błąd siodła w istniejącej tolerancji solvera. Niespójna para pozycji blokuje start. | L | B-317, B-320 | Nie |

## Propozycja fali 15

**B-301–315** można rozdzielić między osobne worktree. Każda karta dostarcza regułę produkcyjną i test. Lider scala najpierw B-301–305 (przebieg), następnie B-306–312 (dane i czas), wreszcie B-313–315 (informacja i pomiar). Przed integracją uzgodnić wspólny GUID z DeliveryLedger i oddzielić go od tekstowego ID definicji. Testy tych reguł nie zamykają etapu 5.

Karty znajdują się w `artifacts/codex-game-backlog22-s25/zadania/`. Po fali uruchomić B-316 → B-317 → B-318 → B-319 → B-320 → B-345. Odbiór łączny to jeden kurs z przerwaniem przy wypłacie, jednym kwitem i poprawnie odtworzonym zestawem. Równolegle po B-319 można zmierzyć B-344. Ekonomia rozszerzona i ruch nie blokują tej ścieżki.
