# Jeden kurs PC · plan integracji S25

Stan 51ba5dd64b. Helium P-01/W-05 i Codex TOP 7 wymagają przejazdu z restartem i pojedynczą wypłatą. Odbiór zaczyna się na placu z podpiętą właściwą naczepą. Gracz potwierdza ofertę, jedzie z GPS, wznawia kurs po zamknięciu gry, cofa pod rampę z kabiny, zaciąga hamulec, potwierdza rozładunek i po kolejnym uruchomieniu widzi pokwitowanie, saldo oraz możliwość następnego kursu. Tankowanie i kolejny dzień poza tym odbiorem.

## Co zachować przy K-02

Ścieżki względem game/Assets/_Project. Zachować zależności przechodnie, zasoby, komponenty dołączane przez bootstrap i testy. Stan po zewnętrznym sprzątaniu UNVERIFIED. Powtórzyć kompilację i próbę pełnego kursu na SHA po integracji.

- UI/Navigation/FullMapView.cs:94 przekazuje NavigationService.RequestTrip do DispatchModel i DispatchBoard (UI/Skins). Gameplay/NavStreamFollower.cs:252–405 już skanuje, ponownie sprawdza pozycję i zestaw oraz uruchamia NavTrip. D105 i ADR 0966 wymagają wspólnej akcji dla obu skórek.
- Gameplay/Resources/Nav/cargo_trips.authored.json ma 13 ofert, zero surveyAccepted=true. UI/Navigation/NavTrip.cs wymaga odbioru. Kandydat dw669-palety (Bacieczki → Wiadukt, Cargo24t) ma cztery kafle i puste joins. To propozycja do pomiaru, dostępność w #12 UNVERIFIED. Zachować kontrolę requiredTiles. Jeśli lider wymaga korytarza Białystok–Knyszyn–Tykocin, potrzebna zmierzona definicja na tym korytarzu przed odbiorem.
- NavStreamFollower:265 tworzy globalne deliveries.bin. OfferAcceptance.TryConfirm już wywołuje Accept. Wstrzyknąć CompanyProfile.Store.Active.Ledger i zachować jeden GUID od przyjęcia do DeliveryReceipt. Saldo z CompanyProfile.Balance uwzględnia FuelLedger. CompanyDirectory wiąże firmę z placem. DeliveryLedger ma już format v2, CRC i .bak, Core/Settings/UserJson odrzuca duplikaty. Sprawdzić regresje audytu na bieżącym kodzie.
- DrivingLabBootstrap:227 instaluje TrailerPickup. DeliveryFlow prowadzi AwaitingCoupling → Driving → AtDock → Unloaded. ManifestLoad musi wskazywać ten sam GUID. RampSettlement.Evaluate/Confirm łączy DockEnvelope i UnloadGate z ConfirmUnload, ale w kodzie produkcyjnym brak new RampSettlement. Potrzeba obserwacji rzeczywistej rampy i akcji gracza.
- NavStreamFollower:405 ustawia remember tylko dla zwykłej trasy. DeliveryRecovery.AutoSave/Restore odtwarza etap z DriveCheckpoint i księgi. Potrzeba ponownego związania oferty, GPS i zestawu. Po Paid księga rozstrzyga nawet przy starszym checkpoint. Awaria między Accept i pierwszym zapisem wymaga uzgodnienia otwartego wpisu przed kolejnym Accept.
