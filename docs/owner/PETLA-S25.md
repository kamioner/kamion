# Jeden kurs PC · plan integracji S25

Stan 51ba5dd64b. Helium P-01/W-05 i Codex TOP 7 wymagają przejazdu z restartem i pojedynczą wypłatą. Odbiór zaczyna się na placu z podpiętą właściwą naczepą. Gracz potwierdza ofertę, jedzie z GPS, wznawia kurs po zamknięciu gry, cofa pod rampę z kabiny, zaciąga hamulec, potwierdza rozładunek i po kolejnym uruchomieniu widzi pokwitowanie, saldo oraz możliwość następnego kursu. Tankowanie i kolejny dzień poza tym odbiorem.

## Co zachować przy K-02

Ścieżki względem game/Assets/_Project. Zachować zależności przechodnie, zasoby, komponenty dołączane przez bootstrap i testy. Porównanie blobów z 020072849f (K-02) potwierdziło zgodność 14/14 plików z k02.txt. Według core.txt dla gry zachowano CompanyDirectory, DeliveryFlow, DeliveryLedger, DeliveryReceipt, ManifestLoad, NavStreamFollower, OfferAcceptance i TrailerPickup. Dzięki testom zostały CompanyProfile, DeliveryRecovery, DockEnvelope, FuelLedger, RampSettlement i UnloadGate. Powtórzyć kompilację i próbę pełnego kursu na SHA po integracji.

- UI/Navigation/FullMapView.cs:94 przekazuje NavigationService.RequestTrip do DispatchModel i DispatchBoard (UI/Skins). Gameplay/NavStreamFollower.cs:252–405 już skanuje, ponownie sprawdza pozycję i zestaw oraz uruchamia NavTrip. D105 i ADR 0966 wymagają wspólnej akcji dla obu skórek.
- Gameplay/Resources/Nav/cargo_trips.authored.json ma 13 ofert, zero surveyAccepted=true. UI/Navigation/NavTrip.cs wymaga odbioru. Kandydat dw669-palety (Bacieczki → Wiadukt, Cargo24t) ma cztery kafle i puste joins. To propozycja do pomiaru, dostępność w #12 UNVERIFIED. Zachować kontrolę requiredTiles. Jeśli lider wymaga korytarza Białystok–Knyszyn–Tykocin, potrzebna zmierzona definicja na tym korytarzu przed odbiorem.
- NavStreamFollower:265 tworzy globalne deliveries.bin. OfferAcceptance.TryConfirm już wywołuje Accept. Wstrzyknąć CompanyProfile.Store.Active.Ledger i zachować jeden GUID od przyjęcia do DeliveryReceipt. Saldo z CompanyProfile.Balance uwzględnia FuelLedger. CompanyDirectory wiąże firmę z placem. DeliveryLedger ma już format v2, CRC i .bak, Core/Settings/UserJson odrzuca duplikaty. Sprawdzić regresje audytu na bieżącym kodzie.
- DrivingLabBootstrap:227 instaluje TrailerPickup. DeliveryFlow prowadzi AwaitingCoupling → Driving → AtDock → Unloaded. ManifestLoad musi wskazywać ten sam GUID. RampSettlement.Evaluate/Confirm łączy DockEnvelope i UnloadGate z ConfirmUnload, ale w kodzie produkcyjnym brak new RampSettlement. Potrzeba obserwacji rzeczywistej rampy i akcji gracza.
- NavStreamFollower:405 ustawia remember tylko dla zwykłej trasy. DeliveryRecovery.AutoSave/Restore odtwarza etap z DriveCheckpoint i księgi. Potrzeba ponownego związania oferty, GPS i zestawu. Po Paid księga rozstrzyga nawet przy starszym checkpoint. Awaria między Accept i pierwszym zapisem wymaga uzgodnienia otwartego wpisu przed kolejnym Accept.

## Kolejność i odbiór

Numery określają kolejność integracji. Kolejka może wykonywać karty równolegle. Każda używa istniejących API, a brakujące wejścia izoluje w testach. 01 i 02 poprzedzają 03, 04 wymaga 02, 05 poprzedza manewr 06, 07 spina 02–06, 08 sprawdza całość po integracji. Bez wspólnego SHA wynik gracza pozostaje UNVERIFIED.

D107 dla każdej karty. Zakres edycji to wymienione pliki pod game/Assets/_Project, własne testy PetlaNN w Tests/EditMode lub Tests/PlayMode i tools/loop-runner/Tests, nowe .meta oraz STATUS.md. Kompiluj zmiany offline Roslyn/.NET, wykonaj dotnet test tools/loop-runner/Tests/LoopTests.csproj -c Release i potwierdź odkrycie własnych przypadków lub dołącz osobny wykonywalny test offline w artifacts zadania. Nie uruchamiaj Unity. Lider przy odbiorze wykona EditMode i PlayMode, dla zmian widoku visual-qa przed i po High clear/overcast z oceną PNG oraz przejazd w playerze Windows. Przed Unity obowiązuje slot heavy.

### codex-petla-01-s25 · Oferta i miejsca manewru
Pliki Gameplay/Resources/Nav/cargo_trips.authored.json i UI/Navigation/NavTrip.cs. Zweryfikuj dw669-palety na dostępnych danych korytarza. Powiąż odbiór, szwy, obrys i kierunek rampy, klienta, preset oraz uzgodnioną kwotę PLN z jednym ID definicji. Odbiór wymaga wykazania legalnej trasy zestawu i dostępnych scen. Bez pomiarów zostaw surveyAccepted=false i wypisz brakujące dane dla lidera. Offline sprawdź JSON i kwalifikację na poprawnej próbce, braku kafla, pustym szwie i przekroczeniu limitu masy.

### codex-petla-02-s25 · Jedna księga profilu
Pliki Gameplay/{CompanyProfile,OfferAcceptance,NavStreamFollower}.cs. Podepnij aktywny profil do przyjęcia, usuń tworzenie równoległej księgi w skanerze. Udostępnij ten sam profil dla rozładunku i odczytu. Zachowaj stare dane globalne, zablokuj niejednoznaczne przypisanie. Odbiór i test .NET na katalogach tymczasowych wymagają jednego GUID po dwukliku, izolacji dwóch firm, odmowy zmiany profilu podczas kursu i braku startu GPS przy błędzie zapisu.

### codex-petla-03-s25 · Potwierdzenie D105
Pliki UI/Navigation/FullMapView.cs i UI/Skins/DispatchBoard.cs. Pokaż klienta, cel, ładunek, kwotę i powód blokady z tego samego modelu w Dyspozytorni i Liście przewozowym. Zachowaj RequestTrip, potwierdź sukces dopiero po przyjęciu przez grę. Offline przetestuj DispatchModel z rejestratorem akcji. Zmiana skórki zachowuje wybór, odrzucona oferta pozwala ponowić próbę, podwójny klik wywołuje jedną akcję, zwykła nawigacja nie tworzy płatnego kursu.

### codex-petla-04-s25 · Zestaw na trasie
Pliki Gameplay/{TrailerPickup,ManifestLoad,TrailerMatch}.cs. Sprawdź powiązanie podpiętej naczepy i presetu z aktywnym GUID, także po przejściu kafla. Wykorzystaj istniejący bootstrap. Odbiór wymaga pojedynczego załadunku, stanu Driving i blokady dostawy po odpięciu. Offline odtwórz sekwencje Coupled, Detached, obca naczepa, ponowne podpięcie właściwej i powtórzenie zdarzenia. Sprawdź brak podwojenia masy i niezmienny GUID.

### codex-petla-05-s25 · Cofanie z kabiny D84
Pliki Camera/MirrorWindowLayout.cs, Vehicle/Runtime/RenderTextureMirror.cs i Rendering/Runtime/Truck/CabInteriorLighting.cs. Sprawdź profil PC i popraw wykazane problemy z widocznością w trakcie dojazdu do rampy. Offline sprawdź prostokąty obu lusterek względem safe area i HUD przy różnych proporcjach oraz aktywne odświeżanie na wstecznym. Lider porówna identyczne kadry kabiny przed i po, w obu pogodach, z widoczną deską, bokiem naczepy i krawędzią rampy podczas cofania. Zmierzyć koszt w playerze, bez wyłączania lusterek.

### codex-petla-06-s25 · Rozładunek i pokwitowanie
Pliki Gameplay/{RampSettlement,DockEnvelope,UnloadGate,DeliveryDockAdapter}.cs i UI/Skins/DeliveryReceiptView.cs. Utwórz RampSettlement dla aktywnego GUID z księgą profilu i stawką z przyjęcia. Podaj świeże obrysy. Akcja rozładunku dostępna w obu skórkach dopiero po zatrzymaniu właściwego zestawu w rampie z hamulcem postojowym. Pokaż DeliveryReceipt i saldo profilu. Offline sprawdź obcą rampę, ruch, brak hamulca, błędny manifest i dwuklik. Tylko poprawny przypadek daje Paid, powtórka nie zmienia salda ani nie ponawia efektów.

### codex-petla-07-s25 · Kontynuuj po restarcie
Pliki Gameplay/{DeliveryRecovery,YardResume,DeliveryResumeAdapter}.cs oraz metody odtworzenia w OfferAcceptance.cs i NavStreamFollower.cs po 02. Zapisuj powiązanie GUID, definicji, stawki, profilu, zestawu i odcinka przy przyjęciu i zmianie etapu. Odtwarzaj GPS i manifest bez Accept. Offline przerwij zapis po Accept, w Driving, AtDock i po Paid przed AutoSave. Otwartego wpisu bez checkpointu nie duplikuj, przy niepełnych danych pokaż błąd. Paid ma dać Unloaded bez ładunku. Uszkodzonego lub przyszłego zapisu nie nadpisuj. Sprawdź CRC, kopię i duplikaty kluczy.

### codex-petla-08-s25 · Próba całego kursu
Pliki tools/loop-runner/Tests/DeliveryAuditTests.cs i Tests/PlayMode/Petla08Tests.cs. Rozszerz TripRestartsAtDockAndAfterPayment o wznowienie w trasie i następne przyjęcie. Offline otwórz pliki na nowo po każdym przerwaniu, porównaj GUID, etap, liczbę wypłat i różnicę salda z ustaloną kwotą przy braku wydatków. Napisz PlayMode od kliknięcia przez GPS i rampę do odczytu pokwitowania, bez ręcznego podstawiania stanu końcowego. Lider na jednym SHA powtórzy przejazd z zamknięciem procesu, zachowa log GUID, kwotę, saldo przed i po, PNG obu skórek i widok cofania. Warunek odbioru to jedna wypłata po dwóch restartach i nowy GUID dla kolejnego kursu.
