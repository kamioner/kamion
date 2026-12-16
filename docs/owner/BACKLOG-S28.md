# BACKLOG-S28 • Jeden kurs przez Podlasie

Punktem odbioru dla lidera w #12/#13 jest powrót z ładunkiem przez Białystok → Knyszyn → Tykocin → S8 → Białystok. W tej kolejce odtwarzamy drogę na grafie testowym. W biurze gracz przyjmuje ofertę, po drodze może zmienić cel GPS, zatankować i zamknąć grę. Po powrocie ma odnaleźć ten sam zestaw, dostarczyć towar i móc wyjaśnić każdą zmianę salda. Gotowość rzeczywistych regionów pozostaje UNVERIFIED.

## Podstawa i granice

- [Wizja](../01_WIZJA_I_ZAKRES.md) i [bramki 1–2, 5–9](../03_ETAPY_I_BRAMKI.md) łączą odczucie jazdy jednym zestawem z pełną dostawą. [Architektura](../10_ARCHITEKTURA_I_DLC.md) i [ADR 0288](../adr/0288-petla-s8-dw671-tykocin.md) uzasadniają próby na oddzielnych paczkach regionów. Układ testowy jest umowny.
- [Decyzje](../11_DECYZJE_WLASCICIELA.md) D102 obowiązują w każdej próbie gospodarczej. PLN, stała cena z danych, jedna firma na profil, dzień do północy symulacji, próg z danych równy trzem opłaconym dostawom. Bez dodatkowych opłat. D103 ogranicza [ruch](../design/RUCH-AI.md) do prób bez pieszych i zaparkowanych aut. Numery AI oznaczają karty tego projektu.
- D105 i [system UI](../design/UI-SYSTEM.md) oraz [skórki](../design/UI-SKORKI.md). Każdy nowy stan ekranu przechodzi przez wspólny ViewModel i dwa widoki. Sprawdź najpierw Dyspozytornię, potem List przewozowy z tym samym wejściem. Porównaj znaczenie pól i skutek akcji. Zachowaj kontrast, hierarchię i polską typografię z docs/06.
- P1 według `artifacts/codex-petla-maczka-s25/WYNIKI.md`. Ślady Maczki dla S8 i Tykocina to odpowiednio 120773 + 554 ms i 1336 + 469 ms ładowania i aktywacji, zapas Ready 27 i 352 m. Odtwarzaj je zegarem testowym. Przyczyna rozrzutu UNVERIFIED. To próbki do regresji, bez ustalania limitów dla innych PC.
- Baza `e6bb7997a`. NavStreamFollower zmienia ramę GPS, WorldStreamer zarządza rezydencją, SaveCohort porównuje nagłówki Drive, Tractor i Ledger. W ruchu są już m.in. TrafficBus, TrafficConflict i TrafficPlayer. Sprawdzamy współdziałanie w nowych sytuacjach. Zależność od ID oznacza potrzebny kontrakt, stan wdrożenia sprawdzić przed startem.

## Jak czytać zadania

Ścieżki względem `game/Assets/_Project/`. Wskazane pliki to miejsca integracji. Dla każdej pozycji dodaj odrębny test `Tests/EditMode/B<nr>Tests.cs` z makietą w pamięci, bez importu. Liczby w scenariuszach są wejściami testowymi. S/M/L to WORKING_VALUE odpowiednio dla lokalnej reguły, integracji komponentów i próby wielosystemowej. „Tak” zatrzymuje wdrożenie do odpowiedzi na wskazane pytanie. „Nie” dotyczy opisanego zakresu offline. Odbiór sprzętowy i wydanie ruchu w regionach pozostają osobne.

