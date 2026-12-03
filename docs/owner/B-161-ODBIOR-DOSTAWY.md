# B-161 · odbiór ekonomii jednej dostawy

Projekt kryteriów dla vertical slice. Wizja prowadzi od wyboru zlecenia przez podpięcie naczepy, jazdę i manewr pod rampą do dostawy, wypłaty i zapisu. Projekt obejmuje ostatnie trzy kroki. [Wizja i zakres](../01_WIZJA_I_ZAKRES.md#zakres-pierwszej-wersji-vertical-slice)

## Stan bazowy

- W audytowanej bazie `0d7d0e871` katalog zawiera 13 definicji, wszystkie z `surveyAccepted=false`. Oferta wymaga m.in. odebranego placu, obecności na punkcie odbioru z pasującą naczepą i dostępności scen. Kod planuje legalną trasę. Wybór przewozu przekazuje `remember: false` do `NavigationService.StartTrip`. Zwykła trasa może zapisać wybór w `nav.trip`. [Katalog](../../game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json) · [NavTrip.DeliveryAvailable](../../game/Assets/_Project/UI/Navigation/NavTrip.cs) · [NavStreamFollower.StartTrip](../../game/Assets/_Project/Gameplay/NavStreamFollower.cs) · [NavigationService](../../game/Assets/_Project/UI/Navigation/NavigationService.cs) · [ADR 0302](../adr/0302-gps-trasa-przez-wiele-kafli.md)
- `RouteTracker` ustawia `Arrived` na podstawie pozostałej odległości po trasie i odchylenia od niej. Flaga obsługuje m.in. komunikat „Cel osiągnięty” i diagnostykę dojazdu. Odbiór pod rampą, wypłata i trwałe rozliczenie pozostają do wdrożenia. [RouteTracker](../../game/Assets/_Project/Core/Navigation/RouteTracker.cs) · [MiniMapView](../../game/Assets/_Project/UI/Navigation/MiniMapView.cs) · [Projekt ofert etapu 1](../adr/DRAFT-etap1-zlecenia.md)
- Raport `artifacts/codex-jobs-etap1-s25/WYNIKI.md` odnotował 3 definicje i 0 aktywnych ofert. Raport `artifacts/codex-jobs-etap26-s25/WYNIKI.md` udokumentował wzrost do 13 definicji i 0 aktywnych nowych ofert. Oba dotyczą przygotowania ofert i legalności trasy.

## Dane próby offline

Użyj kopii syntetycznego profilu w katalogu tymczasowym. `D` to identyfikator **przyjętego kursu**, zachowany po restarcie i przy każdym ponowieniu. `T` to identyfikator definicji z katalogu. Zapis testowy przechowuje stan kursu i saldo. Licz wpisy wypłaty dla `D` oraz odczytuj stan i saldo ze świeżo otwartego zapisu, po zamknięciu poprzedniego procesu.

`S` oznacza saldo początkowe, a `W` oznacza wypłatę przekazaną jako dane testu. Ilość wypłat jest warunkiem odbioru. Kwota i waluta w grze pozostają do decyzji właściciela. Warunki zaliczenia manewru pod rampą są `UNVERIFIED`. W próbie offline podstaw kontrolowane zdarzenie potwierdzenia odbioru dla `D`.

| Próba | Zdarzenie i stan wejściowy | Oczekiwany wynik projektu | Stan wdrożenia w bazie |
|---|---|---|---|
| 1 | Przyjmij kurs `D` z definicji `T`, zaczynając od salda `S`. | Kurs aktywny, 0 wypłat dla `D`, saldo `S`. | Przyjęcie uruchamia trasę GPS. Brak trwałego ID przyjętego kursu i księgowania. |
| 2 | GPS zgłasza `Arrived` podczas aktywnego `D`. Odbiór pod rampą jeszcze niepotwierdzony. | Kurs aktywny, 0 wypłat dla `D`, saldo `S`. | Flaga dojazdu i komunikat GPS są obsługiwane. Brak kroku odbioru ładunku. |
| 3 | Potwierdź odbiór ładunku dla aktywnego `D`. | Kurs rozliczony. Trwały zapis zawiera 1 wypłatę dla `D` i saldo `S + W`. Sukces można potwierdzić po utrwaleniu całości. | Do wdrożenia. |
| 4 | Zgłoś ten sam odbiór ponownie w tym samym procesie. | Wynik „już rozliczony”, 1 wypłata dla `D`, saldo `S + W`. | Do wdrożenia. |
| 5 | Uruchom nowy proces na zapisie z próby 3 lub 4. | Odczyt przywraca rozliczone `D` i saldo `S + W`. Sam start nie księguje wypłaty ponownie. | Do wdrożenia. |
| 6 | Po próbie 5 zgłoś ponownie odbiór z tym samym `D`. | Wynik „już rozliczony”, 1 wypłata dla `D`, saldo `S + W`. | Do wdrożenia. |
| 7 | Na świeżej kopii przerwij próbę 3 tuż przed trwałym zatwierdzeniem zapisu. Otwórz zapis w nowym procesie i ponów odbiór. | Po przerwaniu odczyt daje aktywny `D`, saldo `S` i 0 wypłat. Po powtórzeniu odczyt daje rozliczony `D`, saldo `S + W` i 1 wypłatę. | Do wdrożenia. |
| 8 | Na świeżej kopii przerwij próbę 3 po trwałym zatwierdzeniu, przed odpowiedzią o sukcesie. Otwórz zapis w nowym procesie i ponów odbiór. | Po przerwaniu i po powtórzeniu odczyt daje rozliczony `D`, saldo `S + W` i 1 wypłatę. | Do wdrożenia. |

Próby 7 i 8 sprawdzają spójność zapisu salda ze stanem kursu. Odtworzenie zapisu, w którym przetrwał tylko jeden z tych skutków, oznacza FAIL. Identyfikator definicji `T` może być wspólny dla różnych przyjętych kursów. Duplikat rozpoznaje się po `D`.

## Kryterium odbioru

**Odbiór B-161 teraz.** Przejrzeć tabelę względem wizji, kodu dojazdu GPS i ścieżki zapisu preferencji trasy. Dla każdej próby sprawdzić, czy ma dane wejściowe, obserwowalny wynik i oddzielny stan wdrożenia. Kwota i waluta muszą pozostać otwarte.

**Odbiór implementacji później.** Wykonać 8 prób offline na rzeczywistej logice rozliczenia i zapisu, w tym z kontrolowanym przerwaniem zapisu. Raport ma zawierać ID kursu, stan po odczycie, saldo względem `S` i liczbę wypłat. W Unity po imporcie odpowiednich scen wybrać ofertę z odebranym placem i przejechać od punktu odbioru przez komunikat GPS do potwierdzenia pod rampą. Udokumentować wynik przed potwierdzeniem, po potwierdzeniu i po restarcie na kopii profilu.
