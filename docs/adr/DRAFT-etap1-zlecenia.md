# ADR (projekt) — oferty przewozu na drogach etapu 1

Status proponowany. Numer nada lider. Podstawa: plan d67-etap1, ADR 0302 i 0307.

Katalog `Gameplay/Resources/Nav/cargo_trips.authored.json` rozszerza format NavTrip o preset załadowanej naczepy, punkt odbioru w EPSG:2180, promień placu w metrach i odbiór terenowy. Używamy istniejącego wyboru celu na pełnej mapie. Kierowca przyjeżdża z podpiętą naczepą w odpowiednim presecie. To zlecenia przewozu bez rozliczeń ekonomicznych.

Wspólna bramka wymaga scen streamingowych wszystkich 14 kafli etapu w bieżącym wariancie zawartości oraz scen całego korytarza oferty. Po otwarciu mapy sprawdzamy oferty przyrostowo, po jednym odcinku na klatkę. Oferta trafia na listę po sprawdzeniu wszystkich odcinków. Przy wyborze ponownie sprawdzamy kwalifikację zestawu i dostępność scen. Zachowany plan można przyjąć przy tej samej pozycji, orientacji i limitach.

GPS sprawdza każdy odcinek od punktu odbioru do placu rzeczywistą masą zestawu (zaokrąglenie w górę do jednostki grafu). Wysokość zestawu pozostaje wartością roboczą GPS z ADR 0307. Bezwzględny zakaz dotyczy także pierwszej i ostatniej krawędzi. Wyjątek `hgv=destination` dotyczy krawędzi przy placu docelowym. Na szwie obie skierowane krawędzie muszą kończyć i zaczynać się w tym samym miejscu. Planer sprawdza węzeł i końce polilinii z tolerancją 0,05 m (WORKING_VALUE) oraz zgodność kierunku. Węzły muszą leżeć w promieniu 2 m od autorskiego punktu szwu (WORKING_VALUE wspólne z generatorem grafu kafli).

Zmiana limitów zestawu unieważnia trasę od bieżącego odcinka. GPS wyświetla nowe prowadzenie po sprawdzeniu wszystkich pozostałych odcinków. Jeśli nie ma dozwolonej trasy albo zestaw opuścił korytarz, pełna mapa pokazuje przyczynę przerwania, a zwykły cel zapisany w `nav.trip` pozostaje dostępny po restarcie.

Trzy definicje mają nieodebrane place i szwy. Przed ustawieniem surveyAccepted zmierzyć pickupX, pickupY, pickupRadiusM, goalX i goalY oraz wpisać joins w formacie NavTrip (from, to, side, x, y). Dla powrotu zmierzyć szwy po właściwej jezdni. W Tykocinie wymagany jest przejazdowy wyjazd lub zawrotka na południowym brzegu bez cofania na DW671. Odebrać graf z limitami way 96942026 w obu kierunkach (3,7 m i 12 t, masa WORKING_VALUE). Współrzędne południowego przyczółka nie wyznaczają placu.

## Bramka katalogu przed buildem (B-158)

Walidator używa tych samych modeli danych, co GPS. Odrzuca powtórzone ID bez względu na wielkość liter, także kolizje ze zwykłymi celami GPS. Szew musi mieć kolejność kafli z korytarza i kierunek N, E, S albo W. Gdy oba kafle są w grafie streamingu, sprawdzamy wspólną krawędź, kierunek z grafu i położenie EPSG:2180 z tolerancją generatora grafu (2 m, WORKING_VALUE). Podane punkty placów sprawdzamy względem pierwszego i ostatniego kafla.

Szkic z `surveyAccepted=false` może mieć puste `joins`, brak punktów i promienia albo kafle spoza bieżącego grafu. Bramka raportuje je z ID i polem jako oczekujące. Podane szwy z błędną parą, kierunkiem albo współrzędnymi blokują build także w szkicu. Zerowa para współrzędnych oraz zerowy promień reprezentują brak pomiaru w DTO. Ustawienie `surveyAccepted=true` zmienia wszystkie oczekujące kontrole definicji na błędy.

Każda definicja, także szkic, wymaga `cargoPreset` zapisanego dokładnie jak nazwa w typie `CargoPreset` używanym przez grę. Obecne wartości to `Empty`, `Cargo24t` i `Gross40t`. Brak lub błędna pisownia blokują build z komunikatem zawierającym ID oferty i nazwę pola.

Odbiór offline. `dotnet test tools/nav-runner/Tests/Tests.csproj --filter FullyQualifiedName~CargoCatalog --logger "console;verbosity=detailed"`.
